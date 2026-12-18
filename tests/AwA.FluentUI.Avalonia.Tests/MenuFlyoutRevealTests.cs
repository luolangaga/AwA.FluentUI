using System;
using System.Reflection;
using Avalonia.Headless.XUnit;
using Xunit;
using global::Avalonia;
using global::Avalonia.Controls;
using global::Avalonia.Controls.Primitives;
using global::Avalonia.Controls.Primitives.PopupPositioning;
using global::Avalonia.Media;
using global::Avalonia.Threading;

namespace AwA.FluentUI.Avalonia.Tests;

public sealed class MenuFlyoutRevealTests
{
    private const BindingFlags PrivateInstance = BindingFlags.Instance | BindingFlags.NonPublic;

    [AvaloniaFact]
    public void OpeningSuppliesNewCompositionClipsAndReleasesTheLeaseAt225Milliseconds()
    {
        AwATheme.Install(Application.Current!);
        using var fixture = new MenuFixture();
        fixture.OpenWithoutMotion();
        var presenter = fixture.Presenter;
        var session = fixture.StartDeterministically();
        Step(session, 0);
        var first = Assert.IsType<RectangleGeometry>(presenter.Clip);
        Assert.Equal(0, first.Rect.Top);
        Assert.Equal(presenter.Bounds.Height * .50, first.Rect.Height, .05);

        Step(session, 56.25);
        var quarter = Assert.IsType<RectangleGeometry>(presenter.Clip);
        Assert.NotSame(first, quarter);
        Assert.Equal(0, quarter.Rect.Top);
        Assert.Equal(presenter.Bounds.Height * .825, quarter.Rect.Height, .05);

        Step(session, 180);
        var late = Assert.IsType<RectangleGeometry>(presenter.Clip);
        Assert.NotSame(quarter, late);
        Assert.True(late.Rect.Height > quarter.Rect.Height);
        Assert.True(late.Rect.Height < presenter.Bounds.Height);

        Step(session, 225);
        Assert.Null(presenter.Clip);
        Assert.True(fixture.Menu.IsOpen);
    }

    [AvaloniaFact]
    public void ActualHostFlipRevealsFromBottomAndOldFrameCannotAffectReopen()
    {
        AwATheme.Install(Application.Current!);
        using var fixture = new MenuFixture();
        fixture.OpenWithoutMotion();
        var presenter = fixture.Presenter;
        var old = fixture.StartDeterministically();
        Step(old, 0);
        fixture.Menu.Hide();
        Assert.Null(presenter.Clip);

        Canvas.SetTop(fixture.Anchor, 296);
        fixture.OpenWithoutMotion();
        Assert.Same(presenter, fixture.Presenter);
        Assert.True(presenter.PointToScreen(default).Y < fixture.Anchor.PointToScreen(default).Y);
        Assert.Equal(PlacementMode.BottomEdgeAlignedLeft, fixture.Menu.Placement);
        var current = fixture.StartDeterministically();
        Step(current, 0);
        var flipped = Assert.IsType<RectangleGeometry>(presenter.Clip);
        Assert.Equal(presenter.Bounds.Height / 2, flipped.Rect.Top, .05);
        Assert.Equal(presenter.Bounds.Height, flipped.Rect.Bottom, .05);
        Step(old, 225);
        Assert.Same(flipped, presenter.Clip);
        fixture.Menu.ReduceMotion = true;
        Assert.Null(presenter.Clip);
        Assert.True(fixture.Menu.IsOpen);
    }

    [AvaloniaFact]
    public void UnknownDirectionAndCallerClipAreLeftNative()
    {
        AwATheme.Install(Application.Current!);
        using var fixture = new MenuFixture();
        fixture.Menu.Placement = PlacementMode.Center;
        fixture.OpenWithoutMotion();
        fixture.InvokeBegin();
        Assert.Null(fixture.Presenter.Clip);

        fixture.Menu.Hide();
        fixture.Menu.Placement = PlacementMode.BottomEdgeAlignedLeft;
        fixture.OpenWithoutMotion();
        var custom = new RectangleGeometry(new Rect(0, 0, 90, 70));
        fixture.Presenter.Clip = custom;
        fixture.InvokeBegin();
        Assert.Same(custom, fixture.Presenter.Clip);
    }

    private static void Step(object session, double milliseconds) =>
        session.GetType().GetMethod("Advance", PrivateInstance)!.Invoke(session, [TimeSpan.FromMilliseconds(milliseconds)]);

    private sealed class MenuFixture : IDisposable
    {
        public MenuFixture()
        {
            Menu = new AwAMenuFlyout(new MenuFlyoutItem("Send"), new MenuFlyoutItem("Reply"), new MenuFlyoutItem("Forward"))
            {
                PlacementConstraintAdjustment = PopupPositionerConstraintAdjustment.FlipY,
            };
            Menu.Popup.ShouldUseOverlayLayer = true;
            Anchor = new global::Avalonia.Controls.Button { Width = 86, Height = 32, Content = "Actions" };
            Canvas.SetLeft(Anchor, 150);
            Canvas.SetTop(Anchor, 32);
            Window = new Window { Width = 460, Height = 340, Content = new Canvas { Children = { Anchor } } };
            Window.Show();
        }

        public Window Window { get; }
        public global::Avalonia.Controls.Button Anchor { get; }
        public AwAMenuFlyout Menu { get; }
        public MenuFlyoutPresenter Presenter => Assert.IsType<MenuFlyoutPresenter>(Menu.Popup.Child);

        public void OpenWithoutMotion()
        {
            Menu.ReduceMotion = true;
            Menu.ShowAt(Anchor);
            Dispatcher.UIThread.RunJobs();
            Window.UpdateLayout();
            Dispatcher.UIThread.RunJobs();
            Assert.True(Menu.IsOpen);
            Assert.Null(Presenter.Clip);
            Menu.ReduceMotion = false;
        }

        public void InvokeBegin() =>
            typeof(AwAMenuFlyout).GetMethod("BeginReveal", PrivateInstance)!.Invoke(Menu, null);

        // Call the same animation with a controlled frame clock; OS animation prefs do not change this test.
        public object StartDeterministically()
        {
            InvokeBegin();
            return Assert.IsAssignableFrom<object>(typeof(AwAMenuFlyout).GetField("_reveal", PrivateInstance)!.GetValue(Menu));
        }

        public void Dispose()
        {
            Menu.Hide();
            Window.Close();
        }
    }
}
