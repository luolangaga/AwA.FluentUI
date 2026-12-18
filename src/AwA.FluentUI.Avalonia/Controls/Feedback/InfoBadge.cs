using System;
using System.Globalization;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Automation.Peers;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Templates;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Styling;

namespace AwA.FluentUI.Avalonia;

public enum InfoBadgeDisplayKind
{
    Dot,
    Icon,
    Value,
}

/// <summary>A compact, non-interactive notification indicator.</summary>
public class InfoBadge : TemplatedControl
{
    public static readonly StyledProperty<int> ValueProperty =
        AvaloniaProperty.Register<InfoBadge, int>(nameof(Value), -1, validate: value => value >= -1);
    public static readonly StyledProperty<object?> IconSourceProperty =
        AvaloniaProperty.Register<InfoBadge, object?>(nameof(IconSource));
    public static readonly StyledProperty<string?> AccessibleLabelProperty =
        AvaloniaProperty.Register<InfoBadge, string?>(nameof(AccessibleLabel));
    public static readonly DirectProperty<InfoBadge, InfoBadgeDisplayKind> DisplayKindProperty =
        AvaloniaProperty.RegisterDirect<InfoBadge, InfoBadgeDisplayKind>(nameof(DisplayKind), badge => badge.DisplayKind);

    private static readonly IBrush LightAccent = Brush.Parse("#005FB8");
    private static readonly IBrush DarkAccent = Brush.Parse("#60CDFF");

    private static readonly IControlTemplate DefaultTemplate = new FuncControlTemplate((control, scope) =>
    {
        var badge = (InfoBadge)control;
        var label = new TextBlock
        {
            VerticalAlignment = VerticalAlignment.Center,
            HorizontalAlignment = HorizontalAlignment.Center,
            [!TextBlock.FontSizeProperty] = badge[!FontSizeProperty],
            [!TextBlock.FontFamilyProperty] = badge[!FontFamilyProperty],
            [!TextBlock.FontWeightProperty] = badge[!FontWeightProperty],
        };
        var icon = new ContentControl
        {
            VerticalContentAlignment = VerticalAlignment.Center,
            HorizontalContentAlignment = HorizontalAlignment.Center,
        };
        var root = new Border
        {
            Name = "PART_Badge",
            Child = new Grid { Children = { label, icon } },
            [!Border.BorderBrushProperty] = badge[!BorderBrushProperty],
            [!Border.BorderThicknessProperty] = badge[!BorderThicknessProperty],
        };
        scope.Register("PART_Badge", root);
        scope.Register("PART_Value", label);
        scope.Register("PART_Icon", icon);
        return root;
    });

    private InfoBadgeDisplayKind _displayKind;
    private Border? _root;
    private TextBlock? _label;
    private ContentControl? _icon;

    static InfoBadge()
    {
        TemplateProperty.OverrideDefaultValue<InfoBadge>(DefaultTemplate);
        HorizontalAlignmentProperty.OverrideDefaultValue<InfoBadge>(HorizontalAlignment.Center);
        VerticalAlignmentProperty.OverrideDefaultValue<InfoBadge>(VerticalAlignment.Center);
        FocusableProperty.OverrideDefaultValue<InfoBadge>(false);
        IsHitTestVisibleProperty.OverrideDefaultValue<InfoBadge>(false);
        FontSizeProperty.OverrideDefaultValue<InfoBadge>(11);
    }

    public InfoBadge()
    {
        ActualThemeVariantChanged += (_, _) => UpdateView();
        UpdateDisplayKind();
    }

    /// <summary>A nonnegative count takes precedence over the icon. -1 means no count.</summary>
    public int Value { get => GetValue(ValueProperty); set => SetValue(ValueProperty, value); }

    /// <summary>A native Avalonia control, image, or text glyph shown when Value is -1.</summary>
    public object? IconSource { get => GetValue(IconSourceProperty); set => SetValue(IconSourceProperty, value); }

    /// <summary>Optional localized description, such as “5 unread messages”.</summary>
    public string? AccessibleLabel { get => GetValue(AccessibleLabelProperty); set => SetValue(AccessibleLabelProperty, value); }

    public InfoBadgeDisplayKind DisplayKind => _displayKind;

    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        base.OnApplyTemplate(e);
        _root = e.NameScope.Find("PART_Badge") as Border;
        _label = e.NameScope.Find("PART_Value") as TextBlock;
        _icon = e.NameScope.Find("PART_Icon") as ContentControl;
        UpdateView();
    }

    protected override AutomationPeer OnCreateAutomationPeer() => new InfoBadgePeer(this);

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == ValueProperty || change.Property == IconSourceProperty)
        {
            UpdateDisplayKind();
            UpdateView();
        }
        else if (change.Property == BackgroundProperty || change.Property == ForegroundProperty ||
                 change.Property == PaddingProperty || change.Property == CornerRadiusProperty)
        {
            UpdateView();
        }

        if ((change.Property == ValueProperty || change.Property == IconSourceProperty ||
             change.Property == AccessibleLabelProperty) &&
            ControlAutomationPeer.FromElement(this) is InfoBadgePeer peer)
            peer.NotifyNameChanged();
    }

    private void UpdateDisplayKind()
    {
        var kind = Value >= 0 ? InfoBadgeDisplayKind.Value :
            IconSource is not null ? InfoBadgeDisplayKind.Icon : InfoBadgeDisplayKind.Dot;

        SetAndRaise(DisplayKindProperty, ref _displayKind, kind);
        PseudoClasses.Set(":dot", kind == InfoBadgeDisplayKind.Dot);
        PseudoClasses.Set(":icon", kind == InfoBadgeDisplayKind.Icon);
        PseudoClasses.Set(":value", kind == InfoBadgeDisplayKind.Value);
    }

    private void UpdateView()
    {
        if (_root is not { } root || _label is not { } label || _icon is not { } icon)
            return;

        var isDot = DisplayKind == InfoBadgeDisplayKind.Dot;
        var isValue = DisplayKind == InfoBadgeDisplayKind.Value;
        var isIcon = DisplayKind == InfoBadgeDisplayKind.Icon;
        var isDark = ActualThemeVariant == ThemeVariant.Dark;
        var height = isDot ? 4 : 16;
        root.MinHeight = height;
        root.MinWidth = height;
        root.Background = Background ?? (isDark ? DarkAccent : LightAccent);
        root.CornerRadius = CornerRadius == default ? new CornerRadius(height / 2d) : CornerRadius;
        root.Padding = isDot ? Padding : new Thickness(Padding.Left + 4, Padding.Top, Padding.Right + 4, Padding.Bottom);
        var foreground = Foreground ?? (isDark ? Brushes.Black : Brushes.White);
        label.IsVisible = isValue;
        label.Text = isValue ? Value.ToString(CultureInfo.CurrentCulture) : null;
        label.Foreground = foreground;
        icon.Foreground = foreground;
        icon.IsVisible = isIcon;
        if (!isIcon)
            icon.Content = null;
        else if (IconSource is IImage image)
        {
            if (icon.Content is not Image imageView || imageView.Source != image)
                icon.Content = new Image { Source = image, Width = 12, Height = 8, Stretch = Stretch.Uniform };
        }
        else
            icon.Content = IconSource;
    }

    private sealed class InfoBadgePeer : ControlAutomationPeer
    {
        private readonly InfoBadge _badge;
        private string? _previousName;

        public InfoBadgePeer(InfoBadge badge) : base(badge)
        {
            _badge = badge;
            _previousName = GetNameCore();
        }

        protected override string GetClassNameCore() => nameof(InfoBadge);
        protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.Text;

        protected override string GetNameCore()
        {
            if (base.GetNameCore() is { } attached && !string.IsNullOrWhiteSpace(attached))
                return attached;
            if (_badge.AccessibleLabel is { } label && !string.IsNullOrWhiteSpace(label))
                return label;
            return _badge.DisplayKind == InfoBadgeDisplayKind.Value ?
                _badge.Value.ToString(CultureInfo.CurrentCulture) : "Notification";
        }

        public void NotifyNameChanged()
        {
            var updated = GetNameCore();
            var previous = _previousName;
            _previousName = updated;
            if (!string.Equals(previous, updated, StringComparison.Ordinal))
                RaisePropertyChangedEvent(AutomationElementIdentifiers.NameProperty, previous, updated);
        }
    }
}

/// <summary>Overlays a badge on regular content, by default at the upper right.</summary>
public class InfoBadgeHost : ContentControl
{
    public static readonly StyledProperty<InfoBadge?> BadgeProperty =
        AvaloniaProperty.Register<InfoBadgeHost, InfoBadge?>(nameof(Badge));
    public static readonly StyledProperty<HorizontalAlignment> BadgeHorizontalAlignmentProperty =
        AvaloniaProperty.Register<InfoBadgeHost, HorizontalAlignment>(nameof(BadgeHorizontalAlignment), HorizontalAlignment.Right);
    public static readonly StyledProperty<VerticalAlignment> BadgeVerticalAlignmentProperty =
        AvaloniaProperty.Register<InfoBadgeHost, VerticalAlignment>(nameof(BadgeVerticalAlignment), VerticalAlignment.Top);
    public static readonly StyledProperty<Thickness> BadgeMarginProperty =
        AvaloniaProperty.Register<InfoBadgeHost, Thickness>(nameof(BadgeMargin));

    private static readonly IControlTemplate DefaultTemplate = new FuncControlTemplate((control, scope) =>
    {
        var host = (InfoBadgeHost)control;
        var content = new ContentPresenter
        {
            Name = "PART_ContentPresenter",
            [!ContentPresenter.ContentProperty] = host[!ContentProperty],
            [!ContentPresenter.ContentTemplateProperty] = host[!ContentTemplateProperty],
            [!ContentPresenter.HorizontalContentAlignmentProperty] = host[!HorizontalContentAlignmentProperty],
            [!ContentPresenter.VerticalContentAlignmentProperty] = host[!VerticalContentAlignmentProperty],
        };
        var badge = new ContentPresenter
        {
            IsHitTestVisible = false,
            [!ContentPresenter.ContentProperty] = host[!BadgeProperty],
            [!HorizontalAlignmentProperty] = host[!BadgeHorizontalAlignmentProperty],
            [!VerticalAlignmentProperty] = host[!BadgeVerticalAlignmentProperty],
            [!MarginProperty] = host[!BadgeMarginProperty],
        };
        scope.Register("PART_ContentPresenter", content);
        return new Grid { Children = { content, badge } };
    });

    static InfoBadgeHost() => TemplateProperty.OverrideDefaultValue<InfoBadgeHost>(DefaultTemplate);

    public InfoBadge? Badge { get => GetValue(BadgeProperty); set => SetValue(BadgeProperty, value); }
    public HorizontalAlignment BadgeHorizontalAlignment { get => GetValue(BadgeHorizontalAlignmentProperty); set => SetValue(BadgeHorizontalAlignmentProperty, value); }
    public VerticalAlignment BadgeVerticalAlignment { get => GetValue(BadgeVerticalAlignmentProperty); set => SetValue(BadgeVerticalAlignmentProperty, value); }
    public Thickness BadgeMargin { get => GetValue(BadgeMarginProperty); set => SetValue(BadgeMarginProperty, value); }
}
