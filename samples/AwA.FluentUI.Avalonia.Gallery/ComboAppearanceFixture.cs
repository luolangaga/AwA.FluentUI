using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Layout;
using Avalonia.Input;
using Avalonia.Input.Raw;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Avalonia.Media;
using Avalonia.Styling;

namespace AwA.FluentUI.Avalonia.Gallery;

internal static class ComboAppearanceFixture
{
    public const string Title = "AwA Avalonia Combo Appearance Acceptance";

    public static Window Create(bool editable = false, bool dark = false, bool overlay = false, bool replay = false, bool replayKeyboard = false) =>
        editable ? CreateEditable(replayKeyboard) : CreateColors(dark, overlay, replay);

    private static Window CreateColors(bool dark, bool overlay, bool replay)
    {
        var combo = new ComboBox(new[] { "Blue", "Green", "Red", "Yellow" })
        {
            Width = 200, SelectedIndex = 1, PlaceholderText = "Pick a color",
            HorizontalAlignment = HorizontalAlignment.Left,
        };
        if (overlay)
        {
            // A separate opt-in sample pre-arms capture against the owning window.
            // Ordinary Colors continues through Avalonia's separate native popup.
            combo.TemplateApplied += (_, e) =>
            {
                if (e.NameScope.Find<Popup>("PART_Popup") is { } popup)
                    popup.ShouldUseOverlayLayer = true;
            };
        }
        var field = combo.WithHeader("Colors");
        AutomationProperties.SetName(combo, "Colors");
        AutomationProperties.SetAutomationId(combo, "AwAComboAppearanceColors");
        field.Width = 200;
        field.HorizontalAlignment = HorizontalAlignment.Left;

        var surface = new StackPanel { Margin = new Thickness(35, 96, 28, 32), Children = { field } };
        if (replay)
        {
            var button = new Button("Replay quick cancellation") { Margin = new Thickness(0, 24, 0, 0) };
            var status = new TextBlock { Text = "Replay pending" };
            surface.Children.Add(status);
            var holdMilliseconds = Environment.GetEnvironmentVariable("AWA_COMBO_CHEVRON_REPLAY_HOLD_MS") == "350" ? 350 : 30;
            button.Click += (_, _) => DispatcherTimer.RunOnce(() =>
            {
                if (TopLevel.GetTopLevel(combo) is not { } root) return;
                var face = combo.GetVisualDescendants().OfType<PathIcon>().FirstOrDefault();
                if (face?.GetVisualParent() is not Grid field) { status.Text = "Replay missing field"; return; }
                var point = field.TranslatePoint(new Point(field.Bounds.Width / 2, field.Bounds.Height / 2), root);
                if (point is not Point position) { status.Text = "Replay missing point"; return; }
                // Local routed test events; no input goes to the desktop or another app.
                var pointer = new Pointer(186, PointerType.Mouse, true);
                var press = new PointerPointProperties(RawInputModifiers.LeftMouseButton, PointerUpdateKind.LeftButtonPressed);
                var pressQpc = System.Diagnostics.Stopwatch.GetTimestamp();
                face.RaiseEvent(new PointerPressedEventArgs(face, pointer, root, position, (ulong)Environment.TickCount64,
                    press, KeyModifiers.None));
                DispatcherTimer.RunOnce(() =>
                {
                    var cancelQpc = System.Diagnostics.Stopwatch.GetTimestamp();
                    combo.RaiseEvent(new PointerCaptureLostEventArgs(combo, pointer));
                    pointer.Dispose();
                    status.Text = $"Replay QPC {holdMilliseconds} {pressQpc} {cancelQpc} {System.Diagnostics.Stopwatch.Frequency}";
                }, TimeSpan.FromMilliseconds(holdMilliseconds));
            }, TimeSpan.FromMilliseconds(350));
            surface.Children.Add(button);
        }
        return new FluentWindow
        {
            Title = Title, ShowActivated = false, Width = 560, Height = 390, MinWidth = 360, MinHeight = 300,
            RequestedThemeVariant = dark ? ThemeVariant.Dark : ThemeVariant.Light,
            Background = new SolidColorBrush(Color.Parse(dark ? "#202020" : "#F3F3F3")),
            Content = surface,
        };
    }

    private static Window CreateEditable(bool replayKeyboard)
    {
        var combo = new ComboBox(new[] { "8", "9", "10", "11", "12", "14", "16", "18", "20", "24", "28", "36", "48", "72" })
        {
            Width = 200, SelectedIndex = 2, IsEditable = true,
            HorizontalAlignment = HorizontalAlignment.Left,
        };
        AutomationProperties.SetName(combo, "Font Size fixture");
        AutomationProperties.SetAutomationId(combo, "AwAComboAppearanceFontSize");
        var field = combo.WithHeader("Font Size");
        field.Width = 200;
        field.HorizontalAlignment = HorizontalAlignment.Left;
        Control content = field;
        if (replayKeyboard)
        {
            global::Avalonia.Controls.TextBox? nativeEditor = null;
            Popup? popup = null;
            combo.TemplateApplied += (_, e) =>
            {
                nativeEditor = e.NameScope.Find<global::Avalonia.Controls.TextBox>("PART_EditableTextBox");
                popup = e.NameScope.Find<Popup>("PART_Popup");
            };
            var replay = new Button("Replay Font Size Up");
            var status = new TextBlock { Text = "Editable keyboard awaiting replay" };
            replay.Click += (_, _) =>
            {
                if (nativeEditor is not { } editor || popup is not { } panel || combo.IsDropDownOpen) return;
                editor.Focus(NavigationMethod.Tab);
                editor.RaiseEvent(new KeyEventArgs
                {
                    RoutedEvent = InputElement.KeyDownEvent, Source = editor, Key = Key.Up, PhysicalKey = PhysicalKey.ArrowUp,
                });
                DispatcherTimer.RunOnce(() =>
                {
                    var rows = Enumerable.Range(0, combo.ItemCount).Select(combo.ContainerFromIndex)
                        .OfType<ComboBoxItem>().Where(row => row.IsVisible && row.Bounds.Height > 0).ToArray();
                    var above = rows.Length == 14 && panel.IsOpen &&
                        rows[^1].PointToScreen(new Point(0, rows[^1].Bounds.Height)).Y <=
                            editor.PointToScreen(default).Y;
                    status.Text = $"Arrow Up: open {combo.IsDropDownOpen}; value {editor.Text}; rows {rows.Length}; above {above}; index {combo.SelectedIndex}";
                }, TimeSpan.FromMilliseconds(450));
            };
            content = new StackPanel
            {
                Spacing = 8, Children =
                {
                    new StackPanel { Orientation = Orientation.Horizontal, Spacing = 16, Children = { field, replay } }, status,
                },
            };
        }
        return new Window
        {
            Title = Title, ShowActivated = false, Width = replayKeyboard ? 450 : 300, Height = 740,
            WindowDecorations = WindowDecorations.None, RequestedThemeVariant = ThemeVariant.Light,
            Background = new SolidColorBrush(Color.FromRgb(243, 243, 243)),
            Content = new StackPanel { Margin = new Thickness(28, 615, 28, 0), Children = { content } },
        };
    }
}
