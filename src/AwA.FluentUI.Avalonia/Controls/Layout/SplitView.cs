using System;
using global::Avalonia;
using global::Avalonia.Controls;
using global::Avalonia.Controls.Presenters;
using global::Avalonia.Controls.Primitives;
using global::Avalonia.Controls.Shapes;
using global::Avalonia.Data;
using global::Avalonia.Media;
using global::Avalonia.Styling;
using NativeSplitView = global::Avalonia.Controls.SplitView;

namespace AwA.FluentUI.Avalonia;

/// <summary>A native Avalonia split layout with the original AwA standalone pane surface.</summary>
/// <remarks>
/// Pane placement, lengths, inline/overlay and compact modes, light dismissal, and cancelable
/// opening and closing events are provided by Avalonia. Compact modes reveal part of the same
/// pane. The inherited <see cref="NativeSplitView.PaneBackground"/> brush paints only the pane.
/// </remarks>
public sealed class SplitView : NativeSplitView
{
    private static readonly IBrush LightOverlay = Solid("#FFFFFF");
    private static readonly IBrush DarkOverlay = Solid("#282828");
    private static readonly IBrush LightStroke = Solid("#D1D1D1");
    private static readonly IBrush DarkStroke = Solid("#4D4D4D");

    private Border? _panePlate;
    private ContentPresenter? _paneContent;
    private IDisposable? _stockPaneFillOverride;

    public SplitView()
    {
        Classes.Add("aw-fluent-split-view");
        ActualThemeVariantChanged += (_, _) => UpdatePanePaint();
    }

    /// <summary>
    /// Requests a toggle without replacing an existing binding. The native
    /// opening or closing event can veto the change.
    /// </summary>
    public void TogglePane() => SetCurrentValue(IsPaneOpenProperty, !IsPaneOpen);

    protected override Type StyleKeyOverride => typeof(NativeSplitView);

    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        // Avalonia still owns PART_PaneRoot, its width/height/clip, placement, transitions,
        // light dismiss, and the native content presenter registrations.
        _panePlate = null;
        _paneContent = null;
        _stockPaneFillOverride?.Dispose();
        _stockPaneFillOverride = null;
        base.OnApplyTemplate(e);

        // Adapt the installed Fluent template only. Different/custom templates keep their paint.
        if (e.NameScope.Find<Panel>("PART_PaneRoot") is not { } root
            || e.NameScope.Find<ContentPresenter>("PART_PanePresenter") is not { } presenter
            || e.NameScope.Find<Rectangle>("HCPaneBorder") is null)
            return;

        // Fluent gives PaneBackground a themed fill even when not supplied. Override that
        // style-level default, not any local value or binding furnished by the consumer.
        _stockPaneFillOverride = SetValue(PaneBackgroundProperty, null, BindingPriority.StyleTrigger);
        // Replace only the stock template's PaneBackground binding: the plate below is
        // the sole painter, while a transparent root still receives inside-pane hit tests.
        root.Background = Brushes.Transparent;
        var plate = new Border { Name = "PART_AwASplitViewPanePlate", IsHitTestVisible = false };
        _panePlate = plate;
        _paneContent = presenter;
        root.Children.Insert(0, plate);
        UpdatePanePaint();
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == PaneBackgroundProperty || change.Property == IsPaneOpenProperty
            || change.Property == DisplayModeProperty || change.Property == PanePlacementProperty)
            UpdatePanePaint();
    }

    private void UpdatePanePaint()
    {
        if (_panePlate is not { } plate || _paneContent is not { } presenter)
            return;

        var overlayOpen = IsPaneOpen && DisplayMode is (SplitViewDisplayMode.Overlay or SplitViewDisplayMode.CompactOverlay);
        var dark = ActualThemeVariant == ThemeVariant.Dark;

        // AwA 024647 at 192 dpi: 512 pixels of the explicit #F2F2F2 pane, directly
        // adjacent to #F3F3F3 content. No root decoration, separator, or pane inset.
        var inset = overlayOpen ? new Thickness(1) : default;
        plate.Background = PaneBackground ?? (overlayOpen ? (dark ? DarkOverlay : LightOverlay) : Brushes.Transparent);
        plate.BorderBrush = overlayOpen ? (dark ? DarkStroke : LightStroke) : null;
        plate.BorderThickness = inset;
        plate.CornerRadius = overlayOpen ? PanePlacement switch
        {
            SplitViewPanePlacement.Left => new CornerRadius(0, 8, 8, 0),
            SplitViewPanePlacement.Right => new CornerRadius(8, 0, 0, 8),
            SplitViewPanePlacement.Top => new CornerRadius(0, 0, 8, 8),
            SplitViewPanePlacement.Bottom => new CornerRadius(8, 8, 0, 0),
            _ => default,
        } : default;
        presenter.SetCurrentValue(MarginProperty, inset);
    }

    private static IBrush Solid(string color) => new SolidColorBrush(Color.Parse(color));
}
