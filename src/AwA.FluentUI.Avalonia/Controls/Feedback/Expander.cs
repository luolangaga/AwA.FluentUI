using System;
using System.Globalization;
using System.Runtime.InteropServices;
using Avalonia;
using Avalonia.Animation.Easings;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Templates;
using Avalonia.Data;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Styling;
using Avalonia.Threading;
using Avalonia.VisualTree;
using NativeExpander = global::Avalonia.Controls.Expander;
using NativeToggle = global::Avalonia.Controls.Primitives.ToggleButton;

namespace AwA.FluentUI.Avalonia;

/// <summary>An AwA disclosure card with a native expansion model and independent header controls.</summary>
public class ExpanderBase : NativeExpander
{
    public static readonly StyledProperty<string?> DescriptionProperty =
        AvaloniaProperty.Register<ExpanderBase, string?>(nameof(Description));
    public static readonly StyledProperty<object?> HeaderIconProperty =
        AvaloniaProperty.Register<ExpanderBase, object?>(nameof(HeaderIcon));
    public static readonly StyledProperty<object?> HeaderControlsProperty =
        AvaloniaProperty.Register<ExpanderBase, object?>(nameof(HeaderControls));
    public static readonly StyledProperty<bool> DefaultIsExpandedProperty =
        AvaloniaProperty.Register<ExpanderBase, bool>(nameof(DefaultIsExpanded));
    public static readonly StyledProperty<bool> ReduceMotionProperty =
        AvaloniaProperty.Register<ExpanderBase, bool>(nameof(ReduceMotion));

    private static readonly IControlTemplate CardTemplate =
        new FuncControlTemplate<ExpanderBase>((owner, scope) => owner.CreateCard(scope));
    private static readonly IDataTemplate DefaultHeaderText = new FuncDataTemplate<string>((text, _) =>
        new TextBlock { Text = text, TextWrapping = TextWrapping.Wrap });
    private static readonly IControlTemplate ToggleTemplate = new FuncControlTemplate<NativeToggle>((_, _) =>
        new Border { Background = Brushes.Transparent });
    private static readonly ITemplate<Control> FocusTemplate = new FuncTemplate<Control>(() =>
        new HeaderFocusRing { IsHitTestVisible = false });

    private Control? _headerButton, _bodyPresenter;
    private DisclosureParts? _parts;

    static ExpanderBase()
    {
        TemplateProperty.OverrideDefaultValue<ExpanderBase>(CardTemplate);
        PaddingProperty.OverrideDefaultValue<ExpanderBase>(new Thickness(16));
        CornerRadiusProperty.OverrideDefaultValue<ExpanderBase>(new CornerRadius(4));
        BorderThicknessProperty.OverrideDefaultValue<ExpanderBase>(new Thickness(1));
        HorizontalContentAlignmentProperty.OverrideDefaultValue<ExpanderBase>(HorizontalAlignment.Center);
        VerticalContentAlignmentProperty.OverrideDefaultValue<ExpanderBase>(VerticalAlignment.Center);
        FontSizeProperty.OverrideDefaultValue<ExpanderBase>(14);
    }

    public ExpanderBase()
    {
        Classes.Add("aw-fluent-expander");
        Initialized += (_, _) =>
        {
            if (!IsSet(IsExpandedProperty) && DefaultIsExpanded)
                SetCurrentValue(IsExpandedProperty, true);
        };
        ActualThemeVariantChanged += (_, _) => UpdateCard();
        ResourcesChanged += (_, _) => UpdateCard();
    }

    public ExpanderBase(object? header, object? content) : this() => (Header, Content) = (header, content);

    public string? Description { get => GetValue(DescriptionProperty); set => SetValue(DescriptionProperty, value); }
    public object? HeaderIcon { get => GetValue(HeaderIconProperty); set => SetValue(HeaderIconProperty, value); }
    public object? HeaderControls { get => GetValue(HeaderControlsProperty); set => SetValue(HeaderControlsProperty, value); }
    public bool DefaultIsExpanded { get => GetValue(DefaultIsExpandedProperty); set => SetValue(DefaultIsExpandedProperty, value); }
    public bool ReduceMotion { get => GetValue(ReduceMotionProperty); set => SetValue(ReduceMotionProperty, value); }

    public event EventHandler<ExpanderStateChangedEventArgs>? IsExpandedChanged;

    public void Expand()
    {
        if (!IsExpanded) SetCurrentValue(IsExpandedProperty, true);
    }

    public void Collapse()
    {
        if (IsExpanded) SetCurrentValue(IsExpandedProperty, false);
    }

    public void Toggle()
    {
        if (IsEffectivelyEnabled) SetCurrentValue(IsExpandedProperty, !IsExpanded);
    }

    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        if (_parts is { } old)
        {
            old.Toggle.PropertyChanged -= TogglePropertyChanged;
            old.Reveal.Snap(IsExpanded);
        }
        base.OnApplyTemplate(e);
        _headerButton = e.NameScope.Find("ExpanderHeader") as Control;
        _bodyPresenter = e.NameScope.Find("PART_ContentPresenter") as Control;
        _parts = (e.NameScope.Find("PART_AwADisclosure") as DisclosureDock)?.Parts;
        if (_parts is { } parts)
        {
            parts.Toggle.PropertyChanged += TogglePropertyChanged;
            parts.Reveal.Snap(IsExpanded);
        }
        UpdateCard();
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == IsExpandedProperty)
        {
            _parts?.Reveal.SetExpanded(IsExpanded, ExpandDirection, ShouldSnap());
            UpdateCard();
            IsExpandedChanged?.Invoke(this, new ExpanderStateChangedEventArgs(IsExpanded));
        }
        else if (change.Property == ReduceMotionProperty || change.Property == ExpandDirectionProperty ||
                 change.Property == ContentTransitionProperty)
        {
            _parts?.Reveal.Snap(IsExpanded);
            UpdateCard();
        }
        else if (change.Property == HeaderIconProperty || change.Property == HeaderControlsProperty ||
                 change.Property == HeaderProperty || change.Property == HeaderTemplateProperty || change.Property == DescriptionProperty ||
                 change.Property == PaddingProperty || change.Property == BorderThicknessProperty ||
                 change.Property == CornerRadiusProperty || change.Property == BackgroundProperty ||
                 change.Property == ForegroundProperty || change.Property == BorderBrushProperty ||
                 change.Property == IsEffectivelyEnabledProperty || change.Property == AutomationProperties.NameProperty)
        {
            UpdateCard();
        }
    }

    private void TogglePropertyChanged(object? sender, AvaloniaPropertyChangedEventArgs change)
    {
        if (change.Property == InputElement.IsPointerOverProperty || change.Property == NativeToggle.IsPressedProperty)
            UpdateCard();
    }

    protected override void OnCollapsing(CancelRoutedEventArgs e)
    {
        var header = _headerButton;
        var body = _bodyPresenter;
        var focusManager = TopLevel.GetTopLevel(this)?.FocusManager;
        var focused = focusManager?.GetFocusedElement();
        base.OnCollapsing(e);
        if (e.Cancel || header is null || body is null || focusManager is null ||
            focused is not Visual focusedVisual || (body != focusedVisual && !body.IsVisualAncestorOf(focusedVisual)))
            return;
        Dispatcher.UIThread.Post(() =>
        {
            if (IsExpanded || _headerButton != header || TopLevel.GetTopLevel(this)?.FocusManager != focusManager)
                return;
            var current = focusManager.GetFocusedElement();
            if (current is null || ReferenceEquals(current, focused))
                header.Focus();
        });
    }

    private Control CreateCard(INameScope scope)
    {
        var toggle = new NativeToggle
        {
            Name = "ExpanderHeader", Template = ToggleTemplate, FocusAdorner = FocusTemplate,
            HorizontalAlignment = HorizontalAlignment.Stretch, VerticalAlignment = VerticalAlignment.Stretch,
        };
        toggle.Bind(NativeToggle.IsCheckedProperty, new Binding(nameof(IsExpanded)) { Source = this, Mode = BindingMode.TwoWay });

        var title = new ContentPresenter
        {
            Name = "PART_AwADisclosureTitle", IsHitTestVisible = false, FontSize = 14,
            [!ContentPresenter.ContentProperty] = this[!HeaderProperty],
        };
        var detail = new TextBlock
        {
            Name = "PART_AwADisclosureDescription", IsHitTestVisible = false, FontSize = 12,
            TextWrapping = TextWrapping.Wrap,
        };
        var heading = new StackPanel
        {
            Spacing = 2, IsHitTestVisible = false, VerticalAlignment = VerticalAlignment.Center,
            Children = { title, detail },
        };
        Grid.SetColumn(heading, 1);
        var icon = new ContentPresenter
        {
            Name = "PART_AwADisclosureIcon", IsHitTestVisible = false,
            VerticalAlignment = VerticalAlignment.Center,
        };
        var tools = new ContentPresenter
        {
            Name = "PART_AwADisclosureTools",
            VerticalAlignment = VerticalAlignment.Center,
        };
        Grid.SetColumn(tools, 2);

        var glyph = new Chevron
        {
            Name = "PART_AwADisclosureChevron", IsHitTestVisible = false, Width = 12, Height = 12,
            HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center,
        };
        var arrowPlate = new Border
        {
            Name = "PART_AwADisclosureArrowPlate", Width = 32, Height = 32, CornerRadius = new CornerRadius(4),
            IsHitTestVisible = false, VerticalAlignment = VerticalAlignment.Center, Child = glyph,
        };
        Grid.SetColumn(arrowPlate, 3);

        // Presentation and actual toggle are siblings: no routed Click from a tools control
        // can arrive at the toggle. No opaque hit-test surface sits above the toggle.
        var layout = new DisclosureHeaderLayout(icon, heading, tools)
        {
            ColumnDefinitions = new ColumnDefinitions("Auto,*,Auto,32"), Margin = new Thickness(16, 0, 8, 0),
            Children = { icon, heading, tools, arrowPlate },
        };
        var header = new Border
        {
            Name = "PART_AwADisclosureHeader", MinHeight = 48, BackgroundSizing = BackgroundSizing.InnerBorderEdge,
            Child = new Grid { Children = { toggle, layout } },
        };

        var bodyContent = new ContentPresenter
        {
            Name = "PART_ContentPresenter",
            [!ContentPresenter.ContentProperty] = this[!ContentProperty],
            [!ContentPresenter.ContentTemplateProperty] = this[!ContentTemplateProperty],
            [!ContentPresenter.HorizontalContentAlignmentProperty] = this[!HorizontalContentAlignmentProperty],
            [!ContentPresenter.VerticalContentAlignmentProperty] = this[!VerticalContentAlignmentProperty],
        };
        var body = new Border
        {
            Name = "PART_AwADisclosureBody", MinHeight = 48, BackgroundSizing = BackgroundSizing.InnerBorderEdge,
            Child = bodyContent,
        };
        var reveal = new DisclosureReveal { Name = "PART_AwADisclosureReveal", Child = body, ClipToBounds = true };
        var parts = new DisclosureParts(toggle, title, detail, icon, tools, heading, glyph, arrowPlate, header, body, bodyContent, reveal);
        var root = new DisclosureDock(parts) { Name = "PART_AwADisclosure", Children = { header, reveal } };
        foreach (var part in new Control[] { root, toggle, title, detail, icon, tools, glyph, arrowPlate, header, body, bodyContent, reveal })
            scope.Register(part.Name!, part);
        return root;
    }

    private void UpdateCard()
    {
        if (_parts is not { } p) return;
        var direction = ExpandDirection;
        p.Title.IsVisible = Header is not null;
        p.Title.ContentTemplate = HeaderTemplate ?? (Header is string ? DefaultHeaderText : null);
        p.Detail.Text = Description;
        p.Detail.IsVisible = !string.IsNullOrWhiteSpace(Description);
        if (!ReferenceEquals(p.Icon.Tag, HeaderIcon))
        {
            p.Icon.Tag = HeaderIcon;
            p.Icon.Content = HeaderIcon is Geometry path ? new PathIcon { Data = path, Width = 20, Height = 20 } : HeaderIcon;
        }
        p.Icon.IsVisible = HeaderIcon is not null;
        p.Tools.Content = HeaderControls;
        p.Tools.IsVisible = HeaderControls is not null;
        var customName = AutomationProperties.GetName(this);
        var fallback = CultureInfo.CurrentCulture.TwoLetterISOLanguageName == "zh" ? "展开或折叠详细信息" : "Expand or collapse details";
        AutomationProperties.SetName(p.Toggle, string.IsNullOrWhiteSpace(customName) ? Header as string ?? fallback : customName);

        DockPanel.SetDock(p.Header, direction switch
        {
            ExpandDirection.Up => Dock.Bottom,
            ExpandDirection.Left => Dock.Right,
            ExpandDirection.Right => Dock.Left,
            _ => Dock.Top,
        });
        var radius = CornerRadius;
        var stroke = BorderThickness;
        p.Header.CornerRadius = !IsExpanded ? radius : direction switch
        {
            ExpandDirection.Up => new CornerRadius(0, 0, radius.BottomRight, radius.BottomLeft),
            ExpandDirection.Left => new CornerRadius(0, radius.TopRight, radius.BottomRight, 0),
            ExpandDirection.Right => new CornerRadius(radius.TopLeft, 0, 0, radius.BottomLeft),
            _ => new CornerRadius(radius.TopLeft, radius.TopRight, 0, 0),
        };
        p.Body.CornerRadius = direction switch
        {
            ExpandDirection.Up => new CornerRadius(radius.TopLeft, radius.TopRight, 0, 0),
            ExpandDirection.Left => new CornerRadius(radius.TopLeft, 0, 0, radius.BottomLeft),
            ExpandDirection.Right => new CornerRadius(0, radius.TopRight, radius.BottomRight, 0),
            _ => new CornerRadius(0, 0, radius.BottomRight, radius.BottomLeft),
        };
        p.Header.BorderThickness = stroke;
        p.Body.BorderThickness = direction switch
        {
            ExpandDirection.Up => new Thickness(stroke.Left, stroke.Top, stroke.Right, 0),
            ExpandDirection.Left => new Thickness(stroke.Left, stroke.Top, 0, stroke.Bottom),
            ExpandDirection.Right => new Thickness(0, stroke.Top, stroke.Right, stroke.Bottom),
            _ => new Thickness(stroke.Left, 0, stroke.Right, stroke.Bottom),
        };
        p.Body.Padding = Padding;
        p.Glyph.SetAngle(direction switch
        {
            ExpandDirection.Up => IsExpanded ? 0 : 180,
            ExpandDirection.Left => IsExpanded ? -90 : 90,
            ExpandDirection.Right => IsExpanded ? 90 : -90,
            _ => IsExpanded ? 180 : 0,
        });

        var variant = ActualThemeVariant;
        bool dark = variant == ThemeVariant.Dark || variant?.InheritVariant == ThemeVariant.Dark;
        bool contrast = variant?.Key.ToString()?.Contains("contrast", StringComparison.OrdinalIgnoreCase) == true;
        var text = (IsSet(ForegroundProperty) ? Foreground : null) ?? BrushFor(IsEffectivelyEnabled ? "ExpanderHeaderForeground" : "ExpanderHeaderDisabledForeground",
            contrast ? (dark ? 0xFFFFFFFFu : 0xFF000000u) :
            IsEffectivelyEnabled ? (dark ? 0xFFFFFFFFu : 0xE4000000u) : (dark ? 0x5DFFFFFFu : 0x5C000000u));
        p.Header.Background = BrushFor("ExpanderHeaderBackground", contrast ? (dark ? 0xFF000000u : 0xFFFFFFFFu) :
            dark ? 0x0DFFFFFFu : 0xB3FFFFFFu);
        p.Body.Background = Background ?? BrushFor("ExpanderContentBackground", contrast ? (dark ? 0xFF000000u : 0xFFFFFFFFu) :
            dark ? 0x08FFFFFFu : 0x80F6F6F6u);
        var borderArgb = contrast ? (dark ? 0xFFFFFFFFu : 0xFF000000u) : dark ? 0x19000000u : 0x0F000000u;
        p.Header.BorderBrush = BorderBrush ?? BrushFor(IsEffectivelyEnabled ? "ExpanderHeaderBorderBrush" :
            "ExpanderHeaderDisabledBorderBrush", borderArgb);
        p.Body.BorderBrush = BorderBrush ?? BrushFor("ExpanderContentBorderBrush", borderArgb);
        p.Title.Foreground = p.Icon.Foreground = p.BodyContent.Foreground = text;
        p.Glyph.Fill = IsEffectivelyEnabled && !contrast ? BrushFor("ExpanderChevronForeground", dark ? 0xFFFFFFFFu : 0xE4000000u) : text;
        p.Detail.Foreground = contrast ? text : BrushFor("TextFillColorSecondaryBrush", dark ? 0xC5FFFFFFu : 0x9E000000u);
        p.ArrowPlate.Background = !IsEffectivelyEnabled ? Brushes.Transparent :
            p.Toggle.IsPressed ? BrushFor("ExpanderChevronPressedBackground", dark ? 0x0AFFFFFFu : 0x06000000u) :
            p.Toggle.IsPointerOver ? BrushFor("ExpanderChevronPointerOverBackground", dark ? 0x0FFFFFFFu : 0x09000000u) : Brushes.Transparent;
    }

    private IBrush BrushFor(string key, uint fallback) =>
        this.TryFindResource(key, ActualThemeVariant, out var value) ? value switch
        {
            IBrush brush => brush,
            Color color => new SolidColorBrush(color),
            _ => new SolidColorBrush(Color.FromUInt32(fallback)),
        } : new SolidColorBrush(Color.FromUInt32(fallback));

    private bool ShouldSnap() => ReduceMotion || ContentTransition is not null ||
        ExpandDirection is ExpandDirection.Left or ExpandDirection.Right ||
        (OperatingSystem.IsWindows() && SystemParametersInfo(0x1042, 0, out var enabled, 0) && !enabled);

    [DllImport("user32.dll", EntryPoint = "SystemParametersInfoW", ExactSpelling = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool SystemParametersInfo(uint action, uint value, [MarshalAs(UnmanagedType.Bool)] out bool result, uint flags);

    private sealed record DisclosureParts(NativeToggle Toggle, ContentPresenter Title, TextBlock Detail,
        ContentPresenter Icon, ContentPresenter Tools, StackPanel Heading, Chevron Glyph, Border ArrowPlate,
        Border Header, Border Body, ContentPresenter BodyContent, DisclosureReveal Reveal);

    private sealed class DisclosureHeaderLayout(Control icon, Control heading, Control tools) : Grid
    {
        protected override Size MeasureOverride(Size available)
        {
            // Preserve the reference's 16/8-DIP gaps when the heading fits. When
            // a badge/tool would force one unnecessary line break, give back
            // some of that whitespace before wrapping real content in the star column.
            var natural = new Size(double.PositiveInfinity, available.Height);
            icon.Measure(natural);
            heading.Measure(natural);
            tools.Measure(natural);
            double NaturalWidth(Control child) => child.IsVisible
                ? Math.Max(0, child.DesiredSize.Width - child.Margin.Left - child.Margin.Right) : 0;
            double leading = icon.IsVisible ? 16 : 0;
            double beforeAction = 8;
            double afterAction = tools.IsVisible ? 8 : 0;
            double missing = Math.Max(0, 32 + NaturalWidth(icon) + NaturalWidth(heading) + NaturalWidth(tools) +
                leading + beforeAction + afterAction - available.Width);
            leading -= Retract(ref missing, icon.IsVisible ? 8 : 0);
            beforeAction -= Retract(ref missing, 4);
            afterAction -= Retract(ref missing, tools.IsVisible ? 4 : 0);
            SetMargin(icon, new Thickness(0, 0, leading, 0));
            SetMargin(heading, new Thickness(0, 0, tools.IsVisible ? 0 : beforeAction, 0));
            SetMargin(tools, new Thickness(tools.IsVisible ? beforeAction : 0, 0, afterAction, 0));
            return base.MeasureOverride(available);
        }

        private static double Retract(ref double missing, double available)
        {
            double adjustment = Math.Min(missing, available);
            missing -= adjustment;
            return adjustment;
        }

        private static void SetMargin(Control child, Thickness margin)
        {
            if (child.Margin != margin) child.Margin = margin;
        }
    }

    private sealed class DisclosureDock(DisclosureParts parts) : DockPanel
    {
        internal DisclosureParts Parts { get; } = parts;
    }

    private sealed class DisclosureReveal : Decorator
    {
        private static readonly Easing Enter = new SplineEasing(0, 0, 0, 1);
        private static readonly Easing Exit = new SplineEasing(1, 1, 0, 1);
        private double _progress;
        private int _generation;
        private bool _up;

        internal void Snap(bool expanded)
        {
            _generation++;
            _progress = expanded ? 1 : 0;
            IsVisible = expanded;
            IsHitTestVisible = expanded;
            KeyboardNavigation.SetTabNavigation(this, expanded ? KeyboardNavigationMode.Continue : KeyboardNavigationMode.None);
            InvalidateArrange();
        }

        internal void SetExpanded(bool expanded, ExpandDirection direction, bool immediate)
        {
            var root = TopLevel.GetTopLevel(this);
            if (immediate || root is null || (!expanded && !IsVisible))
            {
                Snap(expanded);
                return;
            }
            _up = direction == ExpandDirection.Up;
            IsVisible = true;
            IsHitTestVisible = expanded;
            KeyboardNavigation.SetTabNavigation(this, expanded ? KeyboardNavigationMode.Continue : KeyboardNavigationMode.None);
            double from = _progress, to = expanded ? 1 : 0;
            var easing = expanded ? Enter : Exit;
            int generation = ++_generation;
            TimeSpan? start = null;
            root.RequestAnimationFrame(Advance);

            void Advance(TimeSpan now)
            {
                if (generation != _generation) return;
                if (TopLevel.GetTopLevel(this) is null)
                {
                    Snap(expanded);
                    return;
                }
                start ??= now;
                var fraction = Math.Clamp((now - start.Value).TotalMilliseconds / (expanded ? 333 : 167), 0, 1);
                if (fraction >= 1)
                {
                    Snap(expanded);
                    return;
                }
                _progress = from + (to - from) * easing.Ease(fraction);
                InvalidateArrange();
                root.RequestAnimationFrame(Advance);
            }
        }

        protected override Size ArrangeOverride(Size finalSize)
        {
            var offset = (1 - _progress) * finalSize.Height * (_up ? 1 : -1);
            Child?.Arrange(new Rect(0, offset, finalSize.Width, finalSize.Height));
            return finalSize;
        }
    }

    private sealed class Chevron : Control
    {
        private static readonly Geometry Outline = Geometry.Parse(
            "M -3.854 -2.104 C -3.659 -2.299 -3.341 -2.299 -3.146 -2.104 L 0 1.043 L 3.146 -2.104 " +
            "C 3.341 -2.299 3.659 -2.299 3.854 -2.104 C 4.049 -1.909 4.049 -1.591 3.854 -1.396 " +
            "L .354 2.104 C .159 2.299 -.159 2.299 -.354 2.104 L -3.854 -1.396 " +
            "C -4.049 -1.591 -4.049 -1.909 -3.854 -2.104 Z");
        private double _angle;
        private IBrush? _fill;

        internal IBrush? Fill
        {
            set
            {
                _fill = value;
                InvalidateVisual();
            }
        }

        internal void SetAngle(double angle)
        {
            if (_angle == angle) return;
            _angle = angle;
            InvalidateVisual();
        }

        public override void Render(DrawingContext context)
        {
            using var transform = context.PushTransform(Matrix.CreateRotation(_angle * Math.PI / 180) *
                Matrix.CreateTranslation(Bounds.Width / 2, Bounds.Height / 2));
            context.DrawGeometry(_fill, null, Outline);
        }
    }

    private sealed class HeaderFocusRing : Control
    {
        public override void Render(DrawingContext context)
        {
            if (Bounds.Width < 8 || Bounds.Height < 8) return;
            bool dark = ActualThemeVariant == ThemeVariant.Dark || ActualThemeVariant?.InheritVariant == ThemeVariant.Dark;
            var bounds = new Rect(Bounds.Size);
            context.DrawRectangle(null, new Pen(dark ? Brushes.Black : Brushes.White), bounds.Deflate(2.5), 2, 2);
            context.DrawRectangle(null, new Pen(dark ? Brushes.White : Brushes.Black, 2), bounds.Deflate(1), 3, 3);
        }
    }
}

public sealed class ExpanderStateChangedEventArgs(bool isExpanded) : EventArgs
{
    public bool IsExpanded { get; } = isExpanded;
}

/// <summary>The usual AwA expander; inherits the full disclosure-card surface.</summary>
public class Expander : ExpanderBase
{
    public Expander() { }
    public Expander(object? header, object? content) : base(header, content) { }
}
