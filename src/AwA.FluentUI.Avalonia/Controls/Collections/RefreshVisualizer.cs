using System;
using System.Globalization;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Templates;
using Avalonia.Data;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Styling;
using NativeButton = global::Avalonia.Controls.Button;
using NativePathIcon = global::Avalonia.Controls.PathIcon;

namespace AwA.FluentUI.Avalonia;

/// <summary>Round AwA refresh indicator with a native button and optional caller content.</summary>
public sealed class RefreshVisualizer : ContentControl
{
    public static readonly StyledProperty<RefreshVisualizerState> StateProperty =
        AvaloniaProperty.Register<RefreshVisualizer, RefreshVisualizerState>(nameof(State));
    public static readonly StyledProperty<double> InteractionRatioProperty =
        AvaloniaProperty.Register<RefreshVisualizer, double>(nameof(InteractionRatio));

    private NativeButton? _button;
    private ContentPresenter? _payload;
    private NativePathIcon? _arrow;
    private ProgressRing? _progress;

    static RefreshVisualizer()
    {
        WidthProperty.OverrideDefaultValue<RefreshVisualizer>(40);
        HeightProperty.OverrideDefaultValue<RefreshVisualizer>(40);
        TemplateProperty.OverrideDefaultValue<RefreshVisualizer>(
            new FuncControlTemplate<RefreshVisualizer>((owner, scope) => owner.CreateVisual(scope)));
    }

    public RefreshVisualizerState State { get => GetValue(StateProperty); set => SetValue(StateProperty, value); }
    public double InteractionRatio { get => GetValue(InteractionRatioProperty); set => SetValue(InteractionRatioProperty, value); }
    public Action? RefreshRequested { get; set; }

    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        base.OnApplyTemplate(e);
        _button = e.NameScope.Find("PART_RefreshButton") as NativeButton;
        _payload = e.NameScope.Find("PART_ContentPresenter") as ContentPresenter;
        _arrow = e.NameScope.Find("PART_Arrow") as NativePathIcon;
        _progress = e.NameScope.Find("PART_Progress") as ProgressRing;
        Update();
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == StateProperty || change.Property == InteractionRatioProperty ||
            change.Property == ContentProperty || change.Property == AutomationProperties.NameProperty)
            Update();
    }

    private NativeButton CreateVisual(INameScope scope)
    {
        var payload = new ContentPresenter
        {
            Name = "PART_ContentPresenter", HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
        };
        payload.Bind(ContentPresenter.ContentProperty, new Binding(nameof(Content)) { Source = this });
        payload.Bind(ContentPresenter.ContentTemplateProperty, new Binding(nameof(ContentTemplate)) { Source = this });
        var arrow = RefreshChrome.CreateArrow();
        arrow.Name = "PART_Arrow";
        var progress = new ProgressRing
        {
            Name = "PART_Progress", Diameter = 20, Width = 20, Height = 20,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center, IsHitTestVisible = false,
        };
        AutomationProperties.SetIsControlElementOverride(progress, false);
        var button = new NativeButton
        {
            Name = "PART_RefreshButton", MinWidth = 0, MinHeight = 0,
            Padding = default, CornerRadius = new CornerRadius(20),
            HorizontalContentAlignment = HorizontalAlignment.Center,
            VerticalContentAlignment = VerticalAlignment.Center,
            HorizontalAlignment = HorizontalAlignment.Stretch, VerticalAlignment = VerticalAlignment.Stretch,
            Content = new Grid { Children = { arrow, progress, payload } },
        };
        RefreshChrome.ApplySurface(button, TemplatedControl.BackgroundProperty);
        RefreshChrome.ApplyGlyphBrush(progress, TemplatedControl.ForegroundProperty);
        button.Click += (_, _) => { if (State != RefreshVisualizerState.Refreshing && IsEffectivelyEnabled) RefreshRequested?.Invoke(); };
        foreach (var part in new Control[] { button, payload, arrow, progress }) scope.Register(part.Name!, part);
        return button;
    }

    private void Update()
    {
        if (_button is null || _payload is null || _arrow is null || _progress is null)
            return;
        bool busy = State == RefreshVisualizerState.Refreshing;
        bool showGlyph = State is RefreshVisualizerState.Idle or RefreshVisualizerState.Pending;
        _payload.IsVisible = Content is not null;
        _arrow.IsVisible = Content is null && showGlyph;
        _progress.IsVisible = Content is null && !showGlyph;
        _progress.IsActive = _progress.IsVisible;
        _progress.IsIndeterminate = busy;
        _progress.Value = double.IsFinite(InteractionRatio) ? Math.Clamp(InteractionRatio, 0, 1) * 100 : 0;
        _button.IsEnabled = !busy;
        bool zh = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "zh";
        var label = AutomationProperties.GetName(this);
        AutomationProperties.SetName(_button, !string.IsNullOrWhiteSpace(label) ? label :
            zh ? (busy ? "\u6b63\u5728\u5237\u65b0" : "\u5237\u65b0") : (busy ? "Refreshing" : "Refresh"));
    }
}

internal static class RefreshChrome
{
public static Border CreateNativeBadge()
    {
        var badge = new Border
        {
            Width = 40, Height = 40, CornerRadius = new CornerRadius(20),
            BoxShadow = BoxShadows.Parse("0 2 8 #26000000"), IsHitTestVisible = false,
            Child = CreateArrow(),
        };
        AutomationProperties.SetIsControlElementOverride(badge, false);
        ApplySurface(badge, Border.BackgroundProperty);
        return badge;
    }

    public static NativePathIcon CreateArrow()
    {
        // The Fluent icon path is rendered by Avalonia on all supported platforms.
        var arrow = new NativePathIcon
        {
            // PathIcon fills its geometry, so use an outlined body for the turn.
            Data = Geometry.Parse(
                "M19,3 L19,10 L12,10 L12,8 L16.3,8 A6.2,6.2 0 1,0 18,12 L20,12 A8.2,8.2 0 1,1 17,5.9 L17,3 Z"),
            Width = 20, Height = 20, HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center, IsHitTestVisible = false,
        };
        AutomationProperties.SetIsControlElementOverride(arrow, false);
        ApplyGlyphBrush(arrow, TemplatedControl.ForegroundProperty);
        return arrow;
    }

    public static void ApplySurface(Control target, AvaloniaProperty<IBrush?> property) =>
        Paint(target, property, "SolidBackgroundFillColorTertiaryBrush", "#FFFFFF", "#2C2C2C");

    public static void ApplyGlyphBrush(Control target, AvaloniaProperty<IBrush?> property) =>
        Paint(target, property, "AccentFillColorDefaultBrush", "#0067C0", "#4CC2FF");

    private static void Paint(Control target, AvaloniaProperty<IBrush?> property, string key, string light, string dark)
    {
        void Update()
        {
            var theme = target.ActualThemeVariant;
            if (target.TryFindResource(key, theme, out var value) && value is IBrush brush)
                target.SetCurrentValue(property, brush);
            else
            {
                bool isDark = theme == ThemeVariant.Dark || theme?.InheritVariant == ThemeVariant.Dark;
                target.SetCurrentValue(property, Brush.Parse(isDark ? dark : light));
            }
        }

        target.ActualThemeVariantChanged += (_, _) => Update();
        target.ResourcesChanged += (_, _) => Update();
        Update();
    }
}
