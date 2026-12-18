using System;
using Avalonia;
using Avalonia.Animation;
using Avalonia.Animation.Easings;
using Avalonia.Automation;
using Avalonia.Automation.Peers;
using Avalonia.Automation.Provider;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Controls.Documents;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Templates;
using Avalonia.Data;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Styling;
using Avalonia.Threading;
using Avalonia.VisualTree;

namespace AwA.FluentUI.Avalonia;

/// <summary>An independently selectable AwA row with optional multi-selection chrome.</summary>
public sealed class ItemContainer : ContentControl
{
    public static readonly StyledProperty<bool?> IsSelectedProperty =
        AvaloniaProperty.Register<ItemContainer, bool?>(nameof(IsSelected));
    public static readonly StyledProperty<bool> DefaultSelectedProperty =
        AvaloniaProperty.Register<ItemContainer, bool>(nameof(DefaultSelected));
    public static readonly StyledProperty<bool> CanUserSelectProperty =
        AvaloniaProperty.Register<ItemContainer, bool>(nameof(CanUserSelect), true);
    public static readonly StyledProperty<bool> ShowSelectionCheckBoxProperty =
        AvaloniaProperty.Register<ItemContainer, bool>(nameof(ShowSelectionCheckBox));
    public static readonly StyledProperty<bool> ReduceMotionProperty =
        AvaloniaProperty.Register<ItemContainer, bool>(nameof(ReduceMotion));
    public static readonly DirectProperty<ItemContainer, bool> CurrentIsSelectedProperty =
        AvaloniaProperty.RegisterDirect<ItemContainer, bool>(nameof(CurrentIsSelected), row => row.CurrentIsSelected);

    private bool _localSelection, _selectionInitialized, _selected, _pointerDown;
    private Key _activationKey;
    private Border? _chrome, _indicator, _selectionBox;
    private PathIcon? _tick;
    private ScaleTransform? _indicatorScale;

    static ItemContainer()
    {
        TemplateProperty.OverrideDefaultValue<ItemContainer>(new FuncControlTemplate<ItemContainer>(
            (owner, scope) => owner.CreateView(scope)));
        FocusableProperty.OverrideDefaultValue<ItemContainer>(true);
        FocusAdornerProperty.OverrideDefaultValue<ItemContainer>(new FuncTemplate<Control>(() =>
        {
            var border = new Border { CornerRadius = new CornerRadius(4), BorderThickness = new Thickness(2), IsHitTestVisible = false };
            void Repaint()
            {
                var dark = border.ActualThemeVariant == ThemeVariant.Dark;
                border.BorderBrush = border.TryFindResource("FocusStrokeColorOuterBrush", border.ActualThemeVariant, out var value) &&
                    value is IBrush brush ? brush : dark ? Brushes.White : Brushes.Black;
            }
            border.ActualThemeVariantChanged += (_, _) => Repaint();
            border.ResourcesChanged += (_, _) => Repaint();
            Repaint();
            return border;
        }));
        MinHeightProperty.OverrideDefaultValue<ItemContainer>(40);
        PaddingProperty.OverrideDefaultValue<ItemContainer>(new Thickness(12, 8));
    }

    public ItemContainer()
    {
        AddHandler(TappedEvent, OnTapped);
        ActualThemeVariantChanged += (_, _) => UpdateChrome();
        ResourcesChanged += (_, _) => UpdateChrome();
    }

    public ItemContainer(object? child) : this() => Content = child;

    public object? Child { get => Content; set => Content = value; }

    /// <summary>Set a value to control selection externally; null uses the local selection state.</summary>
    public bool? IsSelected { get => GetValue(IsSelectedProperty); set => SetValue(IsSelectedProperty, value); }
    public bool DefaultSelected { get => GetValue(DefaultSelectedProperty); set => SetValue(DefaultSelectedProperty, value); }
    public bool CanUserSelect { get => GetValue(CanUserSelectProperty); set => SetValue(CanUserSelectProperty, value); }
    public bool ShowSelectionCheckBox { get => GetValue(ShowSelectionCheckBoxProperty); set => SetValue(ShowSelectionCheckBoxProperty, value); }
    public bool ReduceMotion { get => GetValue(ReduceMotionProperty); set => SetValue(ReduceMotionProperty, value); }
    public bool CurrentIsSelected => _selected;
    public Action<bool>? IsSelectedChanged { get; set; }
    public Action? ItemInvoked { get; set; }

    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        base.OnApplyTemplate(e);
        if (!_selectionInitialized)
        {
            _selectionInitialized = true;
            _localSelection = IsSelected ?? DefaultSelected;
        }
        _chrome = e.NameScope.Find("PART_Row") as Border;
        _indicator = e.NameScope.Find("PART_SelectionIndicator") as Border;
        _indicatorScale = _indicator?.RenderTransform as ScaleTransform;
        _selectionBox = e.NameScope.Find("PART_SelectionCheckBox") as Border;
        _tick = e.NameScope.Find("PART_SelectionTick") as PathIcon;
        ReadSelection();
        UpdateMotion();
        UpdateChrome();
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == IsSelectedProperty && _selectionInitialized)
            _localSelection = IsSelected ?? _localSelection;
        if (change.Property == IsSelectedProperty || change.Property == DefaultSelectedProperty)
            ReadSelection();
        if (change.Property == IsFocusedProperty && !IsFocused)
            _activationKey = Key.None;
        if (change.Property == IsEffectivelyEnabledProperty && !IsEffectivelyEnabled)
        {
            _pointerDown = false;
            _activationKey = Key.None;
        }
        if (change.Property == ReduceMotionProperty)
            UpdateMotion();
        if (change.Property == IsPointerOverProperty || change.Property == IsEffectivelyEnabledProperty ||
            change.Property == IsFocusedProperty || change.Property == ShowSelectionCheckBoxProperty ||
            change.Property == BackgroundProperty || change.Property == ForegroundProperty)
            UpdateChrome();
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (e.Handled || !IsFocused || !IsEffectivelyEnabled || e.Key is not (Key.Enter or Key.Space))
            return;
        e.Handled = true;
        if (_activationKey == e.Key) return;
        _activationKey = e.Key;
        UpdateChrome();
        Activate();
    }

    protected override void OnKeyUp(KeyEventArgs e)
    {
        base.OnKeyUp(e);
        if (_activationKey != e.Key) return;
        _activationKey = Key.None;
        UpdateChrome();
        e.Handled = true;
    }

    protected override void OnPointerPressed(PointerPressedEventArgs e)
    {
        base.OnPointerPressed(e);
        if (e.Handled || !IsEffectivelyEnabled || IsInteractiveDescendant(e.Source) ||
            !e.GetCurrentPoint(this).Properties.IsLeftButtonPressed)
            return;
        _pointerDown = true;
        Focus(NavigationMethod.Pointer);
        UpdateChrome();
    }

    protected override void OnPointerReleased(PointerReleasedEventArgs e)
    {
        base.OnPointerReleased(e);
        ReleasePointer();
    }

    protected override void OnPointerExited(PointerEventArgs e)
    {
        base.OnPointerExited(e);
        ReleasePointer();
    }

    protected override void OnPointerCaptureLost(PointerCaptureLostEventArgs e)
    {
        base.OnPointerCaptureLost(e);
        ReleasePointer();
    }

    protected override AutomationPeer OnCreateAutomationPeer() => new ItemPeer(this);

    private void ReleasePointer()
    {
        if (!_pointerDown) return;
        _pointerDown = false;
        UpdateChrome();
    }

    private void OnTapped(object? sender, TappedEventArgs e)
    {
        if (e.Handled || !IsEffectivelyEnabled || IsInteractiveDescendant(e.Source)) return;
        e.Handled = true;
        Activate();
    }

    private bool IsInteractiveDescendant(object? source)
    {
        for (var v = source as Visual; v is not null && !ReferenceEquals(v, this); v = v.GetVisualParent())
            if (v is InputElement { Focusable: true } || v is ItemContainer)
                return true;
        return false;
    }

    private void Activate()
    {
        if (!IsEffectivelyEnabled) return;
        RequestSelection(!CurrentIsSelected);
        ItemInvoked?.Invoke();
    }

    private void RequestSelection(bool selected)
    {
        if (!IsEffectivelyEnabled || !CanUserSelect || selected == CurrentIsSelected) return;
        if (IsSelected is null)
        {
            _selectionInitialized = true;
            _localSelection = selected;
            ReadSelection();
        }
        IsSelectedChanged?.Invoke(selected);
    }

    private void ReadSelection()
    {
        bool next = IsSelected ?? (_selectionInitialized ? _localSelection : DefaultSelected);
        if (SetAndRaise(CurrentIsSelectedProperty, ref _selected, next))
        {
            PseudoClasses.Set(":selected", next);
            UpdateChrome();
        }
    }

    private Border CreateView(INameScope scope)
    {
        var glyph = new PathIcon
        {
            Name = "PART_SelectionTick", Width = 12, Height = 12,
            Data = Geometry.Parse("M 1,6 L 2.4,4.6 L 5,7.2 L 10.7,1.5 L 12,2.8 L 5,9.9 Z"),
            HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center,
            IsHitTestVisible = false,
        };
        var box = new Border
        {
            Name = "PART_SelectionCheckBox", Width = 18, Height = 18, VerticalAlignment = VerticalAlignment.Center,
            BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(4), Child = glyph,
        };
        var presenter = new ContentPresenter
        {
            Name = "PART_ContentPresenter", VerticalAlignment = VerticalAlignment.Center,
        };
        presenter.Bind(ContentPresenter.ContentProperty, new Binding(nameof(Content)) { Source = this });
        presenter.Bind(ContentPresenter.ContentTemplateProperty, new Binding(nameof(ContentTemplate)) { Source = this });
        var columns = new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,*"), ColumnSpacing = 10 };
        Grid.SetColumn(presenter, 1);
        columns.Children.Add(box);
        columns.Children.Add(presenter);
        box.PropertyChanged += (_, e) =>
        {
            if (e.Property == IsVisibleProperty)
                columns.ColumnSpacing = box.IsVisible ? 10 : 0;
        };
        var body = new Border { Child = columns };
        body.Bind(Border.PaddingProperty, new Binding(nameof(Padding)) { Source = this });

        var stripe = new Border
        {
            Name = "PART_SelectionIndicator", Width = 3, Height = 16, CornerRadius = new CornerRadius(2),
            HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Center,
            RenderTransformOrigin = RelativePoint.Center, RenderTransform = new ScaleTransform(1, CurrentIsSelected ? 1 : 0),
            IsHitTestVisible = false,
        };
        var row = new Border
        {
            Name = "PART_Row", CornerRadius = new CornerRadius(4), BorderThickness = default,
            Child = new Grid { Children = { body, stripe } },
        };
        foreach (var part in new Control[] { glyph, box, presenter, stripe, row })
            scope.Register(part.Name!, part);
        AutomationProperties.SetAccessibilityView(box, AccessibilityView.Raw);
        return row;
    }

    private void UpdateMotion()
    {
        if (_indicatorScale is { } scale)
            scale.Transitions = ReduceMotion ? null : new Transitions
            {
                new DoubleTransition { Property = ScaleTransform.ScaleYProperty, Duration = TimeSpan.FromMilliseconds(167),
                    Easing = new SplineEasing(0, 0, 0, 1) },
            };
        if (_chrome is { } row)
            row.Transitions = ReduceMotion ? null : new Transitions
            {
                new BrushTransition { Property = Border.BackgroundProperty, Duration = TimeSpan.FromMilliseconds(83),
                    Easing = new SplineEasing(0, 0, .58, 1) },
            };
    }

    private void UpdateChrome()
    {
        if (_chrome is not { } row) return;
        bool selected = CurrentIsSelected;
        var accent = Paint("AccentFillColorDefaultBrush", "#0067C0", "#60CDFF");
        row.Background = IsEffectivelyEnabled && selected
            ? Paint("ControlFillColorTertiaryBrush", "#F5F5F5", "#373737")
            : IsEffectivelyEnabled && IsPointerOver
                ? Paint("SubtleFillColorSecondaryBrush", "#09000000", "#0FFFFFFF")
                : Background ?? Brushes.Transparent;
        TextElement.SetForeground(row, IsEffectivelyEnabled
            ? Foreground ?? Paint("TextFillColorPrimaryBrush", "#E4000000", "#FFFFFF")
            : Paint("TextFillColorDisabledBrush", "#5C000000", "#5DFFFFFF"));
        if (_indicator is { } stripe) stripe.Background = accent;
        if (_indicatorScale is { } scale) scale.ScaleY = selected ? (_pointerDown || _activationKey != Key.None ? .625 : 1) : 0;
        if (_selectionBox is { } box)
        {
            box.IsVisible = ShowSelectionCheckBox;
            box.BorderBrush = selected ? accent : Paint("ControlStrongStrokeColorDefaultBrush", "#72000000", "#8AFFFFFF");
            box.Background = selected ? accent : Brushes.Transparent;
        }
        if (_tick is { } tick)
        {
            tick.IsVisible = selected;
            tick.Foreground = Paint("TextOnAccentFillColorPrimaryBrush", "#FFFFFF", "#000000");
        }
    }

    private IBrush Paint(string resource, string light, string dark)
    {
        var theme = ActualThemeVariant;
        if (this.TryFindResource(resource, theme, out var value) && value is IBrush brush)
            return brush;
        return Brush.Parse(theme == ThemeVariant.Dark || theme?.InheritVariant == ThemeVariant.Dark ? dark : light);
    }

    private sealed class ItemPeer : ContentControlAutomationPeer, ISelectionItemProvider, IInvokeProvider
    {
        public ItemPeer(ItemContainer owner) : base(owner)
        {
            owner.PropertyChanged += (_, e) =>
            {
                if (e.Property == CurrentIsSelectedProperty)
                    RaisePropertyChangedEvent(SelectionItemPatternIdentifiers.IsSelectedProperty, !Row.CurrentIsSelected, Row.CurrentIsSelected);
            };
        }

        private ItemContainer Row => (ItemContainer)Owner;
        protected override string GetClassNameCore() => nameof(ItemContainer);
        protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.ListItem;
        protected override bool IsContentElementCore() => true;
        protected override bool IsControlElementCore() => true;
        public bool IsSelected => Row.CurrentIsSelected;
        public ISelectionProvider? SelectionContainer => null; // This control owns independent selection, not a list.
        public void AddToSelection() => Dispatcher.UIThread.Post(() => Row.RequestSelection(true));
        public void RemoveFromSelection() => Dispatcher.UIThread.Post(() => Row.RequestSelection(false));
        public void Select() => AddToSelection();
        public void Invoke() => Dispatcher.UIThread.Post(Row.Activate);
    }
}
