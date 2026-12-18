using System;
using Avalonia.Headless.XUnit;
using Xunit;
using global::Avalonia;
using global::Avalonia.Automation;
using global::Avalonia.Automation.Peers;
using global::Avalonia.Controls;
using global::Avalonia.Controls.Primitives;
using global::Avalonia.Controls.Shapes;
using global::Avalonia.Interactivity;
using global::Avalonia.Media;
using global::Avalonia.Styling;
using global::Avalonia.Threading;
using global::Avalonia.VisualTree;
using NativeButton = global::Avalonia.Controls.Button;

namespace AwA.FluentUI.Avalonia.Tests;

public sealed class TimePickerAppearanceTests
{
    [AvaloniaFact]
    public void ArrivalFaceHasAwAHeightWidthAndSegmentStyles()
    {
        AwATheme.Install(Application.Current!);
        var picker = new TimePicker();
        var narrowHost = new Border { Width = 160, Child = new TimePicker() };
        var stack = new StackPanel { Children = { picker, narrowHost } };
        var window = new Window { Width = 400, Height = 200, RequestedThemeVariant = ThemeVariant.Light, Content = stack };
        window.Show();
        try
        {
            Flush(window);
            var plate = Find<Border>(picker, "PART_AwATimePickerFace");
            Assert.Equal(242, plate.Bounds.Width, 0.01);
            Assert.Equal(30, plate.Bounds.Height, 0.01);
            Assert.Equal(new CornerRadius(4), plate.CornerRadius);
            Assert.Equal(Color.FromArgb(179,255,255,255), Assert.IsAssignableFrom<ISolidColorBrush>(plate.Background).Color);
            Assert.Equal(Color.FromArgb(41,0,0,0),
                Assert.IsAssignableFrom<ILinearGradientBrush>(plate.BorderBrush).GradientStops[^1].Color);
            var hour = Find<TextBlock>(picker, "PART_HourTextBlock");
            var minute = Find<TextBlock>(picker, "PART_MinuteTextBlock");
            Assert.Contains(hour.Text, new[] { "hour", "时" });
            Assert.Contains(minute.Text, new[] { "minute", "分" });
            Assert.Equal(Color.FromArgb(158,0,0,0), Assert.IsAssignableFrom<ISolidColorBrush>(hour.Foreground).Color);
            Assert.Equal(1, Find<Rectangle>(picker, "PART_FirstColumnDivider").Bounds.Width, 0.01);
            Assert.Equal(160, Find<Border>((TimePicker)narrowHost.Child!, "PART_AwATimePickerFace").Bounds.Width, 0.01);

            picker.SelectedTime = new TimeSpan(9, 3, 0);
            Assert.Equal("09", hour.Text);
            Assert.Equal("03", minute.Text);
            picker.ClockIdentifier = TimePicker.TwelveHourClock;
            picker.SelectedTime = null;
            Flush(window);
            var period = Find<TextBlock>(picker, "PART_PeriodTextBlock");
            Assert.True(period.IsEffectivelyVisible);
            Assert.Equal("AM/PM", period.Text);
        }
        finally { window.Close(); }
    }

    [AvaloniaFact]
    public void NativeRollerStepsAndCommitsOnlyOnAccept()
    {
        AwATheme.Install(Application.Current!);
        var initial = new TimeSpan(9, 15, 0);
        var picker = new TimePicker { DefaultSelectedTime = initial, MinuteIncrement = 15 };
        var window = new Window { Width = 480, Height = 540, Content = picker };
        window.Show();
        try
        {
            Flush(window);
            Assert.Equal(initial, picker.SelectedTime);
            Click(Find<NativeButton>(picker, "PART_FlyoutButton"));
            Flush(window);
            var popup = Find<Popup>(picker, "PART_Popup");
            Assert.True(popup.IsOpen);
            var presenter = Assert.IsType<TimePickerPresenter>(popup.Child);
            Assert.Equal(15, presenter.MinuteIncrement);
            Click(Find<NativeButton>(presenter, "PART_MinuteDownButton"));
            Flush(window);
            Assert.Equal(initial, picker.SelectedTime);
            Click(Find<NativeButton>(presenter, "PART_AcceptButton"));
            Flush(window);
            Assert.False(popup.IsOpen);
            Assert.Equal(new TimeSpan(9, 30, 0), picker.SelectedTime);
        }
        finally { window.Close(); }
    }

    [AvaloniaFact]
    public void NativePopupFitsTwoWheelsAndAnnouncesActionsWithoutReplacingCallerNames()
    {
        AwATheme.Install(Application.Current!);
        var picker = new TimePicker();
        var window = new Window { Width = 480, Height = 540, Content = picker };
        window.Show();
        try
        {
            Flush(window);
            var trigger = Find<NativeButton>(picker, "PART_FlyoutButton");
            Assert.Contains(PeerName(trigger), new[] { "Select time", "选择时间" });
            AutomationProperties.SetName(picker, "Arrival time");
            Assert.Equal("Arrival time", PeerName(trigger));
            AutomationProperties.SetName(trigger, "Change arrival time");
            AutomationProperties.SetName(picker, "Scheduled arrival");
            Assert.Equal("Change arrival time", PeerName(trigger));

            Click(trigger);
            Flush(window);
            var popup = Find<Popup>(picker, "PART_Popup");
            var presenter = Assert.IsType<TimePickerPresenter>(popup.Child);
            Assert.True(popup.IsOpen);
            Assert.Equal(242, presenter.Bounds.Width, 0.01);
            var accept = Find<NativeButton>(presenter, "PART_AcceptButton");
            var cancel = Find<NativeButton>(presenter, "PART_DismissButton");
            Assert.Equal(114, accept.Bounds.Width, 0.01);
            Assert.Equal(114, cancel.Bounds.Width, 0.01);
            Assert.Equal(32, accept.Bounds.Height, 0.01);
            Assert.Equal(32, cancel.Bounds.Height, 0.01);
            var footer = Find<Grid>(presenter, "AcceptDismissGrid");
            Assert.Equal(41, footer.Bounds.Height, 0.01);
            Assert.Equal(4, cancel.Bounds.X - accept.Bounds.Right, 0.01);
            var rule = Assert.Single(footer.Children.OfType<Rectangle>());
            Assert.Equal(1, rule.Bounds.Height, 0.01);
            Assert.False(rule.IsHitTestVisible);
            Assert.Contains(PeerName(accept), new[] { "Confirm", "确定" });
            Assert.Contains(PeerName(cancel), new[] { "Cancel", "取消" });

            picker.UseSeconds = true;
            Flush(window);
            Assert.Equal(296, presenter.Bounds.Width, 0.01);
            Assert.True(accept.Bounds.Width > 114);
            picker.ClockIdentifier = TimePicker.TwelveHourClock;
            picker.UseSeconds = false;
            Flush(window);
            Assert.Equal(296, presenter.Bounds.Width, 0.01);
            picker.ClockIdentifier = TimePicker.TwentyFourHourClock;
            Flush(window);
            Assert.Equal(242, presenter.Bounds.Width, 0.01);
            Click(cancel);
            Flush(window);
            Assert.False(popup.IsOpen);
            Assert.Null(picker.SelectedTime);
        }
        finally { window.Close(); }
    }

    private static string? PeerName(Control element) =>
        ControlAutomationPeer.CreatePeerForElement(element)?.GetName();

    private static void Flush(Window window)
    {
        Dispatcher.UIThread.RunJobs();
        window.UpdateLayout();
        Dispatcher.UIThread.RunJobs();
    }

    private static void Click(NativeButton button) =>
        button.RaiseEvent(new RoutedEventArgs(NativeButton.ClickEvent));

    private static T Find<T>(Control owner, string name) where T : Control =>
        Assert.Single(owner.GetVisualDescendants().OfType<T>(), element => element.Name == name);
}
