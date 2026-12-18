using System;
using System.Collections;
using System.Threading;
using System.Threading.Tasks;
using global::Avalonia;
using global::Avalonia.Animation;
using global::Avalonia.Animation.Easings;
using global::Avalonia.Automation;
using global::Avalonia.Controls;
using global::Avalonia.Controls.Presenters;
using global::Avalonia.Controls.Primitives;
using global::Avalonia.Controls.Templates;
using global::Avalonia.Data;
using global::Avalonia.Input;
using global::Avalonia.Interactivity;
using global::Avalonia.Layout;
using global::Avalonia.Media;
using global::Avalonia.Styling;
using global::Avalonia.Threading;
using LayoutOrientation = global::Avalonia.Layout.Orientation;
using NativeButton = global::Avalonia.Controls.Button;
using NativeCarousel = global::Avalonia.Controls.Carousel;
using NativeScrollViewer = global::Avalonia.Controls.ScrollViewer;
using NativeSelectionMode = global::Avalonia.Controls.SelectionMode;

namespace AwA.FluentUI.Avalonia;

/// <summary>Native retained carousel with explicit page navigation and optional selection indicators.</summary>
public sealed partial class FlipView : NativeCarousel
{
    public static readonly DirectProperty<FlipView, bool> IsLoopingProperty =
        AvaloniaProperty.RegisterDirect<FlipView, bool>(nameof(IsLooping),
            view => view.IsLooping, (view, value) => view.IsLooping = value, defaultBindingMode: BindingMode.TwoWay);

    public static readonly StyledProperty<int> DefaultSelectedIndexProperty =
        AvaloniaProperty.Register<FlipView, int>(nameof(DefaultSelectedIndex));

    public static readonly StyledProperty<bool> ShowIndicatorsProperty =
        AvaloniaProperty.Register<FlipView, bool>(nameof(ShowIndicators));

    public static readonly StyledProperty<bool> ShowNavigationProperty =
        AvaloniaProperty.Register<FlipView, bool>(nameof(ShowNavigation), true);

    public static readonly StyledProperty<LayoutOrientation> OrientationProperty =
        AvaloniaProperty.Register<FlipView, LayoutOrientation>(nameof(Orientation), LayoutOrientation.Horizontal,
            validate: value => value is LayoutOrientation.Horizontal or LayoutOrientation.Vertical);
    public static readonly StyledProperty<bool> ReduceMotionProperty =
        AvaloniaProperty.Register<FlipView, bool>(nameof(ReduceMotion));
    public static readonly StyledProperty<string> PreviousLabelProperty =
        AvaloniaProperty.Register<FlipView, string>(nameof(PreviousLabel), "Previous page");

    public static readonly StyledProperty<string> NextLabelProperty =
        AvaloniaProperty.Register<FlipView, string>(nameof(NextLabel), "Next page");

    private static readonly IControlTemplate DefaultTemplate = new FuncControlTemplate<FlipView>((view, scope) =>
    {
        var items = new ItemsPresenter { Name = "PART_ItemsPresenter" };
        items.Bind(ItemsPresenter.ItemsPanelProperty, new Binding(nameof(ItemsPanel)) { Source = view });
        items.Bind(MarginProperty, new Binding(nameof(Padding)) { Source = view });
        var viewport = new FlipViewport
        {
            Name = "PART_ScrollViewer",
            Content = items,
            BringIntoViewOnFocusChange = false,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Hidden,
            VerticalScrollBarVisibility = ScrollBarVisibility.Hidden,
        };
        viewport.Bind(BackgroundProperty, new Binding(nameof(Background)) { Source = view, TargetNullValue = Brushes.Transparent });
        viewport.Bind(BorderBrushProperty, new Binding(nameof(BorderBrush)) { Source = view });
        viewport.Bind(BorderThicknessProperty, new Binding(nameof(BorderThickness)) { Source = view });

        var previous = new NavigationArrow(true) { Name = "PART_PreviousButton" };
        var next = new NavigationArrow(false) { Name = "PART_NextButton" };
        var indicators = new PipsPager
        {
            Name = "PART_IndicatorPager",
            MaxVisiblePips = 7,
            HorizontalAlignment = HorizontalAlignment.Center,
        };
        Grid.SetRow(indicators, 1);

        foreach (var part in new Control[] { items, viewport, previous, next, indicators })
            scope.Register(part.Name!, part);

        return new Grid
        {
            Background = Brushes.Transparent,
            RowDefinitions = new RowDefinitions("*,Auto"),
            Children = { viewport, previous, next, indicators },
        };
    });

    private NativeButton? _previous;
    private NativeButton? _next;
    private PipsPager? _indicators;
    private bool _syncingChrome;
    private bool _selectionQueued;
    private IDisposable? _verticalHeight, _verticalTransition;

    static FlipView()
    {
        TemplateProperty.OverrideDefaultValue<FlipView>(DefaultTemplate);
        ItemsPanelProperty.OverrideMetadata<FlipView>(new(defaultValue: RetainedPages,
            coerce: static (owner, panel) => ReferenceEquals(panel, RetainedPages) &&
                owner is FlipView view && (view._nativePanelOptedIn || view.IsSwipeEnabled || view.ViewportFraction != 1) ? NativePages : panel));
        // Use the same native single-selection model without forcing page zero
        // before the caller's explicit selection or initial fallback can be applied.
        SelectionModeProperty.OverrideDefaultValue<FlipView>(NativeSelectionMode.Single);
        FocusableProperty.OverrideDefaultValue<FlipView>(true);
        ClipToBoundsProperty.OverrideDefaultValue<FlipView>(true);
    }

    public FlipView()
    {
        Classes.Add("aw-fluent-flip-view");
        Initialized += (_, _) => EnsureInitialSelection();
    }

    public FlipView(IEnumerable items, IDataTemplate? itemTemplate = null) : this()
    {
        ArgumentNullException.ThrowIfNull(items);
        ItemTemplate = itemTemplate;
        ItemsSource = items;
    }

    /// <summary>The fallback page for a populated view with no explicit native selection.</summary>
    public int DefaultSelectedIndex { get => GetValue(DefaultSelectedIndexProperty); set => SetValue(DefaultSelectedIndexProperty, value); }
    public bool IsLooping { get => WrapSelection; set => SetCurrentValue(WrapSelectionProperty, value); }
    public bool ShowIndicators { get => GetValue(ShowIndicatorsProperty); set => SetValue(ShowIndicatorsProperty, value); }
    public bool ShowNavigation { get => GetValue(ShowNavigationProperty); set => SetValue(ShowNavigationProperty, value); }
    /// <summary>The page-navigation axis; horizontal remains the default.</summary>
    public LayoutOrientation Orientation { get => GetValue(OrientationProperty); set => SetValue(OrientationProperty, value); }
    /// <summary>Disable the AwA arrow fade and the default vertical transition.</summary>
    public bool ReduceMotion { get => GetValue(ReduceMotionProperty); set => SetValue(ReduceMotionProperty, value); }
    public string PreviousLabel { get => GetValue(PreviousLabelProperty); set => SetValue(PreviousLabelProperty, value); }
    public string NextLabel { get => GetValue(NextLabelProperty); set => SetValue(NextLabelProperty, value); }

    public event EventHandler<FlipViewSelectedIndexChangedEventArgs>? SelectedIndexChanged;

    public new void Previous()
    {
        if (IsEffectivelyEnabled) base.Previous();
    }

    public new void Next()
    {
        if (IsEffectivelyEnabled) base.Next();
    }

    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        CancelPageInteraction();
        if (_previous is { } oldPrevious) oldPrevious.Click -= OnPrevious;
        if (_next is { } oldNext) oldNext.Click -= OnNext;
        if (_indicators is { } oldIndicators) oldIndicators.SelectedIndexChanged -= OnIndicatorChanged;
        base.OnApplyTemplate(e);

        _dragViewport = e.NameScope.Find<FlipViewport>("PART_ScrollViewer");
        _dragItems = _dragViewport is null ? null : e.NameScope.Find<ItemsPresenter>("PART_ItemsPresenter");
        _previous = e.NameScope.Find<NativeButton>("PART_PreviousButton");
        _next = e.NameScope.Find<NativeButton>("PART_NextButton");
        _indicators = e.NameScope.Find<PipsPager>("PART_IndicatorPager");
        if (_previous is { } previous) previous.Click += OnPrevious;
        if (_next is { } next) next.Click += OnNext;
        if (_indicators is { } indicators) indicators.SelectedIndexChanged += OnIndicatorChanged;
        EnsureInitialSelection();
        ApplyAxis();
        SyncChrome();
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == IsSwipeEnabledProperty || change.Property == ViewportFractionProperty)
        {
            _nativePanelOptedIn |= IsSwipeEnabled || ViewportFraction != 1;
            CoerceValue(ItemsPanelProperty);
        }
        if (change.Property == ItemTemplateProperty || change.Property == ItemContainerThemeProperty ||
            change.Property == DisplayMemberBindingProperty)
            (ItemsPanelRoot as FlipPagePanel)?.RebuildGeneratedPages();
        if (_pageSettlement is { } settling &&
            ((change.Property == SelectedIndexProperty && SelectedIndex != settling.Selection) ||
             change.Property == OrientationProperty || change.Property == PageTransitionProperty ||
             change.Property == ReduceMotionProperty || change.Property == ItemsPanelProperty ||
             change.Property == ItemsSourceProperty || change.Property == ItemCountProperty ||
             change.Property == IsSwipeEnabledProperty || change.Property == ViewportFractionProperty ||
             change.Property == IsEffectivelyEnabledProperty || change.Property == IsVisibleProperty ||
             (change.Property == BoundsProperty && change.GetOldValue<Rect>().Size != change.GetNewValue<Rect>().Size)))
            StopPageSettlement();

        if (_dragPointer is not null &&
            (change.Property == OrientationProperty || change.Property == SelectedIndexProperty ||
             change.Property == SelectedItemProperty || change.Property == ItemCountProperty ||
             change.Property == ItemsSourceProperty || change.Property == ItemsPanelProperty || change.Property == WrapSelectionProperty ||
             change.Property == IsSwipeEnabledProperty || change.Property == ViewportFractionProperty ||
             change.Property == IsEffectivelyEnabledProperty || change.Property == IsVisibleProperty))
            ClearPageGesture();

        if (change.Property == OrientationProperty || change.Property == PageTransitionProperty || change.Property == ReduceMotionProperty)
            (ItemsPanelRoot as FlipPagePanel)?.InvalidatePages(stopTransition: true);

        if (change.Property == OrientationProperty || change.Property == ReduceMotionProperty)
        {
            ApplyAxis();
            SyncChrome();
        }
        else if (change.Property == SelectedIndexProperty)
        {
            (ItemsPanelRoot as FlipPagePanel)?.InvalidatePages();
            var (oldValue, newValue) = change.GetOldAndNewValue<int>();
            SyncChrome();
            SelectedIndexChanged?.Invoke(this, new(oldValue, newValue));
        }
        else if (change.Property == WrapSelectionProperty)
        {
            var (oldValue, newValue) = change.GetOldAndNewValue<bool>();
            RaisePropertyChanged(IsLoopingProperty, oldValue, newValue);
            SyncChrome();
        }
        else if (change.Property == ItemCountProperty || change.Property == DefaultSelectedIndexProperty)
        {
            SyncChrome();
            QueueInitialSelection();
        }
        else if (change.Property == ShowNavigationProperty || change.Property == ShowIndicatorsProperty ||
            change.Property == PreviousLabelProperty || change.Property == NextLabelProperty ||
            change.Property == IsPointerOverProperty || change.Property == IsKeyboardFocusWithinProperty ||
            change.Property == IsEffectivelyEnabledProperty)
        {
            SyncChrome();
        }
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        if (e.Key is not (Key.Left or Key.Right or Key.Up or Key.Down or Key.Home or Key.End))
        {
            base.OnKeyDown(e);
            return;
        }

        // Native Carousel can accept both axes; only the current AwA axis moves pages.
        // Page editors, lists and indicators keep ownership of their navigation.
        if (e.Handled || e.KeyModifiers != KeyModifiers.None || !IsEffectivelyEnabled || ItemCount <= 1 ||
            (e.Source != this && e.Source != _previous && e.Source != _next)) return;
        var rtl = FlowDirection == global::Avalonia.Media.FlowDirection.RightToLeft;
        bool vertical = Orientation == LayoutOrientation.Vertical;
        var destination = e.Key switch
        {
            Key.Left when !vertical => SelectedIndex + (rtl ? 1 : -1),
            Key.Right when !vertical => SelectedIndex + (rtl ? -1 : 1),
            Key.Up when vertical => SelectedIndex - 1,
            Key.Down when vertical => SelectedIndex + 1,
            Key.Home => 0,
            Key.End => ItemCount - 1,
            _ => (int?)null,
        };
        if (destination is not int index) return;
        e.Handled = true;
        index = IsLooping ? (index + ItemCount) % ItemCount : Math.Clamp(index, 0, ItemCount - 1);
        if (index != SelectedIndex) SetCurrentValue(SelectedIndexProperty, index);
    }

    private void ApplyAxis()
    {
        if (_previous is NavigationArrow previous) previous.SetAxis(Orientation);
        if (_next is NavigationArrow next) next.SetAxis(Orientation);
        if (Orientation != LayoutOrientation.Vertical)
        {
            _verticalHeight?.Dispose();
            _verticalHeight = null;
        }
        else if (_verticalHeight is null && !IsSet(HeightProperty))
        {
            _verticalHeight = SetValue(HeightProperty, 270d, BindingPriority.Style);
        }

        if (Orientation != LayoutOrientation.Vertical || ReduceMotion)
        {
            _verticalTransition?.Dispose();
            _verticalTransition = null;
        }
        else if (_verticalTransition is null && !IsSet(PageTransitionProperty))
        {
            // Carousel's 1.0 viewport continues to realize the selected whole page.
            // Its X-valued logical offset is bookkeeping in this mode; the native
            // PageSlide drives the actual Y motion without rotating descendants.
            _verticalTransition = SetValue(PageTransitionProperty, new VerticalPageSlide(), BindingPriority.Style);
        }
    }

    private sealed class VerticalPageSlide : PageSlide
    {
        public VerticalPageSlide() : base(TimeSpan.FromMilliseconds(333), PageSlide.SlideAxis.Vertical) =>
            SlideInEasing = SlideOutEasing = new SplineEasing(.1, .9, .2, 1);

        public override async Task Start(Visual? from, Visual? to, bool forward, CancellationToken cancellationToken)
        {
            // The old page is still painted during the native animation, but it
            // must not intercept clicks meant for the newly selected page.
            using var inactive = from?.SetValue(InputElement.IsHitTestVisibleProperty, false, BindingPriority.Animation);
            await base.Start(from, to, forward, cancellationToken);
        }
    }

    private void QueueInitialSelection()
    {
        if (!IsInitialized || ItemCount == 0 || _selectionQueued) return;
        _selectionQueued = true;
        Dispatcher.UIThread.Post(() =>
        {
            _selectionQueued = false;
            EnsureInitialSelection();
        });
    }

    private void EnsureInitialSelection()
    {
        if (ItemCount > 0 && SelectedIndex < 0)
            SelectedIndex = Math.Clamp(DefaultSelectedIndex, 0, ItemCount - 1);
    }

    private void SyncChrome()
    {
        if (_syncingChrome) return;
        _syncingChrome = true;
        try
        {
            bool multiple = ItemCount > 1;
            bool shown = ShowNavigation && multiple;
            UpdateNavigation(_previous, shown, multiple && (IsLooping || SelectedIndex > 0), PreviousLabel);
            UpdateNavigation(_next, shown, multiple && (IsLooping || SelectedIndex < ItemCount - 1), NextLabel);
            if (_indicators is { } indicators)
            {
                indicators.IsVisible = ShowIndicators && multiple;
                // Avoid creating hidden indicator contents when the feature isn't enabled.
                indicators.NumberOfPages = indicators.IsVisible ? ItemCount : 0;
                if (indicators.IsVisible) indicators.SelectedPageIndex = Math.Max(0, SelectedIndex);
            }
        }
        finally
        {
            _syncingChrome = false;
        }
    }

    private void UpdateNavigation(NativeButton? button, bool shown, bool canMove, string label)
    {
        if (button is null) return;
        if (button.IsFocused && (!shown || !canMove) && IsEffectivelyEnabled)
            Focus(NavigationMethod.Directional);
        button.IsVisible = shown;
        button.IsEnabled = canMove;
        AutomationProperties.SetName(button, label);
        if (button is NavigationArrow arrow)
            arrow.UpdateReveal(shown && canMove && IsEffectivelyEnabled,
                IsPointerOver || IsKeyboardFocusWithin, ReduceMotion);
    }

    private sealed class NavigationArrow : NativeButton
    {
        private static readonly Geometry PreviousGlyph = Geometry.Parse("M5.7,0.4 L2.1,4 5.7,7.6 5,8.3 0.7,4 5,0 Z");
        private static readonly Geometry NextGlyph = Geometry.Parse("M0.7,0.4 L4.3,4 0.7,7.6 1.4,8.3 5.7,4 1.4,0 Z");
        private static readonly Geometry UpGlyph = Geometry.Parse("M0.4,5.7 L4,2.1 7.6,5.7 8.3,5 4,0.7 0,5 Z");
        private static readonly Geometry DownGlyph = Geometry.Parse("M0.4,0.7 L4,4.3 7.6,0.7 8.3,1.4 4,5.7 0,1.4 Z");
        private readonly bool _previous;
        private LayoutOrientation _axis;
        private readonly Transitions _fade = new()
        {
            new DoubleTransition
            {
                Property = OpacityProperty,
                Duration = TimeSpan.FromMilliseconds(167),
                Easing = new SplineEasing(0, 0, .58, 1),
            },
        };
        private Border? _plate;
        private PathIcon? _glyph;
        private bool _available;

        internal NavigationArrow(bool previous)
        {
            _previous = previous;
            CornerRadius = new CornerRadius(4);
            SetAxis(LayoutOrientation.Horizontal);
            Opacity = 0;
            IsHitTestVisible = false;
            FocusAdorner = AwAButtonTheme.FocusTemplate;
            Template = new FuncControlTemplate<NavigationArrow>((button, names) =>
            {
                button._glyph = new PathIcon
                {
                    HorizontalAlignment = HorizontalAlignment.Center,
                    VerticalAlignment = VerticalAlignment.Center,
                };
                button._plate = new Border
                {
                    Name = "PART_FlipNavigationPlate", CornerRadius = new CornerRadius(4),
                    Child = button._glyph,
                };
                names.Register(button._plate.Name!, button._plate);
                button.UpdateGlyph();
                button.UpdateBrushes();
                return button._plate;
            });
            ActualThemeVariantChanged += (_, _) => UpdateBrushes();
            ResourcesChanged += (_, _) => UpdateBrushes();
        }

        internal void SetAxis(LayoutOrientation orientation)
        {
            _axis = orientation;
            if (orientation == LayoutOrientation.Vertical)
            {
                Width = 38;
                Height = 16;
                HorizontalAlignment = HorizontalAlignment.Center;
                VerticalAlignment = _previous ? VerticalAlignment.Top : VerticalAlignment.Bottom;
                Margin = _previous ? new Thickness(0, 1, 0, 0) : new Thickness(0, 0, 0, 1);
            }
            else
            {
                Width = 16;
                Height = 38;
                HorizontalAlignment = _previous ? HorizontalAlignment.Left : HorizontalAlignment.Right;
                VerticalAlignment = VerticalAlignment.Center;
                Margin = _previous ? new Thickness(1, 0, 0, 0) : new Thickness(0, 0, 1, 0);
            }
            UpdateGlyph();
        }

        private void UpdateGlyph()
        {
            if (_glyph is not { } glyph) return;
            bool vertical = _axis == LayoutOrientation.Vertical;
            glyph.Width = vertical ? 8 : 6;
            glyph.Height = vertical ? 6 : 8;
            glyph.Data = vertical ? (_previous ? UpGlyph : DownGlyph) : (_previous ? PreviousGlyph : NextGlyph);
        }

        internal void UpdateReveal(bool available, bool requested, bool reduceMotion)
        {
            bool animate = available && _available && !reduceMotion;
            if (!animate) Transitions = null;
            else if (Transitions is null) Transitions = _fade;
            _available = available;
            var revealed = available && requested;
            IsHitTestVisible = revealed;
            Opacity = revealed ? 1 : 0;
        }

        protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
        {
            base.OnPropertyChanged(change);
            if (change.Property == IsPressedProperty || change.Property == IsPointerOverProperty ||
                change.Property == IsEffectivelyEnabledProperty)
                UpdateBrushes();
        }

        private void UpdateBrushes()
        {
            if (_plate is not { } plate || _glyph is not { } glyph) return;
            var variant = ActualThemeVariant;
            var dark = variant == ThemeVariant.Dark || variant?.InheritVariant == ThemeVariant.Dark;
            var highContrast = variant?.Key.ToString()?.Contains("contrast", StringComparison.OrdinalIgnoreCase) == true;
            var suffix = IsPressed ? "Pressed" : IsPointerOver ? "PointerOver" : "";
            plate.Background = ThemedBrush("FlipViewNextPreviousButtonBackground" + suffix) ??
                ThemedBrush("AcrylicInAppFillColorDefaultBrush") ??
                (highContrast ? (dark ? Brushes.Black : Brushes.White) :
                    new SolidColorBrush(Color.FromUInt32(dark ? 0xDB2C2C2Cu : 0xEBFCFCFCu)));
            glyph.Foreground = ThemedBrush("FlipViewNextPreviousArrowForeground" + suffix) ??
                ThemedBrush(suffix.Length == 0 ? "ControlStrongFillColorDefaultBrush" : "TextFillColorSecondaryBrush") ??
                (highContrast ? (dark ? Brushes.White : Brushes.Black) :
                    new SolidColorBrush(Color.FromUInt32(dark ?
                        (suffix.Length == 0 ? 0x8BFFFFFFu : 0xC5FFFFFFu) :
                        (suffix.Length == 0 ? 0x72000000u : 0x9E000000u))));
        }

        private IBrush? ThemedBrush(string key) =>
            this.TryFindResource(key, ActualThemeVariant, out var value) ? value switch
            {
                IBrush brush => brush,
                Color color => new SolidColorBrush(color),
                _ => null,
            } : null;
    }

    private void OnPrevious(object? sender, RoutedEventArgs e) => Previous();
    private void OnNext(object? sender, RoutedEventArgs e) => Next();

    private void OnIndicatorChanged(object? sender, PipsPagerSelectionChangedEventArgs e)
    {
        if (!_syncingChrome && IsEffectivelyEnabled && e.SelectedPageIndex >= 0 && e.SelectedPageIndex < ItemCount)
            SelectedIndex = e.SelectedPageIndex;
    }
}

public sealed class FlipViewSelectedIndexChangedEventArgs(int previousIndex, int selectedIndex) : EventArgs
{
    public int PreviousIndex { get; } = previousIndex;
    public int SelectedIndex { get; } = selectedIndex;
}

