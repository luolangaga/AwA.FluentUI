using System;
using System.ComponentModel;
using System.Linq;
using System.Windows.Input;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;
using Avalonia.VisualTree;
using NativeFlyout = global::Avalonia.Controls.Flyout;

namespace AwA.FluentUI.Avalonia;

/// <summary>An anchored surface hosted by Avalonia's native flyout and popup infrastructure.</summary>
public class Flyout : NativeFlyout
{
    public static readonly StyledProperty<bool> IsLightDismissEnabledProperty =
        AvaloniaProperty.Register<Flyout, bool>(nameof(IsLightDismissEnabled), true);
    public static readonly StyledProperty<bool> DismissOnEscapeProperty =
        AvaloniaProperty.Register<Flyout, bool>(nameof(DismissOnEscape), true);

    private Control? _escapeTarget;

    public Flyout()
    {
        Opened += OnFlyoutOpened;
        Closed += OnFlyoutClosed;
    }

    public bool IsLightDismissEnabled
    {
        get => GetValue(IsLightDismissEnabledProperty);
        set => SetValue(IsLightDismissEnabledProperty, value);
    }

    public bool DismissOnEscape
    {
        get => GetValue(DismissOnEscapeProperty);
        set => SetValue(DismissOnEscapeProperty, value);
    }

    /// <summary>The strongly typed equivalent of Avalonia's Opening event.</summary>
    public event EventHandler<CancelEventArgs>? OpeningCancelable;

    protected override Control CreatePresenter() => new AnchoredPresenter(this)
    {
        [!ContentControl.ContentProperty] = this[!ContentProperty],
        [!ContentControl.ContentTemplateProperty] = this[!ContentTemplateProperty],
    };

    protected override bool ShowAtCore(Control placementTarget, bool showAtPointer = false)
    {
        ArgumentNullException.ThrowIfNull(placementTarget);
        return TopLevel.GetTopLevel(placementTarget) is not null && base.ShowAtCore(placementTarget, showAtPointer);
    }

    protected override void OnOpening(CancelEventArgs args)
    {
        OpeningCancelable?.Invoke(this, args);
        if (args.Cancel)
            return;

        Popup.IsLightDismissEnabled = IsLightDismissEnabled;
        base.OnOpening(args);
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == IsLightDismissEnabledProperty && IsOpen)
            Popup.IsLightDismissEnabled = IsLightDismissEnabled;
    }

    private void OnFlyoutOpened(object? sender, EventArgs args)
    {
        _escapeTarget = Target;
        _escapeTarget?.AddHandler(InputElement.KeyDownEvent, OnEscape);
    }

    private void OnFlyoutClosed(object? sender, EventArgs args)
    {
        _escapeTarget?.RemoveHandler(InputElement.KeyDownEvent, OnEscape);
        _escapeTarget = null;
    }

    private void OnEscape(object? sender, KeyEventArgs args)
    {
        if (args.Key != Key.Escape || !DismissOnEscape || !IsOpen)
            return;

        // Consume once even if the close was vetoed and the popup routes through its target.
        args.Handled = true;
        Hide();
    }

    protected sealed class AnchoredPresenter(Flyout owner) : FlyoutPresenter
    {
        protected override Type StyleKeyOverride => typeof(FlyoutPresenter);

        protected override void OnKeyDown(KeyEventArgs args)
        {
            // The native presenter's Escape closes the raw Popup. Use the Flyout lifecycle instead.
            if (args.Key == Key.Escape)
                owner.OnEscape(this, args);
            else
                base.OnKeyDown(args);
        }
    }
}

public enum TeachingTipHeroContentPlacement { Auto, Top, Bottom }

/// <summary>
/// An interactive teaching surface anchored with ShowAt(target) or a button's Flyout property.
/// Pointer tooltips can use Avalonia's ToolTip.Tip attached property instead.
/// </summary>
public class TeachingTip : Flyout
{
    private static readonly object ImplicitClose = new ImplicitCloseLabel();

    public static readonly StyledProperty<string?> TitleProperty =
        AvaloniaProperty.Register<TeachingTip, string?>(nameof(Title));
    public static readonly StyledProperty<string?> SubtitleProperty =
        AvaloniaProperty.Register<TeachingTip, string?>(nameof(Subtitle));
    public static readonly StyledProperty<object?> IconSourceProperty =
        AvaloniaProperty.Register<TeachingTip, object?>(nameof(IconSource));
    public static readonly StyledProperty<object?> HeroContentProperty =
        AvaloniaProperty.Register<TeachingTip, object?>(nameof(HeroContent));
    public static readonly StyledProperty<TeachingTipHeroContentPlacement> HeroContentPlacementProperty =
        AvaloniaProperty.Register<TeachingTip, TeachingTipHeroContentPlacement>(nameof(HeroContentPlacement));
    public static readonly StyledProperty<object?> ActionButtonContentProperty =
        AvaloniaProperty.Register<TeachingTip, object?>(nameof(ActionButtonContent));
    public static readonly StyledProperty<ICommand?> ActionButtonCommandProperty =
        AvaloniaProperty.Register<TeachingTip, ICommand?>(nameof(ActionButtonCommand));
    public static readonly StyledProperty<object?> ActionButtonCommandParameterProperty =
        AvaloniaProperty.Register<TeachingTip, object?>(nameof(ActionButtonCommandParameter));
    public static readonly StyledProperty<object?> CloseButtonContentProperty =
        AvaloniaProperty.Register<TeachingTip, object?>(nameof(CloseButtonContent), ImplicitClose);

    public static readonly StyledProperty<bool> IsTailVisibleProperty =
        AvaloniaProperty.Register<TeachingTip, bool>(nameof(IsTailVisible), true);

    private TeachingTipTail? _tail;
    private AnchoredPresenter? _tipPresenter;
    private TextBlock? _title, _subtitle;
    private ContentControl? _content, _hero, _icon;
    private StackPanel? _surface;
    private Grid? _head, _actions;
    private Button? _actionButton, _closeButton, _cornerClose;

    static TeachingTip()
    {
        IsLightDismissEnabledProperty.OverrideDefaultValue<TeachingTip>(false);
        PlacementProperty.OverrideDefaultValue<TeachingTip>(PlacementMode.Bottom);
    }

    public TeachingTip()
    {
        Opened += (_, _) => _tail?.Start();
        Closed += (_, _) => _tail?.Stop();
    }

    /// <summary>Shows a noninteractive 20 by 10 DIP tail when the resolved popup edge is known.</summary>
    public bool IsTailVisible { get => GetValue(IsTailVisibleProperty); set => SetValue(IsTailVisibleProperty, value); }
    public string? Title { get => GetValue(TitleProperty); set => SetValue(TitleProperty, value); }
    public string? Subtitle { get => GetValue(SubtitleProperty); set => SetValue(SubtitleProperty, value); }
    public object? IconSource { get => GetValue(IconSourceProperty); set => SetValue(IconSourceProperty, value); }
    public object? HeroContent { get => GetValue(HeroContentProperty); set => SetValue(HeroContentProperty, value); }
    public TeachingTipHeroContentPlacement HeroContentPlacement { get => GetValue(HeroContentPlacementProperty); set => SetValue(HeroContentPlacementProperty, value); }
    public object? ActionButtonContent { get => GetValue(ActionButtonContentProperty); set => SetValue(ActionButtonContentProperty, value); }
    public ICommand? ActionButtonCommand { get => GetValue(ActionButtonCommandProperty); set => SetValue(ActionButtonCommandProperty, value); }
    public object? ActionButtonCommandParameter { get => GetValue(ActionButtonCommandParameterProperty); set => SetValue(ActionButtonCommandParameterProperty, value); }

    /// <summary>
    /// Explicit content adds a footer close action. Null hides that footer action and uses the
    /// corner close when outside-click dismissal is disabled. Untouched content retains the
    /// original default Close action for non-light-dismiss tips.
    /// </summary>
    public object? CloseButtonContent
    {
        get
        {
            var value = GetValue(CloseButtonContentProperty);
            return ReferenceEquals(value, ImplicitClose) ? "Close" : value;
        }
        set => SetValue(CloseButtonContentProperty, value);
    }

    public event EventHandler<RoutedEventArgs>? ActionButtonClick;
    public event EventHandler<RoutedEventArgs>? CloseButtonClick;

    protected override Control CreatePresenter()
    {
        var title = new TextBlock
        {
            Name = "PART_TipTitle", FontSize = 14, FontWeight = FontWeight.SemiBold,
            TextWrapping = TextWrapping.Wrap,
        };
        var subtitle = new TextBlock
        {
            Name = "PART_TipSubtitle", FontSize = 14, FontWeight = FontWeight.Normal,
            TextWrapping = TextWrapping.Wrap,
        };
        var content = new ContentControl
        {
            Name = "PART_TipContent", FontSize = 14, HorizontalContentAlignment = HorizontalAlignment.Stretch,
        };
        var icon = new ContentControl
        {
            Name = "PART_TipIcon", IsVisible = false, VerticalAlignment = VerticalAlignment.Top, Margin = new Thickness(0, 0, 12, 0),
        };
        var hero = new ContentControl
        {
            Name = "PART_TipHero", HorizontalContentAlignment = HorizontalAlignment.Stretch,
        };
        var actionButton = MakeAction("PART_ActionButton");
        var closeButton = MakeAction("PART_CloseButton");
        var corner = new Button
        {
            Name = "PART_CornerClose", Width = 40, Height = 40, Padding = new Thickness(0),
            VerticalAlignment = VerticalAlignment.Top, Margin = new Thickness(0, -12, -12, -12),
            IsSubtle = true,
            Content = new TextBlock
            {
                Text = "\uE711", FontSize = 16, FontFamily = new FontFamily("Segoe Fluent Icons, Segoe MDL2 Assets"),
                IsHitTestVisible = false,
            },
        };
        global::Avalonia.Automation.AutomationProperties.SetName(corner, IsChinese ? "关闭提示" : "Close tip");
        actionButton.Click += (_, args) => ActionButtonClick?.Invoke(this, args);
        closeButton.Click += HandleClose;
        corner.Click += HandleClose;

        var titles = new StackPanel { Children = { title, subtitle } };
        Grid.SetColumn(titles, 1);
        Grid.SetColumn(corner, 2);
        var head = new Grid
        {
            Name = "PART_TipHeading", ColumnDefinitions = new ColumnDefinitions("Auto,*,Auto"),
            Children = { icon, titles, corner },
        };
        var actions = new Grid { Name = "PART_TipActions", ColumnSpacing = 8, Children = { actionButton, closeButton } };
        var body = new Border
        {
            Name = "PART_TipBody", Padding = new Thickness(12), MinHeight = 40,
            Child = new StackPanel { Spacing = 12, Children = { head, content, actions } },
        };
        var surface = new StackPanel { Children = { hero, body } };
        var presenter = new AnchoredPresenter(this)
        {
            Name = "PART_TeachingTipPresenter", Width = 320, Padding = new Thickness(0), Content = surface,
        };
        presenter.ActualThemeVariantChanged += (_, _) => UpdateTipColors(presenter, subtitle);
        presenter.ResourcesChanged += (_, _) => UpdateTipColors(presenter, subtitle);
        _title = title;
        _subtitle = subtitle;
        _content = content;
        _icon = icon;
        _hero = hero;
        _surface = surface;
        _head = head;
        _actions = actions;
        _actionButton = actionButton;
        _closeButton = closeButton;
        _cornerClose = corner;
        _tail?.Stop();
        _tail = new TeachingTipTail(this, presenter, Popup);
        _tail.ApplyMargin();
        _tipPresenter = presenter;
        UpdateTipColors(presenter, subtitle);
        UpdateBody();
        return presenter;
    }

    private static Button MakeAction(string name) => new()
    {
        Name = name, Height = 32, MinHeight = 32, MinWidth = 0,
        HorizontalAlignment = HorizontalAlignment.Stretch,
    };

    private static bool IsChinese => System.Globalization.CultureInfo.CurrentCulture.TwoLetterISOLanguageName == "zh";

    private void UpdateTipColors(AnchoredPresenter card, TextBlock subtitle)
    {
        var variant = card.ActualThemeVariant;
        if (card.TryFindResource("TextFillColorPrimaryBrush", variant, out var foreground) && foreground is IBrush textBrush)
            subtitle.Foreground = textBrush;
        else
            subtitle.ClearValue(TextBlock.ForegroundProperty);

        if (IsLightDismissEnabled)
        {
            card.ClearValue(TemplatedControl.BackgroundProperty);
            return;
        }

        if (card.TryFindResource("AwA.TeachingTipPersistentBackground", variant, out var background) &&
            background is IBrush backgroundBrush)
        {
            card.Background = backgroundBrush;
            return;
        }

        var dark = variant == global::Avalonia.Styling.ThemeVariant.Dark ||
            variant?.InheritVariant == global::Avalonia.Styling.ThemeVariant.Dark;
        if (variant?.Key.ToString()?.Contains("contrast", StringComparison.OrdinalIgnoreCase) == true)
            card.ClearValue(TemplatedControl.BackgroundProperty);
        else
            card.Background = Brush.Parse(dark ? "#282828" : "#F9F9F9");
    }

    private void HandleClose(object? sender, RoutedEventArgs args)
    {
        CloseButtonClick?.Invoke(this, args);
        Hide();
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == IsTailVisibleProperty || change.Property == PlacementProperty)
            _tail?.ApplyMargin();
        if (change.Property == IsLightDismissEnabledProperty && _tipPresenter is { } p && _subtitle is { } sub)
            UpdateTipColors(p, sub);
        if (change.Property == IconSourceProperty)
            SetIcon();
        if (change.Property == TitleProperty || change.Property == SubtitleProperty || change.Property == IconSourceProperty ||
            change.Property == ContentProperty || change.Property == ContentTemplateProperty ||
            change.Property == ActionButtonContentProperty || change.Property == ActionButtonCommandProperty ||
            change.Property == ActionButtonCommandParameterProperty || change.Property == CloseButtonContentProperty ||
            change.Property == IsLightDismissEnabledProperty || change.Property == HeroContentProperty ||
            change.Property == HeroContentPlacementProperty || change.Property == PlacementProperty)
            UpdateBody();
    }

    private void SetIcon()
    {
        if (_icon is not { } host) return;
        host.Content = IconSource is Geometry geometry
            ? new PathIcon { Data = geometry, Width = 16, Height = 16 }
            : IconSource;
        host.IsVisible = host.Content is not null;
    }

    private void UpdateBody()
    {
        if (_title is not { } title || _subtitle is not { } subtitle || _content is not { } content ||
            _actionButton is not { } action || _closeButton is not { } close || _cornerClose is not { } corner ||
            _actions is not { } actions || _head is not { } head || _hero is not { } hero ||
            _surface is not { } surface)
            return;

        title.Text = Title;
        title.IsVisible = !string.IsNullOrWhiteSpace(Title);
        subtitle.Text = Subtitle;
        subtitle.IsVisible = !string.IsNullOrWhiteSpace(Subtitle);
        content.ContentTemplate = ContentTemplate;
        content.Content = Content;
        content.IsVisible = Content is not null;
        if (_icon?.Content is null && IconSource is not null) SetIcon();

        hero.Content = HeroContent;
        hero.IsVisible = HeroContent is not null;
        var placeBelow = HeroContentPlacement == TeachingTipHeroContentPlacement.Bottom ||
            (HeroContentPlacement == TeachingTipHeroContentPlacement.Auto &&
                Placement is PlacementMode.Bottom or PlacementMode.BottomEdgeAlignedLeft or PlacementMode.BottomEdgeAlignedRight);
        var desired = placeBelow ? 1 : 0;
        if (surface.Children.IndexOf(hero) != desired)
        {
            surface.Children.Remove(hero);
            surface.Children.Insert(desired, hero);
        }

        action.Content = ActionButtonContent;
        action.CommandParameter = ActionButtonCommandParameter;
        action.Command = ActionButtonCommand;
        action.IsVisible = ActionButtonContent is not null;

        var rawClose = GetValue(CloseButtonContentProperty);
        close.Content = ReferenceEquals(rawClose, ImplicitClose) ? (IsLightDismissEnabled ? null : CloseButtonContent) : rawClose;
        close.IsVisible = close.Content is not null;
        corner.IsVisible = !IsLightDismissEnabled && !close.IsVisible;
        head.IsVisible = title.IsVisible || subtitle.IsVisible || _icon?.IsVisible == true || corner.IsVisible;
        var twoActions = action.IsVisible && close.IsVisible;
        actions.IsVisible = action.IsVisible || close.IsVisible;
        var columnCount = twoActions ? 2 : 1;
        if (actions.ColumnDefinitions.Count != columnCount)
            actions.ColumnDefinitions = new ColumnDefinitions(twoActions ? "*,*" : "*");
        Grid.SetColumn(close, twoActions ? 1 : 0);
    }

    private sealed class TeachingTipTail
    {
        private readonly TeachingTip _owner;
        private readonly AnchoredPresenter _card;
        private readonly Popup _popup;
        private readonly TailGlyph _glyph;
        private Control? _anchor;
        private OverlayPopupHost? _overlay;
        private WindowBase? _popupWindow;
        private bool _active, _queued;
        private int _generation;
        private Vector _offset;

        internal TeachingTipTail(TeachingTip owner, AnchoredPresenter card, Popup popup)
        {
            _owner = owner;
            _card = card;
            _popup = popup;
            _glyph = new TailGlyph(card) { Name = "PART_TeachingTipTail", IsHitTestVisible = false };
            AdornerLayer.SetIsClipEnabled(_glyph, false);
        }

        internal void ApplyMargin()
        {
            var mode = _owner.Placement;
            // Reserve both candidates on the placement axis. Flipping then doesn't require
            // remeasuring/repositioning the native popup, which could flip the side back again.
            // The 24 DIP also allows up to 14 DIP of card translation and a 10 DIP triangle.
            _card.Margin = !_owner.IsTailVisible || mode is PlacementMode.Center or PlacementMode.Pointer ? default :
                Axis(mode) switch
                {
                    1 => new Thickness(0, 24, 0, 24),
                    2 => new Thickness(24, 0, 24, 0),
                    _ => new Thickness(24),
                };
            if (!_owner.IsTailVisible)
            {
                SetOffset(default);
                _glyph.SetEdge(TailEdge.None);
            }
            QueueUpdate();
        }

        internal void Start()
        {
            Stop();
            _active = true;
            _card.LayoutUpdated += OnLayout;
            _card.PropertyChanged += OnHostProperty;
            _anchor = _popup.PlacementTarget ?? _owner.Target;
            if (_anchor is not null) _anchor.LayoutUpdated += OnLayout;
            _overlay = _card.GetVisualAncestors().OfType<OverlayPopupHost>().FirstOrDefault();
            if (_overlay is not null) _overlay.PropertyChanged += OnHostProperty;
            _popupWindow = TopLevel.GetTopLevel(_card) as PopupRoot;
            if (_popupWindow is not null) _popupWindow.PositionChanged += OnWindowPosition;
            AdornerLayer.SetAdorner(_card, _glyph);
            QueueUpdate();
        }

        internal void Stop()
        {
            if (!_active) return;
            _active = false;
            _generation++;
            _queued = false;
            _card.LayoutUpdated -= OnLayout;
            _card.PropertyChanged -= OnHostProperty;
            if (_anchor is not null) _anchor.LayoutUpdated -= OnLayout;
            if (_overlay is not null) _overlay.PropertyChanged -= OnHostProperty;
            if (_popupWindow is not null) _popupWindow.PositionChanged -= OnWindowPosition;
            _anchor = null;
            _overlay = null;
            _popupWindow = null;
            SetOffset(default);
            _glyph.SetEdge(TailEdge.None);
            if (ReferenceEquals(AdornerLayer.GetAdorner(_card), _glyph))
                AdornerLayer.SetAdorner(_card, null);
        }

        private void OnLayout(object? sender, EventArgs e)
        {
            QueueUpdate();
        }
        private void OnWindowPosition(object? sender, PixelPointEventArgs e) => QueueUpdate();
        private void OnHostProperty(object? sender, AvaloniaPropertyChangedEventArgs e)
        {
            if (e.Property == Visual.BoundsProperty || e.Property == Canvas.TopProperty || e.Property == Canvas.LeftProperty)
                QueueUpdate();
            if (e.Property == TemplatedControl.BackgroundProperty || e.Property == TemplatedControl.BorderBrushProperty)
                _glyph.InvalidateVisual();
        }

        private void QueueUpdate()
        {
            if (!_active || _queued) return;
            _queued = true;
            int generation = _generation;
            Dispatcher.UIThread.Post(() =>
            {
                if (!_active || generation != _generation) return;
                _queued = false;
                UpdateDirection();
            }, DispatcherPriority.Render);
        }

        private void UpdateDirection()
        {
            if (!_owner.IsTailVisible || _popup.Placement is PlacementMode.Center or PlacementMode.Pointer ||
                _anchor is not { } anchor || TopLevel.GetTopLevel(anchor) is null || TopLevel.GetTopLevel(_card) is null ||
                _card.GetVisualParent() is not Visual host || _card.Bounds.Width <= 0 || _card.Bounds.Height <= 0)
            {
                SetOffset(default);
                SetOffset(default);
                _glyph.SetEdge(TailEdge.None);
                return;
            }

            var a = ScreenRect(anchor, _popup.PlacementRect ?? new Rect(anchor.Bounds.Size));
            // Use the measured card rect before our render-only offset. The native host
            // already applied viewport constraints and flipping; don't feed our offset back.
            var b = ScreenRect(host, _card.Bounds);
            var vertical = b.Top >= a.Bottom ? TailEdge.Top : b.Bottom <= a.Top ? TailEdge.Bottom : TailEdge.None;
            var horizontal = b.Left >= a.Right ? TailEdge.Left : b.Right <= a.Left ? TailEdge.Right : TailEdge.None;
            var edge = Axis(_popup.Placement) switch
            {
                1 => vertical,
                2 => horizontal,
                _ => vertical != TailEdge.None && horizontal != TailEdge.None ? TailEdge.None :
                    vertical != TailEdge.None ? vertical : horizontal,
            };

            var axis = Axis(_popup.Placement);
            var work = WorkingArea(b);
            double scale = TopLevel.GetTopLevel(_card)!.RenderScaling;
            var (gap, remaining) = edge switch
            {
                TailEdge.Top => (b.Top - a.Bottom, work.Bottom - b.Bottom),
                TailEdge.Bottom => (a.Top - b.Bottom, b.Top - work.Top),
                TailEdge.Left => (b.Left - a.Right, work.Right - b.Right),
                TailEdge.Right => (a.Left - b.Right, b.Left - work.Left),
                _ => (0d, 0d),
            };
            var move = axis == 0 ? 0 : Math.Max(0, Math.Min(14 * scale - gap, remaining));
            if (gap + move < 10 * scale) edge = TailEdge.None;
            var hostMirrored = host.PointToScreen(new Point(1, 0)).X < host.PointToScreen(default).X;
            var side = hostMirrored ? -1 : 1;
            move /= scale;
            SetOffset(edge switch
            {
                TailEdge.Top => new Vector(0, move),
                TailEdge.Bottom => new Vector(0, -move),
                TailEdge.Left => new Vector(move * side, 0),
                TailEdge.Right => new Vector(-move * side, 0),
                _ => default,
            });

            // Physical left/right are reversed in the card's local drawing space in RTL.
            if (horizontal != TailEdge.None && _card.PointToScreen(new Point(1, 0)).X < _card.PointToScreen(default).X)
                edge = edge switch { TailEdge.Left => TailEdge.Right, TailEdge.Right => TailEdge.Left, _ => edge };
            _glyph.SetEdge(edge);
        }

        private Rect WorkingArea(Rect cardBounds)
        {
            var root = TopLevel.GetTopLevel(_card)!;
            if (_overlay is not null)
                return ScreenRect(root, new Rect(root.Bounds.Size));
            var screens = root.Screens ?? (_anchor is { } anchor ? TopLevel.GetTopLevel(anchor)?.Screens : null);
            var screen = screens?.ScreenFromPoint(new PixelPoint((int)cardBounds.Center.X, (int)cardBounds.Center.Y));
            if (screen is not null)
            {
                var work = screen.WorkingArea;
                return new Rect(work.X, work.Y, work.Width, work.Height);
            }
            return cardBounds;
        }

        private void SetOffset(Vector offset)
        {
            if (_offset == offset) return;
            _offset = offset;
            _card.RenderTransform = offset == default ? null : new TranslateTransform(offset.X, offset.Y);
        }

        private static Rect ScreenRect(Visual visual, Rect bounds)
        {
            var first = visual.PointToScreen(bounds.TopLeft);
            var last = visual.PointToScreen(bounds.BottomRight);
            return new Rect(Math.Min(first.X, last.X), Math.Min(first.Y, last.Y),
                Math.Abs(first.X - last.X), Math.Abs(first.Y - last.Y));
        }

        private static int Axis(PlacementMode placement) => placement switch
        {
            PlacementMode.Top or PlacementMode.Bottom or PlacementMode.TopEdgeAlignedLeft or
                PlacementMode.TopEdgeAlignedRight or PlacementMode.BottomEdgeAlignedLeft or PlacementMode.BottomEdgeAlignedRight => 1,
            PlacementMode.Left or PlacementMode.Right or PlacementMode.LeftEdgeAlignedTop or
                PlacementMode.LeftEdgeAlignedBottom or PlacementMode.RightEdgeAlignedTop or PlacementMode.RightEdgeAlignedBottom => 2,
            _ => 0,
        };

        private enum TailEdge { None, Top, Bottom, Left, Right }

        private sealed class TailGlyph(AnchoredPresenter card) : Control
        {
            private TailEdge _edge;

            internal void SetEdge(TailEdge edge)
            {
                if (_edge == edge) return;
                _edge = edge;
                PseudoClasses.Set(":tail-top", edge == TailEdge.Top);
                PseudoClasses.Set(":tail-bottom", edge == TailEdge.Bottom);
                PseudoClasses.Set(":tail-left", edge == TailEdge.Left);
                PseudoClasses.Set(":tail-right", edge == TailEdge.Right);
                InvalidateVisual();
            }

            public override void Render(DrawingContext context)
            {
                if (_edge == TailEdge.None || card.Background is not { } fill) return;
                var (center, tangent, outward) = _edge switch
                {
                    TailEdge.Top => (new Point(Bounds.Width / 2, 0), new Vector(1, 0), new Vector(0, -1)),
                    TailEdge.Bottom => (new Point(Bounds.Width / 2, Bounds.Height), new Vector(1, 0), new Vector(0, 1)),
                    TailEdge.Left => (new Point(0, Bounds.Height / 2), new Vector(0, 1), new Vector(-1, 0)),
                    _ => (new Point(Bounds.Width, Bounds.Height / 2), new Vector(0, 1), new Vector(1, 0)),
                };
                var outer = Triangle(center - tangent * 10 - outward, center + tangent * 10 - outward, center + outward * 10);
                var inner = Triangle(center - tangent * 8.586 - outward, center + tangent * 8.586 - outward, center + outward * 8.586);
                context.DrawGeometry(card.BorderBrush ?? fill, null, outer);
                context.DrawGeometry(fill, null, inner);
            }

            private static StreamGeometry Triangle(Point a, Point b, Point c)
            {
                var result = new StreamGeometry();
                using var stream = result.Open();
                stream.BeginFigure(a, true);
                stream.LineTo(b);
                stream.LineTo(c);
                stream.EndFigure(true);
                return result;
            }
        }
    }

    private sealed class ImplicitCloseLabel
    {
        public override string ToString() => "Close";
    }
}