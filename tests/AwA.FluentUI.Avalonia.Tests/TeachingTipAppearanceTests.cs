using System;
using System.Windows.Input;
using Avalonia.Headless.XUnit;
using Xunit;
using global::Avalonia;
using global::Avalonia.Automation.Peers;
using global::Avalonia.Automation.Provider;
using global::Avalonia.Controls;
using global::Avalonia.Controls.Primitives;
using global::Avalonia.Controls.Primitives.PopupPositioning;
using global::Avalonia.Media;
using global::Avalonia.Threading;
using global::Avalonia.VisualTree;
using NativeButton = global::Avalonia.Controls.Button;

namespace AwA.FluentUI.Avalonia.Tests;

public sealed class TeachingTipAppearanceTests
{
    [AvaloniaTheory]
    [InlineData(false, 249)]
    [InlineData(true, 40)]
    public void PersistentTipUsesOriginalSurfaceInLightAndDark(bool dark, byte channel)
    {
        AwATheme.Install(Application.Current!);
        var anchor = new NativeButton { Content = "Help" };
        var window = new Window
        {
            Width = 600, Height = 440, Content = anchor,
            RequestedThemeVariant = dark ? global::Avalonia.Styling.ThemeVariant.Dark : global::Avalonia.Styling.ThemeVariant.Light,
        };
        var tip = new TestTip { Title = "Help", Subtitle = "Subtitle", CloseButtonContent = null };
        window.Show();
        try
        {
            tip.ShowAt(anchor);
            Flush(window);
            Assert.Equal(Color.FromRgb(channel, channel, channel),
                Assert.IsAssignableFrom<ISolidColorBrush>(Assert.IsAssignableFrom<FlyoutPresenter>(tip.Presenter).Background).Color);
            var corner = Find<NativeButton>(tip.Presenter, "PART_CornerClose");
            var glyph = Assert.IsType<TextBlock>(corner.Content);
            Assert.Equal("\uE711", glyph.Text);
            Assert.Equal(16, glyph.FontSize);
            Assert.False(glyph.IsHitTestVisible);
        }
        finally { window.Close(); }
    }

    [AvaloniaFact]
    public void AwAHeaderBodyAndFooterKeepExactInsetsAndFillOneOrTwoActions()
    {
        AwATheme.Install(Application.Current!);
        var anchor = new NativeButton { Content = "Help" };
        var window = new Window { Width = 600, Height = 440, Content = anchor };
        var parameter = new object();
        var command = new RecordingCommand();
        var tip = new TestTip
        {
            Title = "Keyboard shortcuts", Subtitle = "Take a tour", Content = "Press Tab to move.",
            IsLightDismissEnabled = true, ActionButtonContent = "Learn",
            ActionButtonCommand = command, ActionButtonCommandParameter = parameter,
        };
        window.Show();
        try
        {
            tip.ShowAt(anchor);
            Flush(window);
            Assert.True(tip.IsOpen);
            var chrome = tip.Presenter;
            Assert.Equal(320, chrome.Bounds.Width, 0.01);
            var body = Find<Border>(chrome, "PART_TipBody");
            Assert.Equal(new Thickness(12), body.Padding);
            var title = Find<TextBlock>(chrome, "PART_TipTitle");
            var subtitle = Find<TextBlock>(chrome, "PART_TipSubtitle");
            Assert.Equal(14, title.FontSize);
            Assert.Equal(FontWeight.SemiBold, title.FontWeight);
            Assert.Equal(FontWeight.Normal, subtitle.FontWeight);
            Assert.Equal(title.Bounds.Bottom, subtitle.Bounds.Top, 0.01);
            var content = Find<ContentControl>(chrome, "PART_TipContent");
            var header = Find<Grid>(chrome, "PART_TipHeading");
            var actions = Find<Grid>(chrome, "PART_TipActions");
            Assert.Equal(12, content.Bounds.Top - header.Bounds.Bottom, 0.01);
            Assert.Equal(12, actions.Bounds.Top - content.Bounds.Bottom, 0.01);

            var action = Find<NativeButton>(chrome, "PART_ActionButton");
            var close = Find<NativeButton>(chrome, "PART_CloseButton");
            var corner = Find<NativeButton>(chrome, "PART_CornerClose");
            Assert.Equal(actions.Bounds.Width, action.Bounds.Width, 0.01);
            Assert.Equal(32, action.Bounds.Height, 0.01);
            Assert.False(close.IsVisible);
            Assert.False(corner.IsVisible);

            // An explicit label identical to the older implicit default must still appear.
            tip.CloseButtonContent = "Close";
            Flush(window);
            Assert.True(close.IsVisible);
            Assert.False(corner.IsVisible);
            Assert.Equal(8, close.Bounds.X - action.Bounds.Right, 0.01);
            Assert.Equal(close.Bounds.Width, action.Bounds.Width, 0.01);
            Assert.Equal(32, close.Bounds.Height, 0.01);
            Invoke(action, window);
            Assert.Same(parameter, command.Parameter);
            Assert.True(tip.IsOpen);
            Invoke(close, window);
            Assert.False(tip.IsOpen);
        }
        finally { window.Close(); }
    }

    [AvaloniaFact]
    public void DefaultCloseCornerAndRealHeroControlsRespectPlacementAndDismissalModes()
    {
        AwATheme.Install(Application.Current!);
        var anchor = new NativeButton { Content = "Help" };
        var window = new Window { Width = 600, Height = 440, Content = anchor };
        var hero = new Border { Height = 30 };
        var icon = new TextBlock { Text = "i" };
        var tip = new TestTip { Title = "Help", HeroContent = hero, IconSource = icon };
        int closedByButton = 0;
        tip.CloseButtonClick += (_, _) => closedByButton++;
        window.Show();
        try
        {
            Assert.Equal("Close", tip.CloseButtonContent);
            tip.ShowAt(anchor);
            Flush(window);
            var chrome = tip.Presenter;
            var heroHost = Find<ContentControl>(chrome, "PART_TipHero");
            var body = Find<Border>(chrome, "PART_TipBody");
            Assert.Same(icon, Find<ContentControl>(chrome, "PART_TipIcon").Content);
            Assert.Same(hero, heroHost.Content);
            Assert.True(heroHost.Bounds.Top >= body.Bounds.Bottom);
            var close = Find<NativeButton>(chrome, "PART_CloseButton");
            var corner = Find<NativeButton>(chrome, "PART_CornerClose");
            Assert.True(close.IsVisible);
            Assert.False(corner.IsVisible);

            tip.HeroContentPlacement = TeachingTipHeroContentPlacement.Top;
            tip.CloseButtonContent = null;
            Flush(window);
            Assert.True(heroHost.Bounds.Bottom <= body.Bounds.Top);
            Assert.False(close.IsVisible);
            Assert.True(corner.IsVisible);
            tip.IsLightDismissEnabled = true;
            Flush(window);
            Assert.False(corner.IsVisible);
            tip.IsLightDismissEnabled = false;
            Flush(window);
            Assert.True(corner.IsVisible);
            Invoke(corner, window);
            Assert.False(tip.IsOpen);
            Assert.Equal(1, closedByButton);
        }
        finally { window.Close(); }
    }

    [AvaloniaFact]
    public void TailFollowsResolvedOverlayFlipAndCanBeDisabledWithoutChangingTheCard()
    {
        AwATheme.Install(Application.Current!);
        var upper = new NativeButton { Width = 56, Height = 30, Content = "Above" };
        var lower = new NativeButton { Width = 56, Height = 30, Content = "Below" };
        Canvas.SetLeft(upper, 212);
        Canvas.SetTop(upper, 32);
        Canvas.SetLeft(lower, 212);
        Canvas.SetTop(lower, 318);
        var window = new Window
        {
            Width = 480, Height = 360, Content = new Canvas { Children = { upper, lower } },
        };
        var tip = new TestTip
        {
            Title = "TeachingTip", Subtitle = "Context", Content = "Read the hint",
            Placement = PlacementMode.Bottom,
            PlacementConstraintAdjustment = PopupPositionerConstraintAdjustment.FlipY,
        };
        tip.UseOverlay();
        window.Show();
        try
        {
            tip.ShowAt(upper);
            Flush(window);
            var card = tip.Presenter;
            Assert.Equal(new Thickness(0, 24, 0, 24), card.Margin);
            Assert.Equal(320, card.Bounds.Width, 0.01);
            var tail = Assert.IsAssignableFrom<Control>(AdornerLayer.GetAdorner(card));
            Assert.False(tail.IsHitTestVisible);
            Assert.Same(TopLevel.GetTopLevel(card), TopLevel.GetTopLevel(tail));
            Assert.Contains(":tail-top", tail.Classes);
            Assert.Equal(14, card.PointToScreen(default).Y - upper.PointToScreen(new Point(0, 30)).Y);

            tip.ShowAt(lower);
            Flush(window);
            Assert.Equal(PlacementMode.Bottom, tip.Placement); // Native position flipped, request didn't change.
            Assert.True(card.PointToScreen(new Point(0, card.Bounds.Height)).Y < lower.PointToScreen(default).Y);
            Assert.Contains(":tail-bottom", tail.Classes);
            Assert.DoesNotContain(":tail-top", tail.Classes);

            tip.IsTailVisible = false;
            Flush(window);
            Assert.Equal(new Thickness(0), card.Margin);
            Assert.Equal(320, card.Bounds.Width, 0.01);
            Assert.DoesNotContain(":tail-bottom", tail.Classes);
            tip.Hide();
            Assert.Null(AdornerLayer.GetAdorner(card));
        }
        finally { window.Close(); }
    }

    [AvaloniaFact]
    public void LateralTailFollowsBothActualSidesWithoutChangingNativePlacement()
    {
        AwATheme.Install(Application.Current!);
        var left = new NativeButton { Width = 54, Height = 32, Content = "Left" };
        var right = new NativeButton { Width = 54, Height = 32, Content = "Right" };
        Canvas.SetLeft(left, 64);
        Canvas.SetTop(left, 110);
        Canvas.SetLeft(right, 670);
        Canvas.SetTop(right, 110);
        var window = new Window { Width = 760, Height = 260, Content = new Canvas { Children = { left, right } } };
        var tip = new TestTip
        {
            Title = "TeachingTip", Content = "A lateral action",
            Placement = PlacementMode.Right,
            PlacementConstraintAdjustment = PopupPositionerConstraintAdjustment.FlipX,
        };
        tip.UseOverlay();
        window.Show();
        try
        {
            tip.ShowAt(left);
            Flush(window);
            var card = tip.Presenter;
            var tail = Assert.IsAssignableFrom<Control>(AdornerLayer.GetAdorner(card));
            Assert.Equal(new Thickness(24, 0, 24, 0), card.Margin);
            Assert.Contains(":tail-left", tail.Classes);
            Assert.Equal(14, card.PointToScreen(default).X - left.PointToScreen(new Point(54, 0)).X);

            tip.ShowAt(right);
            Flush(window);
            Assert.Contains(":tail-right", tail.Classes);
            Assert.DoesNotContain(":tail-left", tail.Classes);
            Assert.Equal(14, right.PointToScreen(default).X - card.PointToScreen(new Point(card.Bounds.Width, 0)).X);
            Assert.Equal(PlacementMode.Right, tip.Placement);
        }
        finally { window.Close(); }
    }

    private static void Invoke(NativeButton button, Window window)
    {
        var peer = ControlAutomationPeer.CreatePeerForElement(button);
        Assert.IsAssignableFrom<IInvokeProvider>(peer).Invoke();
        Flush(window);
    }

    private static T Find<T>(Control presenter, string name) where T : Control =>
        Assert.Single(presenter.GetVisualDescendants().OfType<T>(), part => part.Name == name);

    private static void Flush(Window window)
    {
        Dispatcher.UIThread.RunJobs();
        window.UpdateLayout();
        Dispatcher.UIThread.RunJobs();
    }

    private sealed class TestTip : TeachingTip
    {
        internal Control Presenter => Popup.Child!;
        internal void UseOverlay() => Popup.ShouldUseOverlayLayer = true;
    }

    private sealed class RecordingCommand : ICommand
    {
        public object? Parameter { get; private set; }
        public event EventHandler? CanExecuteChanged { add { } remove { } }
        public bool CanExecute(object? parameter) => true;
        public void Execute(object? parameter) => Parameter = parameter;
    }
}
