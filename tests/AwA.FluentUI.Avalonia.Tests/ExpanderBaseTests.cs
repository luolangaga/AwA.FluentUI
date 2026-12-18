using System;
using System.ComponentModel;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Xunit;
using global::Avalonia;
using global::Avalonia.Automation.Peers;
using global::Avalonia.Automation.Provider;
using global::Avalonia.Controls;
using global::Avalonia.Controls.Presenters;
using global::Avalonia.Controls.Primitives;
using global::Avalonia.Data;
using global::Avalonia.Input;
using global::Avalonia.Input.Raw;
using global::Avalonia.Layout;
using global::Avalonia.Media;
using global::Avalonia.Threading;
using global::Avalonia.VisualTree;
using NativeToggle = global::Avalonia.Controls.Primitives.ToggleButton;
using NativeTextBox = global::Avalonia.Controls.TextBox;

namespace AwA.FluentUI.Avalonia.Tests;

public sealed class ExpanderBaseTests
{
    [AvaloniaFact]
    public void GalleryStyleHeaderKeepsAnIndependentRealNestedControl()
    {
        AwATheme.Install(Application.Current!);
        var enable = new CheckBox("Enable", true) { Width = 76, MinWidth = 0, ReduceMotion = true };
        var expander = new ExpanderBase
        {
            Header = "Notifications", Description = "Choose how to receive them", HeaderControls = enable,
            HeaderIcon = Geometry.Parse("M0,0 L8,0 8,8 0,8 Z"), Content = "Play a sound",
            ReduceMotion = true, DefaultIsExpanded = true, Width = 330,
            VerticalAlignment = VerticalAlignment.Top,
        };
        var window = new Window { Width = 460, Height = 320, Content = expander };
        window.Show();
        try
        {
            Flush(window);
            Assert.True(expander.IsExpanded);
            var header = Part<Border>(expander, "PART_AwADisclosureHeader");
            var plate = Part<Control>(expander, "PART_AwADisclosureArrowPlate");
            var icon = Part<ContentPresenter>(expander, "PART_AwADisclosureIcon");
            var tools = Part<ContentPresenter>(expander, "PART_AwADisclosureTools");
            var toggle = Part<NativeToggle>(expander, "ExpanderHeader");
            Assert.Equal(48, header.Bounds.Height, .01);
            Assert.Equal(32, plate.Bounds.Width, .01);
            Assert.Equal(12, Part<Control>(expander, "PART_AwADisclosureChevron").Bounds.Width, .01);
            Assert.Equal(12, Part<TextBlock>(expander, "PART_AwADisclosureDescription").FontSize);
            Assert.Equal("Choose how to receive them", Part<TextBlock>(expander, "PART_AwADisclosureDescription").Text);
            Assert.IsType<PathIcon>(icon.Content);
            Assert.Same(enable, tools.Content);
            Assert.False(toggle.IsVisualAncestorOf(enable));

            Click(enable, window);
            Assert.False(enable.IsChecked);
            Assert.True(expander.IsExpanded);
            Assert.True(enable.Focus(NavigationMethod.Tab));
            SendSpace(enable);
            Flush(window);
            Assert.True(enable.IsChecked);
            Assert.True(expander.IsExpanded);

            Assert.True(toggle.Focus(NavigationMethod.Tab));
            SendSpace(toggle);
            Flush(window);
            Assert.False(expander.IsExpanded);
            Assert.False(Part<Control>(expander, "PART_AwADisclosureReveal").IsVisible);
            Click(plate, window);
            Assert.True(expander.IsExpanded);

            expander.Width = 245;
            expander.Header = "Notifications and delivery preferences";
            expander.Description = "Choose which devices and services should receive updates from your account";
            Flush(window);
            Assert.True(header.Bounds.Height > 48);
            Assert.True(Part<ContentPresenter>(expander, "PART_AwADisclosureTitle").Bounds.Height > 19);
            Assert.Equal(76, enable.Bounds.Width, .01);
        }
        finally { window.Close(); }
    }

    [AvaloniaFact]
    public void TwoWayStateAutomationCancellationAndUpDownFollowTheNativeModel()
    {
        AwATheme.Install(Application.Current!);
        var state = new State();
        var editor = new NativeTextBox { Text = "Details" };
        var expander = new ExpanderBase("More details", editor)
        {
            DefaultIsExpanded = true, ReduceMotion = true, ExpandDirection = ExpandDirection.Up,
            Width = 290, VerticalAlignment = VerticalAlignment.Top,
        };
        expander.Bind(ExpanderBase.IsExpandedProperty, new Binding(nameof(State.Open)) { Source = state, Mode = BindingMode.TwoWay });
        int changes = 0;
        expander.IsExpandedChanged += (_, _) => changes++;
        var window = new Window { Width = 450, Height = 300, Content = expander };
        window.Show();
        try
        {
            Flush(window);
            Assert.False(expander.IsExpanded);
            Assert.False(state.Open);
            var nativePeer = Assert.IsAssignableFrom<IExpandCollapseProvider>(ControlAutomationPeer.CreatePeerForElement(expander));
            bool veto = true;
            expander.Expanding += (_, e) => e.Cancel = veto;
            nativePeer.Expand();
            Flush(window);
            Assert.False(expander.IsExpanded);
            Assert.False(state.Open);
            int baseline = changes;
            veto = false;
            nativePeer.Expand();
            Flush(window);
            Assert.True(state.Open);
            Assert.True(expander.IsExpanded);
            Assert.Equal(baseline + 1, changes);

            var body = Part<Border>(expander, "PART_AwADisclosureBody");
            var header = Part<Border>(expander, "PART_AwADisclosureHeader");
            var headTop = header.TranslatePoint(default, expander);
            var bodyTop = body.TranslatePoint(default, expander);
            Assert.True(bodyTop!.Value.Y < headTop!.Value.Y);
            Assert.Equal(new CornerRadius(0, 0, 4, 4), header.CornerRadius);
            Assert.Equal(new Thickness(1, 1, 1, 0), body.BorderThickness);

            expander.ExpandDirection = ExpandDirection.Down;
            Flush(window);
            Assert.True(body.TranslatePoint(default, expander)!.Value.Y > header.TranslatePoint(default, expander)!.Value.Y);
            Assert.Equal(new CornerRadius(4, 4, 0, 0), header.CornerRadius);
            Assert.True(editor.Focus());
            state.Open = false;
            Flush(window);
            Assert.False(expander.IsExpanded);
            Assert.False(Part<Control>(expander, "PART_AwADisclosureReveal").IsVisible);
            Assert.True(Part<NativeToggle>(expander, "ExpanderHeader").IsFocused);
            Assert.Equal(baseline + 2, changes);
        }
        finally { window.Close(); }
    }

    private static T Part<T>(Control owner, string name) where T : Control =>
        Assert.Single(owner.GetVisualDescendants().OfType<T>(), child => child.Name == name);

    private static void Click(Control target, Window window)
    {
        var point = target.TranslatePoint(new Point(target.Bounds.Width / 2, target.Bounds.Height / 2), window);
        Assert.NotNull(point);
        window.MouseMove(point.Value, RawInputModifiers.None);
        window.MouseDown(point.Value, MouseButton.Left, RawInputModifiers.None);
        window.MouseUp(point.Value, MouseButton.Left, RawInputModifiers.None);
        Flush(window);
    }

    private static void SendSpace(NativeToggle button)
    {
        button.RaiseEvent(new KeyEventArgs { RoutedEvent = InputElement.KeyDownEvent, Key = Key.Space });
        button.RaiseEvent(new KeyEventArgs { RoutedEvent = InputElement.KeyUpEvent, Key = Key.Space });
    }

    private static void Flush(Window window)
    {
        Dispatcher.UIThread.RunJobs();
        window.UpdateLayout();
        Dispatcher.UIThread.RunJobs();
    }

    private sealed class State : INotifyPropertyChanged
    {
        private bool _open;
        public bool Open
        {
            get => _open;
            set
            {
                if (_open == value) return;
                _open = value;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Open)));
            }
        }
        public event PropertyChangedEventHandler? PropertyChanged;
    }
}
