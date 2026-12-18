using System;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.Linq;
using global::Avalonia;
using global::Avalonia.Automation;
using global::Avalonia.Controls;
using global::Avalonia.Controls.Presenters;
using global::Avalonia.Controls.Primitives;
using global::Avalonia.Controls.Templates;
using global::Avalonia.Layout;
using global::Avalonia.Input;
using global::Avalonia.Data;
using global::Avalonia.Media;
using global::Avalonia.Styling;
using global::Avalonia.VisualTree;
using NativeButton = global::Avalonia.Controls.Button;

namespace AwA.FluentUI.Avalonia;

/// <summary>A labeled offset in the range, with an optional accessible detail.</summary>
public sealed record ScrollAnnotation(double Offset, string Label, string? Detail = null);

/// <summary>AwA scrollbar with native buttons anchored to named positions alongside the real track.</summary>
public sealed class AnnotatedScrollBar : ScrollBar
{
    private static readonly string[] NativePartNames =
        ["PART_TrackPlate", "PART_Track", "PART_Thumb", "PART_PageUpButton", "PART_PageDownButton"];

    public static readonly StyledProperty<IReadOnlyList<ScrollAnnotation>> LabelsProperty =
        AvaloniaProperty.Register<AnnotatedScrollBar, IReadOnlyList<ScrollAnnotation>>(nameof(Labels), [],
            validate: labels => labels is not null);

    private AnnotationPanel? _panel;
    private INotifyCollectionChanged? _observedLabels;
    private bool _isAttached;

    static AnnotatedScrollBar()
    {
        TemplateProperty.OverrideDefaultValue<AnnotatedScrollBar>(
            new FuncControlTemplate<AnnotatedScrollBar>((bar, scope) =>
            {
                // Reuse every actual track part and its original binding. Never overlay it with the labels.
                var template = TemplateProperty.GetDefaultValue(typeof(ScrollBar))!;
                var result = template.Build(bar)!;
                foreach (var name in NativePartNames)
                    if (result.NameScope.Find(name) is { } found)
                        scope.Register(name, found);
                var layout = new AnnotationPanel(result.Result) { Name = "PART_AnnotationPanel" };
                scope.Register(layout.Name, layout);
                return layout;
            }));
    }

    public AnnotatedScrollBar()
    {
        ActualThemeVariantChanged += (_, _) => UpdateCurrent();
        ResourcesChanged += (_, _) => UpdateCurrent();
    }

    /// <summary>Offsets outside the range appear at the nearest edge; close markers are suppressed.</summary>
    public IReadOnlyList<ScrollAnnotation> Labels { get => GetValue(LabelsProperty); set => SetValue(LabelsProperty, value); }

    /// <summary>Invoked when the pointer enters or keyboard focus arrives at a visible annotation.</summary>
    public Action<ScrollAnnotation>? DetailLabelRequested { get; set; }

    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        _panel = null;
        base.OnApplyTemplate(e);
        _panel = e.NameScope.Find("PART_AnnotationPanel") as AnnotationPanel;
        RebuildLabels();
    }

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        _isAttached = true;
        ObserveLabels(Labels as INotifyCollectionChanged);
        RebuildLabels();
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        _isAttached = false;
        ObserveLabels(null);
        base.OnDetachedFromVisualTree(e);
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == LabelsProperty)
        {
            if (_isAttached) ObserveLabels(Labels as INotifyCollectionChanged);
            RebuildLabels();
        }
        else if (change.Property == OrientationProperty || change.Property == MinimumProperty || change.Property == MaximumProperty)
            RebuildLabels();
        else if (change.Property == ValueProperty || change.Property == IsEffectivelyEnabledProperty || change.Property == ForegroundProperty)
            UpdateCurrent();
    }

    private void ObserveLabels(INotifyCollectionChanged? collection)
    {
        if (ReferenceEquals(collection, _observedLabels)) return;
        if (_observedLabels is not null) _observedLabels.CollectionChanged -= OnLabelsChanged;
        _observedLabels = collection;
        if (collection is not null) collection.CollectionChanged += OnLabelsChanged;
    }

    private void OnLabelsChanged(object? sender, NotifyCollectionChangedEventArgs e) => RebuildLabels();

    private void RebuildLabels()
    {
        if (_panel is not { } panel) return;
        panel.IsVertical = Orientation == Orientation.Vertical;
        var visible = new List<(ScrollAnnotation Label, double Ratio)>();
        double previous = -1;
        foreach (var label in Labels.Where(label => label is not null && double.IsFinite(label.Offset)).OrderBy(label => label.Offset))
        {
            double ratio = Math.Clamp((label.Offset - Minimum) / Math.Max(1, Maximum - Minimum), 0, 1);
            if (ratio - previous < .055) continue;
            visible.Add((label, ratio));
            previous = ratio;
        }

        // Keep button identity/focus when only native source metrics move.
        if (panel.Markers.Select(marker => (marker.Annotation, marker.Ratio)).SequenceEqual(visible))
        {
            panel.InvalidateMeasure();
            UpdateCurrent();
            return;
        }

        panel.SetMarkers(visible.Select(item => CreateMarker(item.Label, item.Ratio)));
        UpdateCurrent();
    }

    private AnnotationButton CreateMarker(ScrollAnnotation annotation, double ratio)
    {
        var marker = new AnnotationButton(annotation, ratio);
        marker.Click += (_, _) =>
        {
            if (!IsEffectivelyEnabled) return;
            SetCurrentValue(ValueProperty, Math.Clamp(annotation.Offset, Minimum, Maximum));
            OnScroll(ScrollEventType.EndScroll);
        };
        marker.PointerEntered += (_, _) =>
        {
            if (marker.IsEffectivelyEnabled) DetailLabelRequested?.Invoke(annotation);
        };
        marker.GotFocus += (_, e) =>
        {
            if (marker.IsEffectivelyEnabled && e.NavigationMethod is NavigationMethod.Tab or NavigationMethod.Directional) DetailLabelRequested?.Invoke(annotation);
        };
        return marker;
    }

    private void UpdateCurrent()
    {
        if (_panel is not { } panel) return;
        // The source picks the latest annotation at/below Value, even if crowding hid that marker.
        ScrollAnnotation? current = null;
        foreach (var label in Labels)
            if (label is not null && double.IsFinite(label.Offset) && label.Offset <= Value &&
                (current is null || current.Offset < label.Offset))
                current = label;

        var accent = Paint("AccentTextFillColorPrimaryBrush", "#005FB8", "#60CDFF");
        var muted = Foreground ?? Paint("TextFillColorSecondaryBrush", "#9E000000", "#C5FFFFFF");
        var disabled = Paint("TextFillColorDisabledBrush", "#5C000000", "#5DFFFFFF");
        var hover = Paint("SubtleFillColorSecondaryBrush", "#09000000", "#0FFFFFFF");
        foreach (var marker in panel.Markers)
        {
            bool selected = current == marker.Annotation;
            marker.Label.FontWeight = selected ? FontWeight.SemiBold : FontWeight.Normal;
            marker.Label.Foreground = !IsEffectivelyEnabled ? disabled : selected ? accent : muted;
            marker.HoverBackground = hover;
            marker.UpdateBackground();
        }
    }

    private IBrush Paint(string resource, string light, string dark)
    {
        var theme = ActualThemeVariant;
        if (this.TryFindResource(resource, theme, out var value) && value is IBrush brush) return brush;
        return Brush.Parse(theme == ThemeVariant.Dark || theme?.InheritVariant == ThemeVariant.Dark ? dark : light);
    }

    private sealed class AnnotationButton : NativeButton
    {
        protected override Type StyleKeyOverride => typeof(NativeButton);

        public ScrollAnnotation Annotation { get; }
        public double Ratio { get; }
        public TextBlock Label { get; }
        public IBrush? HoverBackground { get; set; }

        public AnnotationButton(ScrollAnnotation annotation, double ratio)
        {
            Annotation = annotation;
            Ratio = ratio;
            Label = new TextBlock { Text = annotation.Label, FontSize = 12, VerticalAlignment = VerticalAlignment.Center };
            AutomationProperties.SetAccessibilityView(Label, AccessibilityView.Raw);
            AutomationProperties.SetName(this, annotation.Detail ?? annotation.Label);
            Content = Label;
            Padding = new Thickness(6, 1);
            MinWidth = 0;
            MinHeight = 0;
            CornerRadius = new CornerRadius(4);
            Background = Brushes.Transparent;
            Template = new FuncControlTemplate<AnnotationButton>((_, scope) =>
            {
                var presenter = new ContentPresenter { Name = "PART_ContentPresenter" };
                scope.Register(presenter.Name, presenter);
                presenter.Bind(ContentPresenter.ContentProperty, new TemplateBinding { Property = ContentProperty });
                presenter.Bind(ContentPresenter.PaddingProperty, new TemplateBinding { Property = PaddingProperty });
                var plate = new global::Avalonia.Controls.Border { Child = presenter };
                plate.Bind(global::Avalonia.Controls.Border.BackgroundProperty, new TemplateBinding { Property = BackgroundProperty });
                plate.Bind(global::Avalonia.Controls.Border.CornerRadiusProperty, new TemplateBinding { Property = CornerRadiusProperty });
                return plate;
            });
        }

        protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
        {
            base.OnPropertyChanged(change);
            if (change.Property == IsPointerOverProperty || change.Property == IsEffectivelyEnabledProperty)
                UpdateBackground();
        }

        public void UpdateBackground() =>
            Background = IsEffectivelyEnabled && IsPointerOver ? HoverBackground ?? Brushes.Transparent : Brushes.Transparent;
    }

    private sealed class AnnotationPanel : Panel
    {
        private readonly Control _track;

        public AnnotationPanel(Control track)
        {
            _track = track;
            Children.Add(track);
            ClipToBounds = true;
        }

        public bool IsVertical { get; set; }
        public IEnumerable<AnnotationButton> Markers => Children.OfType<AnnotationButton>();

        public void SetMarkers(IEnumerable<AnnotationButton> markers)
        {
            while (Children.Count > 1) Children.RemoveAt(Children.Count - 1);
            foreach (var marker in markers) Children.Add(marker);
            InvalidateMeasure();
        }

        protected override Size MeasureOverride(Size availableSize)
        {
            const double track = 14;
            const double gap = 2;
            _track.Measure(IsVertical ? new Size(Math.Min(track, availableSize.Width), availableSize.Height)
                : new Size(availableSize.Width, Math.Min(track, availableSize.Height)));
            double cross = 0;
            var room = IsVertical
                ? new Size(Math.Max(0, availableSize.Width - track - gap), availableSize.Height)
                : new Size(availableSize.Width, Math.Max(0, availableSize.Height - track - gap));
            foreach (var marker in Markers)
            {
                marker.Measure(room);
                cross = Math.Max(cross, IsVertical ? marker.DesiredSize.Width : marker.DesiredSize.Height);
            }
            var total = cross > 0 ? track + gap + cross : track;
            return IsVertical ? new Size(total, _track.DesiredSize.Height) : new Size(_track.DesiredSize.Width, total);
        }

        protected override Size ArrangeOverride(Size finalSize)
        {
            const double gap = 2;
            double length = IsVertical ? finalSize.Height : finalSize.Width;
            double cross = IsVertical ? finalSize.Width : finalSize.Height;
            double track = Math.Min(14, cross);
            _track.Arrange(IsVertical ? new Rect(cross - track, 0, track, length) : new Rect(0, cross - track, length, track));
            foreach (var marker in Markers)
            {
                double along = Math.Min(length, IsVertical ? marker.DesiredSize.Height : marker.DesiredSize.Width);
                double span = Math.Min(Math.Max(0, cross - track - gap),
                    IsVertical ? marker.DesiredSize.Width : marker.DesiredSize.Height);
                double start = (length - along) * marker.Ratio;
                marker.Arrange(IsVertical
                    ? new Rect(Math.Max(0, cross - track - gap - span), start, span, along)
                    : new Rect(start, 0, along, span));
            }
            return finalSize;
        }
    }
}
