using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.Globalization;
using System.Linq;
using System.Runtime.CompilerServices;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Automation.Peers;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Templates;
using Avalonia.Data;
using Avalonia.Data.Converters;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Media.Immutable;
using Avalonia.Platform;
using Avalonia.Styling;
using Avalonia.Threading;
using Avalonia.VisualTree;

namespace AwA.FluentUI.Avalonia;

public enum SwipeMode { Reveal, Execute }
public enum SwipeSide { None, Left, Right, Top, Bottom }

/// <summary>One native tray action. Brush strings use CSS color notation.</summary>
public sealed record SwipeItem(string Text, Action Invoked, string? Background = null, string? Foreground = null, bool RemainOpen = false)
{
    /// <summary>
    /// A decorative Avalonia Geometry, IImage, glyph string, or Func&lt;Control?&gt;.
    /// A factory must create an unattached control for each materialized action.
    /// Text remains the action's accessible name.
    /// </summary>
    public object? IconSource { get; init; }
}

/// <summary>A live side-specific action collection. An Execute collection has at most one action.</summary>
public sealed class SwipeItems : ObservableCollection<SwipeItem>
{
    private SwipeMode _mode;

    public SwipeItems() { }
    public SwipeItems(SwipeMode mode, params SwipeItem[] entries)
    {
        Mode = mode;
        ReplaceAll(entries);
    }

    public SwipeMode Mode
    {
        get => _mode;
        set
        {
            if (!Enum.IsDefined(value)) throw new ArgumentOutOfRangeException(nameof(value));
            Validate(value, Count);
            if (_mode == value) return;
            _mode = value;
            OnPropertyChanged(new(nameof(Mode)));
        }
    }

    public int Size => Count;
    public SwipeItem GetAt(int index) => this[index];
    public void SetAt(int index, SwipeItem value) => this[index] = value;
    public void InsertAt(int index, SwipeItem value) => Insert(index, value);
    public void Append(SwipeItem value) => Add(value);
    public void RemoveAtEnd() => RemoveAt(Count - 1);
    public IReadOnlyList<SwipeItem> GetView() => Array.AsReadOnly(this.ToArray());

    protected override void InsertItem(int index, SwipeItem item)
    {
        ArgumentNullException.ThrowIfNull(item);
        Validate(Mode, Count + 1);
        base.InsertItem(index, item);
    }

    protected override void SetItem(int index, SwipeItem item)
    {
        ArgumentNullException.ThrowIfNull(item);
        base.SetItem(index, item);
    }

    public void ReplaceAll(IEnumerable<SwipeItem> items)
    {
        ArgumentNullException.ThrowIfNull(items);
        var next = items.ToArray();
        foreach (var item in next) ArgumentNullException.ThrowIfNull(item);
        Validate(Mode, next.Length);
        CheckReentrancy();
        Items.Clear();
        foreach (var item in next) Items.Add(item);
        OnPropertyChanged(new(nameof(Count)));
        OnPropertyChanged(new("Item[]"));
        OnCollectionChanged(new(NotifyCollectionChangedAction.Reset));
    }

    private static void Validate(SwipeMode mode, int count)
    {
        if (mode == SwipeMode.Execute && count > 1)
            throw new InvalidOperationException("Execute mode supports only one swipe action.");
    }
}

public sealed class SwipeSideChangedEventArgs(SwipeSide previousSide, SwipeSide openSide) : EventArgs
{
    public SwipeSide PreviousSide { get; } = previousSide;
    public SwipeSide OpenSide { get; } = openSide;
}

/// <summary>A retained AwA swipe tray with native buttons, independent child input and four physical edges.</summary>
public sealed class SwipeControl : ContentControl
{
    private const double GestureSlop = 5;
    private static readonly ConditionalWeakTable<Control, object> FactoryIcons = new();
    private static readonly object FactoryMarker = new();

    public static readonly StyledProperty<IReadOnlyList<SwipeItem>> LeftItemsProperty =
        AvaloniaProperty.Register<SwipeControl, IReadOnlyList<SwipeItem>>(nameof(LeftItems), Array.Empty<SwipeItem>(), validate: list => list is not null);
    public static readonly StyledProperty<IReadOnlyList<SwipeItem>> RightItemsProperty =
        AvaloniaProperty.Register<SwipeControl, IReadOnlyList<SwipeItem>>(nameof(RightItems), Array.Empty<SwipeItem>(), validate: list => list is not null);
    public static readonly StyledProperty<IReadOnlyList<SwipeItem>> TopItemsProperty =
        AvaloniaProperty.Register<SwipeControl, IReadOnlyList<SwipeItem>>(nameof(TopItems), Array.Empty<SwipeItem>(), validate: list => list is not null);
    public static readonly StyledProperty<IReadOnlyList<SwipeItem>> BottomItemsProperty =
        AvaloniaProperty.Register<SwipeControl, IReadOnlyList<SwipeItem>>(nameof(BottomItems), Array.Empty<SwipeItem>(), validate: list => list is not null);
    public static readonly StyledProperty<SwipeMode> ModeProperty = AvaloniaProperty.Register<SwipeControl, SwipeMode>(
        nameof(Mode), validate: mode => Enum.IsDefined(mode));
    public static readonly StyledProperty<double> ActionSizeProperty = AvaloniaProperty.Register<SwipeControl, double>(
        nameof(ActionSize), 80d, validate: size => double.IsFinite(size) && size >= 1);
    public static readonly DirectProperty<SwipeControl, SwipeSide> OpenSideProperty =
        AvaloniaProperty.RegisterDirect<SwipeControl, SwipeSide>(nameof(OpenSide), s => s.OpenSide);

    private static readonly IControlTemplate SwipeTemplate = new FuncControlTemplate<SwipeControl>((owner, scope) =>
    {
        var tray = new StackPanel { Name = "PART_SwipeTray" };
        var presenter = new ContentPresenter
        {
            Name = "PART_ContentPresenter",
            [!ContentPresenter.ContentProperty] = owner[!ContentProperty],
            [!ContentPresenter.ContentTemplateProperty] = owner[!ContentTemplateProperty],
            [!ContentPresenter.HorizontalContentAlignmentProperty] = owner[!HorizontalContentAlignmentProperty],
            [!ContentPresenter.VerticalContentAlignmentProperty] = owner[!VerticalContentAlignmentProperty],
            [!ContentPresenter.PaddingProperty] = owner[!PaddingProperty],
        };
        var face = new Border { Name = "PART_SwipeFace", Child = presenter };
        scope.Register(tray.Name!, tray);
        scope.Register(presenter.Name!, presenter);
        scope.Register(face.Name!, face);
        return new SwipeLayout(face, tray);
    });

    private readonly HashSet<INotifyCollectionChanged> _observed = new(ReferenceEqualityComparer.Instance);
    private readonly TranslateTransform _faceOffset = new();
    private Border? _face;
    private StackPanel? _tray;
    private SwipeSide _openSide, _laidOutSide;
    private IPointer? _pointer;
    private TopLevel? _outsideDismissTopLevel;
    private Point _origin;
    private double _initialOffset;
    private bool _dragging, _vertical, _invoking, _attached, _trayDirty = true;

    static SwipeControl()
    {
        TemplateProperty.OverrideDefaultValue<SwipeControl>(SwipeTemplate);
        FocusableProperty.OverrideDefaultValue<SwipeControl>(true);
        ClipToBoundsProperty.OverrideDefaultValue<SwipeControl>(true);
        HorizontalContentAlignmentProperty.OverrideDefaultValue<SwipeControl>(HorizontalAlignment.Stretch);
        VerticalContentAlignmentProperty.OverrideDefaultValue<SwipeControl>(VerticalAlignment.Stretch);
    }

    public SwipeControl()
    {
        Classes.Add("aw-fluent-swipe-control");
        AttachedToVisualTree += (_, _) =>
        {
            _attached = true;
            ObserveLists();
            SyncFace();
            UpdateOutsideDismissal();
        };
        DetachedFromVisualTree += (_, _) =>
        {
            _attached = false;
            UpdateOutsideDismissal();
            ObserveLists();
            CancelGesture();
        };
        ActualThemeVariantChanged += (_, _) => RefreshFaceBrush();
        ResourcesChanged += (_, _) => RefreshFaceBrush();
    }

    public SwipeControl(object? content) : this() => Content = content;

    public IReadOnlyList<SwipeItem> LeftItems { get => GetValue(LeftItemsProperty); set => SetValue(LeftItemsProperty, value); }
    public IReadOnlyList<SwipeItem> RightItems { get => GetValue(RightItemsProperty); set => SetValue(RightItemsProperty, value); }
    public IReadOnlyList<SwipeItem> TopItems { get => GetValue(TopItemsProperty); set => SetValue(TopItemsProperty, value); }
    public IReadOnlyList<SwipeItem> BottomItems { get => GetValue(BottomItemsProperty); set => SetValue(BottomItemsProperty, value); }
    public SwipeMode Mode { get => GetValue(ModeProperty); set => SetValue(ModeProperty, value); }
    public double ActionSize { get => GetValue(ActionSizeProperty); set => SetValue(ActionSizeProperty, value); }
    public SwipeSide OpenSide => _openSide;
    public event EventHandler<SwipeSideChangedEventArgs>? OpenSideChanged;

    public void Open(SwipeSide side)
    {
        if (!Enum.IsDefined(side)) throw new ArgumentOutOfRangeException(nameof(side));
        if (side != SwipeSide.None && (!IsEffectivelyEnabled || Actions(side).Count == 0)) return;
        ResetPointer();
        SetSide(side);
    }

    public void Close() => Open(SwipeSide.None);

    protected override AutomationPeer OnCreateAutomationPeer() => new SwipeAutomationPeer(this);

    // The default Control peer is intentionally absent from UIA's Control view.
    // Expose the real swipe region as a group, leaving native content and tray
    // button peers to Avalonia's ordinary visual-child discovery.
    private sealed class SwipeAutomationPeer(SwipeControl owner) : ControlAutomationPeer(owner)
    {
        protected override string GetClassNameCore() => nameof(SwipeControl);
        protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.Group;
    }

    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        ResetPointer();
        base.OnApplyTemplate(e);
        _face = e.NameScope.Find<Border>("PART_SwipeFace");
        _tray = e.NameScope.Find<StackPanel>("PART_SwipeTray");
        if (_face is { } face) face.RenderTransform = _faceOffset;
        _trayDirty = true;
        RefreshFaceBrush();
        SyncFace();
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == LeftItemsProperty || change.Property == RightItemsProperty ||
            change.Property == TopItemsProperty || change.Property == BottomItemsProperty)
        {
            ObserveLists();
            RefreshLists();
        }
        else if (change.Property == ActionSizeProperty || change.Property == FlowDirectionProperty)
        {
            _trayDirty = true;
            CancelGesture();
        }
        else if (change.Property == IsEffectivelyEnabledProperty && !IsEffectivelyEnabled)
            Close();
        else if (change.Property == BackgroundProperty)
            RefreshFaceBrush();
    }

    protected override void OnPointerPressed(PointerPressedEventArgs e)
    {
        base.OnPointerPressed(e);
        if (e.Handled || !IsEffectivelyEnabled || _pointer is not null || !e.Pointer.IsPrimary ||
            e.Pointer.Type is not (PointerType.Mouse or PointerType.Touch) ||
            (e.Pointer.Type == PointerType.Mouse && !e.GetCurrentPoint(this).Properties.IsLeftButtonPressed) ||
            _face is not { } face || e.Source is not Visual target)
            return;

        for (var part = target; !ReferenceEquals(part, face);)
        {
            if (part is InputElement { Focusable: true } or ScrollViewer)
                return;
            if (part.GetVisualParent() is not { } parent) return;
            part = parent;
        }
        _pointer = e.Pointer;
        _origin = e.GetPosition(this);
        _initialOffset = OffsetFor(OpenSide);
    }

    protected override void OnPointerMoved(PointerEventArgs e)
    {
        base.OnPointerMoved(e);
        if (e.Handled || !ReferenceEquals(e.Pointer, _pointer) || !IsEffectivelyEnabled) return;
        if (e.Pointer.Type == PointerType.Mouse && !e.GetCurrentPoint(this).Properties.IsLeftButtonPressed)
        {
            CancelGesture();
            return;
        }
        var delta = GetDelta(e);
        if (!_dragging)
        {
            if (Math.Max(Math.Abs(delta.X), Math.Abs(delta.Y)) < GestureSlop) return;
            _vertical = Math.Abs(delta.Y) > Math.Abs(delta.X);
            if ((OpenSide != SwipeSide.None && IsVertical(OpenSide) != _vertical) ||
                Math.Abs(GestureOffset(_vertical ? delta.Y : delta.X) - _initialOffset) < .001)
            {
                CancelGesture();
                return;
            }

            // Avalonia can implicitly capture a touch to the passive pressed child. Only
            // take capture from that face subtree, not from a different control or window.
            if (e.Pointer.Captured is { } captured && captured is Visual v && _face is { } face &&
                v != face && !face.IsVisualAncestorOf(v))
            {
                CancelGesture();
                return;
            }
            _dragging = true;
            e.Pointer.Capture(this);
            if (!ReferenceEquals(e.Pointer.Captured, this)) { CancelGesture(); return; }
        }

        SetOffset(GestureOffset(_vertical ? delta.Y : delta.X), _vertical);
        e.Handled = true;
    }

    protected override void OnPointerReleased(PointerReleasedEventArgs e)
    {
        base.OnPointerReleased(e);
        if (!ReferenceEquals(e.Pointer, _pointer) ||
            e.Pointer.Type == PointerType.Mouse && e.InitialPressMouseButton != MouseButton.Left)
            return;
        var delta = GetDelta(e);
        var offset = GestureOffset(_vertical ? delta.Y : delta.X);
        bool dragging = _dragging;
        ResetPointer();

        if (e.Handled || !IsEffectivelyEnabled)
        {
            SyncFace();
            return;
        }
        if (!dragging)
        {
            if (OpenSide != SwipeSide.None && Math.Max(Math.Abs(delta.X), Math.Abs(delta.Y)) < GestureSlop)
                Close();
            return;
        }

        e.Handled = true;
        var side = SideFor(offset, _vertical);
        var items = Actions(side);
        var mode = (items as SwipeItems)?.Mode ?? Mode;
        double extent = Extent(side);
        if (extent <= 0 || Math.Abs(offset) < extent * (mode == SwipeMode.Execute ? .8 : .4))
            SetSide(SwipeSide.None);
        else if (mode == SwipeMode.Execute && side != OpenSide)
        {
            var action = items[0];
            SetSide(action.RemainOpen ? side : SwipeSide.None);
            Invoke(action);
        }
        else SetSide(side);
    }

    protected override void OnPointerCaptureLost(PointerCaptureLostEventArgs e)
    {
        base.OnPointerCaptureLost(e);
        if (ReferenceEquals(e.Pointer, _pointer) && !ReferenceEquals(e.Pointer.Captured, this))
            CancelGesture();
    }

    protected override void OnPointerExited(PointerEventArgs e)
    {
        base.OnPointerExited(e);
        if (!_dragging && ReferenceEquals(e.Pointer, _pointer)) ResetPointer();
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (e.Handled || !IsEffectivelyEnabled || e.KeyModifiers != KeyModifiers.None) return;
        bool trayAction = e.Source is Control child && _tray?.Children.Contains(child) == true;
        if (e.Source != this && !trayAction) return;
        if (e.Key == Key.Escape && OpenSide != SwipeSide.None)
        {
            Close();
            e.Handled = true;
        }
        else if (e.Source == this)
        {
            var side = e.Key switch
            {
                Key.Left => SwipeSide.Right, Key.Right => SwipeSide.Left,
                Key.Up => SwipeSide.Bottom, Key.Down => SwipeSide.Top, _ => SwipeSide.None,
            };
            if (side == SwipeSide.None || Actions(side).Count == 0) return;
            Open(side);
            e.Handled = true;
        }
    }

    private void Invoke(SwipeItem action)
    {
        if (_invoking || !IsEffectivelyEnabled) return;
        _invoking = true;
        try
        {
            if (!action.RemainOpen) Close();
            action.Invoked?.Invoke();
        }
        finally { _invoking = false; }
    }

    private void SetSide(SwipeSide side)
    {
        if (side != OpenSide && _tray is { IsKeyboardFocusWithin: true } && IsEffectivelyEnabled)
            Focus(NavigationMethod.Tab);
        var previous = OpenSide;
        SetAndRaise(OpenSideProperty, ref _openSide, side);
        UpdateOutsideDismissal();
        SyncFace();
        if (side != previous) OpenSideChanged?.Invoke(this, new(previous, side));
    }

    private void UpdateOutsideDismissal()
    {
        var next = _attached && OpenSide != SwipeSide.None ? TopLevel.GetTopLevel(this) : null;
        if (ReferenceEquals(next, _outsideDismissTopLevel)) return;
        _outsideDismissTopLevel?.RemoveHandler(InputElement.PointerPressedEvent, DismissOnOutsidePress);
        _outsideDismissTopLevel = next;
        next?.AddHandler(InputElement.PointerPressedEvent, DismissOnOutsidePress,
            RoutingStrategies.Tunnel, handledEventsToo: true);
    }

    private void DismissOnOutsidePress(object? sender, PointerPressedEventArgs e)
    {
        if (OpenSide == SwipeSide.None || _dragging || !_attached ||
            _outsideDismissTopLevel is not { } owner || !ReferenceEquals(sender, owner) ||
            e.Source is not Visual source || !ReferenceEquals(TopLevel.GetTopLevel(source), owner) ||
            !ReferenceEquals(TopLevel.GetTopLevel(this), owner) ||
            _face is not { IsEffectivelyVisible: true } || Bounds.Width <= 0 || Bounds.Height <= 0)
            return;

        // Test the entire unshifted host in its local coordinates. The
        // exposed tray is still inside even though the face has moved away.
        if (new Rect(Bounds.Size).Contains(e.GetPosition(this))) return;

        var items = Actions(OpenSide);
        if (((items as SwipeItems)?.Mode ?? Mode) == SwipeMode.Execute &&
            items.Count > 0 && items[0].RemainOpen)
            return;

        // Observe only; the original press still reaches the sibling.
        Close();
    }

    private void ResetPointer()
    {
        var pointer = _pointer;
        _pointer = null;
        bool wasDragging = _dragging;
        _dragging = false;
        if (wasDragging && ReferenceEquals(pointer?.Captured, this)) pointer!.Capture(null);
    }

    private void CancelGesture()
    {
        ResetPointer();
        SyncFace();
    }

    private void SyncFace() => SetOffset(OffsetFor(OpenSide), IsVertical(OpenSide));
    private double GestureOffset(double delta)
    {
        var offset = _initialOffset + delta;
        // A gesture begun on an open tray can close it, but not open
        // or execute the opposite side until a fresh press starts closed.
        if ((_initialOffset > 0 && offset <= 0) || (_initialOffset < 0 && offset >= 0))
            return 0;

        var extent = Extent(SideFor(offset, _vertical));
        return Math.Clamp(offset, -extent, extent);
    }

    private Point GetDelta(PointerEventArgs e)
    {
        var now = e.GetPosition(this);
        return new Point((now.X - _origin.X) * (IsRightToLeft ? -1 : 1), now.Y - _origin.Y);
    }

    private bool IsRightToLeft => FlowDirection == global::Avalonia.Media.FlowDirection.RightToLeft;
    private static bool IsVertical(SwipeSide side) => side is SwipeSide.Top or SwipeSide.Bottom;
    private static SwipeSide SideFor(double offset, bool vertical) => offset == 0 ? SwipeSide.None :
        vertical ? (offset > 0 ? SwipeSide.Top : SwipeSide.Bottom) : (offset > 0 ? SwipeSide.Left : SwipeSide.Right);
    private double OffsetFor(SwipeSide side) => Extent(side) * (side is SwipeSide.Top or SwipeSide.Left ? 1 : -1);
    private double Extent(SwipeSide side) => ActionSize * Actions(side).Count;
    private IReadOnlyList<SwipeItem> Actions(SwipeSide side) => side switch
    {
        SwipeSide.Left => LeftItems, SwipeSide.Right => RightItems,
        SwipeSide.Top => TopItems, SwipeSide.Bottom => BottomItems, _ => Array.Empty<SwipeItem>(),
    };

    private void SetOffset(double offset, bool vertical)
    {
        _faceOffset.X = vertical ? 0 : offset * (IsRightToLeft ? -1 : 1);
        _faceOffset.Y = vertical ? offset : 0;
        var side = SideFor(offset, vertical);
        if (_tray is not { } tray) return;
        tray.IsVisible = side != SwipeSide.None;
        tray.IsHitTestVisible = !_dragging && tray.IsVisible;
        if (!_trayDirty && side == _laidOutSide) return;

        _trayDirty = false;
        _laidOutSide = side;
        tray.Children.Clear();
        if (side == SwipeSide.None) return;
        tray.Orientation = vertical ? Orientation.Vertical : Orientation.Horizontal;
        tray.HorizontalAlignment = vertical ? HorizontalAlignment.Stretch :
            ((side == SwipeSide.Left) != IsRightToLeft ? HorizontalAlignment.Left : HorizontalAlignment.Right);
        tray.VerticalAlignment = vertical ? (side == SwipeSide.Top ? VerticalAlignment.Top : VerticalAlignment.Bottom) :
            VerticalAlignment.Stretch;
        var items = Actions(side);
        foreach (var item in items)
        {
            if (item is null) continue;
            var icon = CreateActionIcon(item.IconSource);
            var label = new TextBlock { Text = item.Text, HorizontalAlignment = HorizontalAlignment.Center };
            // Name belongs to the native button. A second same-named text peer
            // in the Control view falsely reports a duplicate action.
            AutomationProperties.SetAccessibilityView(label, AccessibilityView.Raw);
            var content = icon is null ? (Control)label : new StackPanel
            {
                Orientation = Orientation.Vertical, Spacing = 4,
                HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center,
                Children = { icon, label },
            };
            var button = new Button(content)
            {
                Name = "PART_SwipeAction", MinWidth = 0, MinHeight = 0,
                Width = vertical ? double.NaN : ActionSize, Height = vertical ? ActionSize : double.NaN,
                CornerRadius = default, BorderThickness = default,
                HorizontalAlignment = HorizontalAlignment.Stretch, VerticalAlignment = VerticalAlignment.Stretch,
            };
            InstallActionPaint(button, item, items);
            InstallActionLayout(button, label, icon, item.IconSource is string ? icon as TextBlock : null);
            AutomationProperties.SetName(button, item.Text);
            button.Click += (_, _) =>
            {
                if (!_dragging && OpenSide == side && tray.Children.Contains(button)) Invoke(item);
            };
            tray.Children.Add(button);
        }
    }

    private static void InstallActionLayout(Button button, TextBlock label, Control? icon, TextBlock? ownedGlyph)
    {
        button.PropertyChanged += (_, change) =>
        {
            if (change.Property == Button.IsAccentProperty) Update();
        };
        Update();

        void Update()
        {
            bool reveal = !button.IsAccent;
            if (button.Content is StackPanel panel) panel.Spacing = reveal ? 2 : 4;
            if (reveal)
            {
                button.Padding = new Thickness(4, 4, 4, 2);
                label.FontSize = 12;
                label.TextAlignment = TextAlignment.Center;
                label.TextWrapping = TextWrapping.Wrap;
                // Geometry and image icons already have a 16-DIP box. Only the owned
                // string glyph needs one; never apply sizing to a factory's Control.
                if (ownedGlyph is not null)
                {
                    ownedGlyph.Width = 16;
                    ownedGlyph.Height = 16;
                    ownedGlyph.LineHeight = 16;
                    ownedGlyph.TextAlignment = TextAlignment.Center;
                }
            }
            else
            {
                if (icon is not null) button.Padding = new Thickness(6, 0);
                else button.ClearValue(PaddingProperty);
                label.ClearValue(TextBlock.FontSizeProperty);
                label.ClearValue(TextBlock.TextAlignmentProperty);
                label.ClearValue(TextBlock.TextWrappingProperty);
                if (ownedGlyph is not null)
                {
                    ownedGlyph.ClearValue(WidthProperty);
                    ownedGlyph.ClearValue(HeightProperty);
                    ownedGlyph.ClearValue(TextBlock.LineHeightProperty);
                    ownedGlyph.ClearValue(TextBlock.TextAlignmentProperty);
                }
            }
        }
    }

    private static readonly FuncValueConverter<SwipeMode, bool> IsExecute =
        new(mode => mode == SwipeMode.Execute);
    private static readonly IBrush RevealLight = new ImmutableSolidColorBrush(Color.FromUInt32(0x4DF9F9F9));
    private static readonly IBrush RevealDark = new ImmutableSolidColorBrush(Color.FromUInt32(0x08FFFFFF));
    private static readonly IBrush RevealPressedLight = new ImmutableSolidColorBrush(Color.FromUInt32(0x18000000));
    private static readonly IBrush RevealPressedDark = new ImmutableSolidColorBrush(Color.FromUInt32(0x12FFFFFF));
    private static readonly IBrush RevealTextLight = new ImmutableSolidColorBrush(Color.FromUInt32(0xE4000000));

    private void InstallActionPaint(Button button, SwipeItem item, IReadOnlyList<SwipeItem> items)
    {
        var explicitBackground = ParseBrush(item.Background);
        var explicitForeground = ParseBrush(item.Foreground);
        button.Bind(Button.IsAccentProperty, new Binding(nameof(Mode))
        {
            Source = items is SwipeItems group ? group : this,
            Converter = IsExecute,
        });
        button.AttachedToVisualTree += (_, _) => RefreshPaint();
        button.ActualThemeVariantChanged += (_, _) => RefreshPaint();
        button.ResourcesChanged += (_, _) => RefreshPaint();
        button.PropertyChanged += (_, change) =>
        {
            if (change.Property == Button.IsAccentProperty || change.Property == Button.IsPressedProperty)
                RefreshPaint();
        };
        RefreshPaint();

        void RefreshPaint()
        {
            // The button still owns click/focus/automation and renders the
            // regular AwA plate. Reveal supplies only its own semantic colors.
            button.ReduceMotion = !button.IsAccent;
            if (button.IsAccent)
            {
                if (explicitBackground is not null) button.Background = explicitBackground;
                else button.ClearValue(BackgroundProperty);
                if (explicitForeground is not null) button.Foreground = explicitForeground;
                else button.ClearValue(ForegroundProperty);
                return;
            }

            var theme = button.ActualThemeVariant;
            bool dark = false;
            bool contrast = (button.GetPlatformSettings() ?? Application.Current?.PlatformSettings)?
                .GetColorValues().ContrastPreference == ColorContrastPreference.High;
            for (var variant = theme; variant is not null; variant = variant.InheritVariant)
            {
                dark |= variant == ThemeVariant.Dark;
                contrast |= variant.Key is string key && key.Contains("contrast", StringComparison.OrdinalIgnoreCase);
            }

            IBrush? Brush(string key) => FindBrush(button, key, theme);
            var contrastSurface = contrast
                ? Brush("SystemColorWindowColor") ?? Brush("SystemControlBackgroundBaseLowBrush") ?? (dark ? Brushes.Black : Brushes.White)
                : null;
            var contrastText = contrast
                ? Brush("SystemColorWindowTextColor") ?? Brush("SystemControlForegroundBaseHighBrush") ?? (dark ? Brushes.White : Brushes.Black)
                : null;
            button.Background = button.IsPressed
                ? Brush("SwipeItemBackgroundPressed") ?? (contrast
                    ? Brush("SystemColorButtonFaceColor") ?? Brush("SystemControlBackgroundBaseMediumLowBrush") ?? contrastSurface!
                    : Brush("ControlAltFillColorQuarternaryBrush") ?? (dark ? RevealPressedDark : RevealPressedLight))
                : explicitBackground ?? Brush("SwipeItemBackground") ?? (contrast
                    ? contrastSurface!
                    : Brush("ControlFillColorTertiaryBrush") ?? (dark ? RevealDark : RevealLight));
            button.Foreground = explicitForeground ?? Brush("SwipeItemForeground") ?? (contrast
                ? contrastText!
                : Brush("TextFillColorPrimaryBrush") ?? (dark ? Brushes.White : RevealTextLight));
        }
    }

    private static Control? CreateActionIcon(object? source)
    {
        Control? icon;
        switch (source)
        {
            case Geometry geometry:
                icon = new PathIcon { Data = geometry, Width = 16, Height = 16 };
                break;
            case IImage image:
                icon = new Image { Source = image, Width = 16, Height = 16, Stretch = Stretch.Uniform };
                break;
            case string glyph when !string.IsNullOrWhiteSpace(glyph):
                icon = new TextBlock { Text = glyph, FontSize = 16 };
                break;
            case Func<Control?> create:
                icon = create();
                if (icon is null || icon.Parent is not null || icon.GetVisualParent() is not null ||
                    FactoryIcons.TryGetValue(icon, out _))
                    return null;
                FactoryIcons.Add(icon, FactoryMarker);
                break;
            default:
                return null;
        }

        icon.Name ??= "PART_SwipeActionIcon";
        icon.HorizontalAlignment = HorizontalAlignment.Center;
        icon.IsHitTestVisible = false;
        icon.Focusable = false;
        AutomationProperties.SetAccessibilityView(icon, AccessibilityView.Raw);
        KeyboardNavigation.SetTabNavigation(icon, KeyboardNavigationMode.None);
        return icon;
    }

    private void ObserveLists()
    {
        foreach (var old in _observed) old.CollectionChanged -= CollectionChanged;
        _observed.Clear();
        if (!_attached) return;
        foreach (var list in new[] { LeftItems, RightItems, TopItems, BottomItems })
            if (list is INotifyCollectionChanged notify && _observed.Add(notify))
                notify.CollectionChanged += CollectionChanged;
    }

    private void CollectionChanged(object? sender, NotifyCollectionChangedEventArgs args)
    {
        if (Dispatcher.UIThread.CheckAccess()) RefreshLists();
        else Dispatcher.UIThread.Post(() => { if (_attached && sender is INotifyCollectionChanged list && _observed.Contains(list)) RefreshLists(); });
    }

    private void RefreshLists()
    {
        _trayDirty = true;
        ResetPointer();
        SetSide(Actions(OpenSide).Count == 0 ? SwipeSide.None : OpenSide);
    }

    private void RefreshFaceBrush()
    {
        if (_face is not { } face) return;
        var theme = ActualThemeVariant;
        bool dark = theme == ThemeVariant.Dark || theme?.InheritVariant == ThemeVariant.Dark;
        bool contrast = theme?.Key.ToString()?.Contains("contrast", StringComparison.OrdinalIgnoreCase) == true;
        face.Background = Background ?? FindBrush(this, "AwA.SwipeSurfaceBrush", theme) ??
            FindBrush(this, "SolidBackgroundFillColorBaseBrush", theme) ??
            (contrast ? FindBrush(this, "SystemColorWindowColor", theme) ?? (dark ? Brushes.Black : Brushes.White) : null) ??
            new SolidColorBrush(Color.FromUInt32(dark ? 0xFF202020u : 0xFFF3F3F3u));
    }

    private static IBrush? FindBrush(Control owner, string key, ThemeVariant? theme) =>
        owner.TryFindResource(key, theme, out var value) ? value switch
        {
            IBrush brush => brush,
            Color color => new SolidColorBrush(color),
            _ => null,
        } : null;

    private static IBrush? ParseBrush(string? color)
    {
        if (string.IsNullOrWhiteSpace(color)) return null;
        color = color.Trim();
        if (color is ['#', _, _, _, _, _, _, _, _] &&
            uint.TryParse(color.AsSpan(1), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out var rgba))
            return new SolidColorBrush(Color.FromArgb((byte)rgba, (byte)(rgba >> 24), (byte)(rgba >> 16), (byte)(rgba >> 8)));
        return Color.TryParse(color, out var parsed) ? new SolidColorBrush(parsed) : null;
    }

    private sealed class SwipeLayout : Panel
    {
        private readonly Border _face;
        private readonly StackPanel _tray;

        internal SwipeLayout(Border face, StackPanel tray)
        {
            _face = face;
            _tray = tray;
            Children.Add(tray);
            Children.Add(face);
        }

        protected override Size MeasureOverride(Size available)
        {
            _face.Measure(available);
            _tray.Measure(available);
            return _face.DesiredSize; // An initially hidden tray never expands the card.
        }

        protected override Size ArrangeOverride(Size finalSize)
        {
            _tray.Arrange(new Rect(finalSize));
            _face.Arrange(new Rect(finalSize));
            return finalSize;
        }
    }
}
