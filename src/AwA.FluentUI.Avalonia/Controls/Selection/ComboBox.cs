using System;
using System.Collections;
using System.Runtime.InteropServices;
using global::Avalonia;
using global::Avalonia.Controls;
using global::Avalonia.Controls.Presenters;
using global::Avalonia.Controls.Primitives;
using global::Avalonia.Controls.Templates;
using global::Avalonia.Data;
using global::Avalonia.Layout;
using global::Avalonia.Input;
using global::Avalonia.Interactivity;
using global::Avalonia.Media;
using global::Avalonia.Platform;
using global::Avalonia.Styling;
using global::Avalonia.Threading;
using global::Avalonia.VisualTree;
using NativeTextBox = global::Avalonia.Controls.TextBox;
using NativeComboBox = global::Avalonia.Controls.ComboBox;
using NativeComboBoxItem = global::Avalonia.Controls.ComboBoxItem;

namespace AwA.FluentUI.Avalonia;

/// <summary>
/// Native Avalonia selector with AwA row geometry and selection styling. Items stay as
/// the supplied models or containers, including when several items have the same display text.
/// </summary>
/// <remarks>
/// Editable mode uses Avalonia's native <see cref="NativeComboBox.IsEditable"/> and
/// <see cref="NativeComboBox.Text"/>. Optional editable filtering preserves original items and indices.
/// Both popup modes have sampled
/// AwA open reveals; native commit and close are immediate. Non-editable chevron motion is pointer-only.
/// </remarks>
public sealed partial class ComboBox : NativeComboBox
{
    public static readonly StyledProperty<bool> ReduceMotionProperty =
        AvaloniaProperty.Register<ComboBox, bool>(nameof(ReduceMotion));

    /// <summary>Optional popup-surface brush in this control's or an ancestor's resources.</summary>
    public const string PopupBackgroundResourceKey = "AwAComboPopupFill";
    /// <summary>Optional selected-row indicator brush.</summary>
    public const string SelectionIndicatorResourceKey = "AwAComboSelectionPill";
    /// <summary>Optional selected-row plate brush.</summary>
    public const string SelectedItemBackgroundResourceKey = "AwAComboSelectedItemBackground";
    /// <summary>Optional focused underline brush.</summary>
    public const string EditableAccentResourceKey = "AwAComboEditableAccent";
    /// <summary>Optional editable text selection background brush.</summary>
    public const string EditableSelectionBackgroundResourceKey = "AwAComboEditableSelectionBackground";
    /// <summary>Optional editable text selection foreground brush.</summary>
    public const string EditableSelectionForegroundResourceKey = "AwAComboEditableSelectionForeground";

    /// <summary>Optional brush for the light, non-editable, resting chevron. Native explicit resources take precedence.</summary>
    public const string LightChevronBrushResourceKey = "AwAComboLightChevronBrush";

    private const double EditableRevealDurationMs = 167;
    private const double SelectionRevealDurationMs = 225;
    private const double SplitNearEdgeCleared = .074;

    // AwA ComboBox.css fw-editable-combo-reveal-above, interpreted as a
    // piecewise-linear inset. Opening below mirrors the same curve vertically.
    private static readonly (double Progress, double Inset)[] EditableRevealKeyframes =
    [
        (0, .355), (.09, .29), (.18, .255), (.27, .191),
        (.36, .144), (.45, .106), (.54, .077), (.63, .052),
        (.72, .033), (.81, .017), (.90, .004), (1, 0),
    ];

    // AwA ComboBox.css fw-combo-reveal. The nearer edge clears at 7.4%,
    // while the farther edge follows the sampled native tail.
    private static readonly (double Progress, double Inset)[] SelectionRevealKeyframes =
    [
        (0, 1), (SplitNearEdgeCleared, .64), (.148, .48), (.222, .37),
        (.296, .285), (.37, .224), (.444, .172), (.556, .103),
        (.63, .069), (.704, .043), (.815, .017), (.926, .004), (1, 0),
    ];

    // Original AwA ComboBox.css marker frames at 60Hz. Only the drawn glyph moves, not the trigger or its popup.
    private static readonly double[] ChevronDown =
        [0, .256035, .539825, .819969, 1.085056, 1.327211, 1.538716, 1.710254, 1.828972, 1.875];
    private static readonly double[] ChevronUp =
        [1.875, 1.750410, 1.340614, .616794, -.276942, -.75, -.736447, -.671275, -.488793, -.314535,
         -.212530, -.146450, -.100395, -.067193, -.043032, -.025632, -.013515, -.005663, 0];
    private enum ChevronPhase { Idle, Down, Held, Up }

    private static readonly FuncControlTemplate<PathIcon> ChevronTemplate = new((icon, _) =>
    {
        var glyph = new SmallChevron { Name = "PART_AwASmallChevron" };
        glyph.Bind(SmallChevron.FillProperty, icon.GetObservable(PathIcon.ForegroundProperty));
        return glyph;
    });

    static ComboBox() => MinHeightProperty.OverrideDefaultValue<ComboBox>(32d);

    private Popup? _appearancePopup;

    private NativeTextBox? _editor;
    private Grid? _fieldGrid;
    private GridLength _defaultArrowWidth;
    private Border? _editableUnderline;
    private Border? _popupSurface;
    private IDisposable? _editableMaximum;
    private bool _editablePopupCustomized;
    private PlacementMode _originalPlacement;
    private bool _originalOverlay;
    private bool _originalFocusCapture;
    private int _editableHighlight = -1;
    private (string? Text, int Start, int End, int Caret)? _editableSelection;
    private int _editVersion;
    private readonly Action<TopLevel, Action<TimeSpan>> _requestChevronFrame;
    private readonly Action<TimeSpan> _onChevronFrame;
    private PathIcon? _chevronPart;
    private SmallChevron? _movingChevron;
    private IPointer? _chevronPointer;
    private ChevronPhase _chevronPhase;
    private TimeSpan? _chevronStart;
    private bool _chevronFrameQueued;
    private readonly Action<TimeSpan> _advancePopupReveal;
    private PopupRevealClipSource? _popupRevealClip;
    private Border? _popupRevealSurface;
    private IDisposable? _popupRevealLease;
    private TimeSpan? _popupRevealStart;
    private double _popupRevealProgress;
    private bool _popupRevealFrameQueued;
    private bool _popupRevealIsEditable;


    public ComboBox() : this(static (root, frame) => root.RequestAnimationFrame(frame)) { }

    private ComboBox(Action<TopLevel, Action<TimeSpan>> requestChevronFrame)
    {
        _advancePopupReveal = AdvancePopupReveal;
        _onChevronFrame = OnChevronFrame;
        _requestChevronFrame = requestChevronFrame;
        Classes.Add("aw-fluent-combo-box");
        Resources.MergedDictionaries.Add(new ComboPalette.NativeResourceOverrides(this, false));
        DropDownOpened += (_, _) => OnPopupDropDownOpened();
        DropDownClosed += (_, _) => OnPopupDropDownClosed();
        LayoutUpdated += LayoutPopup;
        AttachedToVisualTree += (_, _) => UpdateFilterAvailability();
        DetachedFromVisualTree += (_, _) =>
        {
            ReleaseEditableFilter();
            StopPopupReveal();
            ResetChevron();
        };
        AddHandler(PointerPressedEvent, ChevronPressed, RoutingStrategies.Tunnel);
        AddHandler(PointerReleasedEvent, ChevronReleased, RoutingStrategies.Tunnel, handledEventsToo: true);
        AddHandler(PointerCaptureLostEvent, ChevronCaptureLost, RoutingStrategies.Direct, handledEventsToo: true);
        PointerExited += (_, e) => ReleaseChevron(e.Pointer);
        ActualThemeVariantChanged += (_, _) => ResetChevron();
        AddHandler(KeyDownEvent, EditableKeyDown, RoutingStrategies.Tunnel);
        AddHandler(TextInputEvent, EditableTextInput, RoutingStrategies.Tunnel);
    }

    public ComboBox(IEnumerable items) : this()
    {
        ArgumentNullException.ThrowIfNull(items);
        ItemsSource = items;
    }

    /// <summary>Optional model-to-label binding for Avalonia's keyboard and editable-text matching.</summary>
    public BindingBase? TextSearchBinding
    {
        get => TextSearch.GetTextBinding(this);
        set => TextSearch.SetTextBinding(this, value);
    }

    /// <summary>Disable popup reveals. Bind to the application's reduced-motion preference.</summary>
    public bool ReduceMotion { get => GetValue(ReduceMotionProperty); set => SetValue(ReduceMotionProperty, value); }

    /// <summary>Place this picker under an accessible label without replacing its native template.</summary>
    public ComboBoxField WithHeader(object header) => new(this) { Header = header };

    protected override Type StyleKeyOverride => typeof(NativeComboBox);

    protected override Control CreateContainerForItemOverride(object? item, int index, object? recycleKey) => new ComboBoxItem();

    protected override void PrepareContainerForItemOverride(Control container, object? item, int index)
    {
        base.PrepareContainerForItemOverride(container, item, index);
        if (container is ComboBoxItem option)
        {
            option.SetEditableOwner(IsEditable);
            option.SetGeneratedTypography(!ReferenceEquals(container, item));
            option.IsEditableHighlighted = IsEditable && IsDropDownOpen && index == _editableHighlight;
        }
    }

    protected override void ClearContainerForItemOverride(Control container)
    {
        if (container is ComboBoxItem option) option.SetGeneratedTypography(false);
        base.ClearContainerForItemOverride(container);
    }

    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        ReleaseEditableFilter();
        ResetChevron();
        _chevronPart = null;
        StopPopupReveal();
        if (_editor is { } previousEditor) previousEditor.PropertyChanged -= EditableEditorPropertyChanged;
        base.OnApplyTemplate(e);
        _editablePopupCustomized = false;
        _editableUnderline = null;
        _editor = e.NameScope.Find<NativeTextBox>("PART_EditableTextBox");
        if (_editor is { } editor)
        {
            editor.PropertyChanged += EditableEditorPropertyChanged;
            ComboPalette.Bind(editor, NativeTextBox.SelectionBrushProperty,
                EditableSelectionBackgroundResourceKey, ComboPalette.Role.EditableSelectionBackground);
            ComboPalette.Bind(editor, NativeTextBox.SelectionForegroundBrushProperty,
                EditableSelectionForegroundResourceKey, ComboPalette.Role.EditableSelectionForeground);
        }
        _fieldGrid = null;

        if (e.NameScope.Find<PathIcon>("DropDownGlyph") is { } icon)
        {
            _chevronPart = icon;
            icon.SetCurrentValue(WidthProperty, 12d);
            icon.SetCurrentValue(HeightProperty, 12d);
            icon.SetCurrentValue(MarginProperty, new Thickness(0, 0, 14, 0));
            icon.SetCurrentValue(TemplateProperty, ChevronTemplate);
            if (icon.GetVisualParent() is Grid { ColumnDefinitions.Count: > 1 } field)
            {
                _fieldGrid = field;
                _defaultArrowWidth = field.ColumnDefinitions[1].Width;
            }
        }

        // The native virtualizing panel has no inter-item spacing property.
        // The rows carry 2 DIP above and below; subtract 2 DIP at each popup edge.
        _appearancePopup = e.NameScope.Find<Popup>("PART_Popup");
        _popupSurface = e.NameScope.Find<Border>("PopupBorder");

        if (_popupSurface is { } surface)
        {
            surface.SetCurrentValue(Border.PaddingProperty, new Thickness(5, 3, 5, 3));
            surface.SetCurrentValue(Border.CornerRadiusProperty, new CornerRadius(8));
            ComboPalette.Bind(surface, Border.BackgroundProperty, PopupBackgroundResourceKey, ComboPalette.Role.Popup);
            ComboPalette.Bind(surface, Border.BorderBrushProperty, "AwAComboPopupBorder", ComboPalette.Role.PopupBorder);
        }
        if (e.NameScope.Find<ItemsPresenter>("PART_ItemsPresenter") is { } items)
            items.SetCurrentValue(MarginProperty, new Thickness(0));
        ConfigureEditableAppearance();
        UpdateFilterAvailability();
        SetAwAPopupOffset();
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        if (change.Property == IsDropDownOpenProperty)
        {
            if (IsEditable) RememberEditableSelection();
            if (!IsDropDownOpen) StopPopupReveal();
        }
        if (_filterSelectionTextGuard != 0 && change.Property == TextProperty) return;
        if (HasEditableFilter && change.Property == SelectedItemProperty)
        {
            // Explicit source-index selection must not be redirected by native exact label matching.
            _filterSelectionTextGuard++;
            try { base.OnPropertyChanged(change); }
            finally { _filterSelectionTextGuard--; }
        }
        else base.OnPropertyChanged(change);
        if (change.Property == IsEditableProperty || change.Property == ItemFilterProperty ||
            change.Property == IsItemEnabledProperty || change.Property == ItemsPanelProperty ||
            change.Property == ThemeProperty || change.Property == TemplateProperty)
            UpdateFilterAvailability();
        if (change.Property == IsEditableProperty || change.Property == ThemeProperty ||
            (change.Property == ReduceMotionProperty && ReduceMotion) ||
            (change.Property == IsEffectivelyEnabledProperty && !IsEffectivelyEnabled) ||
            (change.Property == IsVisibleProperty && !IsVisible))
            ResetChevron();
        if ((change.Property == ReduceMotionProperty && ReduceMotion) || change.Property == IsEditableProperty)
            StopPopupReveal();
        if (change.Property == IsEditableProperty)
        {
            ConfigureEditableAppearance();
            ((IResourceHost)this).NotifyHostedResourcesChanged(ResourcesChangedEventArgs.Create());
            if (_popupSurface is { } surface)
                foreach (var part in surface.GetVisualDescendants())
                    if (part is ComboBoxItem option) option.SetEditableOwner(IsEditable);
        }
        if (change.Property == IsKeyboardFocusWithinProperty || change.Property == IsEffectivelyEnabledProperty)
            UpdateEditableUnderline();
        if (change.Property == IsDropDownOpenProperty || change.Property == SelectedIndexProperty ||
            change.Property == IsEditableProperty || change.Property == BoundsProperty ||
            change.Property == ItemCountProperty || (IsEditable && change.Property == MaxDropDownHeightProperty))
            SetAwAPopupOffset();
    }

    private void ChevronPressed(object? sender, PointerPressedEventArgs e)
    {
        if (e.Handled || !e.Pointer.IsPrimary || _chevronPointer is not null ||
            e.Properties.PointerUpdateKind != PointerUpdateKind.LeftButtonPressed ||
            e.Source is not Visual source || !IsChevronTrigger(source) || IsEditable || ReduceMotion ||
            !IsEffectivelyEnabled || SystemDisablesChevronMotion() ||
            TopLevel.GetTopLevel(this) is not { } root || _chevronPart is not { } part)
            return;

        var position = e.GetPosition(_fieldGrid ?? (Visual)this);
        var bounds = (_fieldGrid?.Bounds ?? Bounds).Size;
        if (!new Rect(bounds).Contains(position)) return;

        if (_movingChevron is null)
        {
            _movingChevron = part.FindDescendantOfType<SmallChevron>();
            if (_movingChevron is null) return;
            _movingChevron.DetachedFromVisualTree += OnMovingChevronDetached;
        }

        _chevronPointer = e.Pointer;
        // If a prior release was queued during this down sweep, a new press cancels that release.
        if (_chevronPhase != ChevronPhase.Down)
        {
            _chevronPhase = ChevronPhase.Down;
            _chevronStart = null;
            _movingChevron.VerticalOffset = 0;
        }
        QueueChevronFrame(root);
    }

    private bool IsChevronTrigger(Visual source)
    {
        if (ReferenceEquals(source, this)) return true;
        for (Visual? current = source; current is not null; current = current.GetVisualParent())
        {
            if (ReferenceEquals(current, _fieldGrid) && _fieldGrid is not null)
                return true;
            if (current is Popup or Button || current is InputElement { Focusable: true })
                return false;
        }
        return false;
    }

    private void ChevronReleased(object? sender, PointerReleasedEventArgs e)
    {
        if (e.InitialPressMouseButton is MouseButton.Left or MouseButton.None)
            ReleaseChevron(e.Pointer);
    }

    private void ChevronCaptureLost(object? sender, PointerCaptureLostEventArgs e)
    {
        // Implicit/platform capture transitions within this same face are not a cancellation.
        if (e.Pointer.Captured is not Visual captured || !IsChevronTrigger(captured))
            ReleaseChevron(e.Pointer);
    }

    private void ReleaseChevron(IPointer pointer)
    {
        if (!ReferenceEquals(pointer, _chevronPointer)) return;
        _chevronPointer = null;
        if (_chevronPhase != ChevronPhase.Held) return;
        _chevronPhase = ChevronPhase.Up;
        _chevronStart = null;
        if (TopLevel.GetTopLevel(this) is { } root) QueueChevronFrame(root);
        else ResetChevron();
    }

    private void QueueChevronFrame(TopLevel root)
    {
        if (_chevronFrameQueued) return;
        _chevronFrameQueued = true;
        _requestChevronFrame(root, _onChevronFrame);
    }

    private void OnChevronFrame(TimeSpan now)
    {
        _chevronFrameQueued = false;
        if (AdvanceChevronMotion(now) && TopLevel.GetTopLevel(this) is { } root)
            QueueChevronFrame(root);
    }

    private bool AdvanceChevronMotion(TimeSpan now)
    {
        if (_movingChevron is not { } glyph || _chevronPhase is ChevronPhase.Idle or ChevronPhase.Held)
            return false;
        if (!glyph.IsAttachedToVisualTree() || IsEditable || ReduceMotion || !IsEffectivelyEnabled)
        {
            ResetChevron();
            return false;
        }

        _chevronStart ??= now;
        if (_chevronPhase == ChevronPhase.Down)
        {
            var elapsed = (now - _chevronStart.Value).TotalMilliseconds;
            if (elapsed < 150)
            {
                glyph.VerticalOffset = SampleChevron(ChevronDown, elapsed / 150);
                return true;
            }
            glyph.VerticalOffset = ChevronDown[^1];
            if (_chevronPointer is not null)
            {
                _chevronPhase = ChevronPhase.Held;
                _chevronStart = null;
                return false;
            }
            // A quick release queues the up marker after the down endpoint, never jumping straight from a mid-press pose.
            _chevronPhase = ChevronPhase.Up;
            _chevronStart = now;
            return true;
        }

        var terminal = (now - _chevronStart.Value).TotalMilliseconds;
        if (terminal >= 300)
        {
            ResetChevron();
            return false;
        }
        glyph.VerticalOffset = SampleChevron(ChevronUp, terminal / 300);
        return true;
    }

    private static double SampleChevron(double[] frames, double progress)
    {
        var frame = Math.Clamp(progress, 0, 1) * (frames.Length - 1);
        var first = Math.Min((int)frame, frames.Length - 2);
        return frames[first] + (frames[first + 1] - frames[first]) * (frame - first);
    }

    private void OnMovingChevronDetached(object? sender, VisualTreeAttachmentEventArgs e) => ResetChevron();

    private void ResetChevron()
    {
        _chevronPointer = null;
        _chevronPhase = ChevronPhase.Idle;
        _chevronStart = null;
        if (_movingChevron is not { } glyph) return;
        _movingChevron = null;
        glyph.DetachedFromVisualTree -= OnMovingChevronDetached;
        glyph.VerticalOffset = 0;
        // A pending compositor callback will clear its own flag and become a no-op.
    }

    private static bool SystemDisablesChevronMotion() => OperatingSystem.IsWindows() &&
        SystemParametersInfo(0x1042, 0, out bool animation, 0) && !animation;

    [DllImport("user32.dll", EntryPoint = "SystemParametersInfoW", ExactSpelling = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool SystemParametersInfo(uint action, uint value, [MarshalAs(UnmanagedType.Bool)] out bool result, uint flags);

    private void SetAwAPopupOffset()
    {
        if (_appearancePopup is not { } popup) return;
        // For a small fully visible list, the selected row sits over the trigger.
        // Large/virtualized lists retain native placement until their measured scroll offset is available.
        if (IsEditable)
        {
            SetEditablePopupPosition(popup);
            return;
        }
        RestoreNativePopupPosition(popup);
        if (ItemCount is < 1 or > 7)
        {
            popup.SetCurrentValue(Popup.VerticalOffsetProperty, 0d);
            return;
        }
        int page = SelectedIndex >= 0 ? SelectedIndex : ItemCount / 2;
        double face = Math.Max(32, Bounds.Height);
        popup.SetCurrentValue(Popup.VerticalOffsetProperty, -(face / 2 + 6 + 16.5 + page * 37));
    }

    private void ConfigureEditableAppearance()
    {
        if (_popupSurface is { } popupSurface)
            popupSurface.SetCurrentValue(Border.PaddingProperty, IsEditable ? new Thickness(4, 3) : new Thickness(5, 3));
        if (IsEditable)
        {
            _editableMaximum ??= SetValue(MaxDropDownHeightProperty, 640d, BindingPriority.StyleTrigger);
            if (_editor is { } editor)
            {
                editor.SetCurrentValue(MinHeightProperty, 30d);
                editor.SetCurrentValue(PaddingProperty, new Thickness(11, 5, 0, 5));
            }
            if (_fieldGrid is { ColumnDefinitions.Count: > 1 } field)
            {
                field.ColumnDefinitions[1].Width = new GridLength(38);
                if (_editableUnderline is null)
                {
                    var underline = new Border
                    {
                        Name = "PART_AwAEditableUnderline",
                        Height = 2,
                        Margin = new Thickness(1, 0, 1, 0),
                        CornerRadius = new CornerRadius(0, 0, 2, 2),
                        VerticalAlignment = VerticalAlignment.Bottom,
                        IsHitTestVisible = false,
                    };
                    ComboPalette.Bind(underline, Border.BackgroundProperty, EditableAccentResourceKey, ComboPalette.Role.Accent);
                    Grid.SetColumnSpan(underline, 2);
                    field.Children.Add(underline);
                    _editableUnderline = underline;
                }
            }
        }
        else
        {
            _editableMaximum?.Dispose();
            _editableMaximum = null;
            if (_fieldGrid is { ColumnDefinitions.Count: > 1 } field)
                field.ColumnDefinitions[1].Width = _defaultArrowWidth;
            UpdateEditableHighlight(-1, false);
        }
        UpdateEditableUnderline();
    }

    private void EditableEditorPropertyChanged(object? sender, AvaloniaPropertyChangedEventArgs change)
    {
        if (change.Property == IsFocusedProperty || change.Property == NativeTextBox.IsReadOnlyProperty)
            UpdateEditableUnderline();
        FilterEditorChanged(change);
    }

    private void UpdateEditableUnderline()
    {
        if (_editableUnderline is { } underline)
            underline.IsVisible = IsEditable && IsEffectivelyEnabled && _editor is { IsFocused: true, IsReadOnly: false };
    }

    private void LayoutPopup(object? sender, EventArgs e)
    {
        if (!IsDropDownOpen) return;
        if (IsEditable) SetAwAPopupOffset();
        UpdatePopupRevealGeometry();
    }

    private void SetEditablePopupPosition(Popup popup)
    {
        if (TopLevel.GetTopLevel(this) is not { } root ||
            (popup.PlacementTarget ?? this).TranslatePoint(default, root) is not { } position ||
            Bounds.Width <= 2 || root.ClientSize.Width <= 8 || root.ClientSize.Height <= 8)
            return;

        if (!_editablePopupCustomized)
        {
            _originalPlacement = popup.Placement;
            _originalOverlay = popup.ShouldUseOverlayLayer;
            _originalFocusCapture = popup.TakesFocusFromNativeControl;
            _editablePopupCustomized = true;
        }

        // Same edge-selection rule as AwA PositionEditablePopup. Native rows have a
        // 33 DIP plate and 4 DIP pitch gap; rows may be virtualized when opening.
        var viewport = root.ClientSize;
        double roomBelow = Math.Max(0, viewport.Height - position.Y - Bounds.Height - 4);
        double roomAbove = Math.Max(0, position.Y - 4);
        double limit = double.IsFinite(MaxDropDownHeight) && MaxDropDownHeight > 0 ? MaxDropDownHeight : 640;
        double wanted = Math.Min(limit, EditablePopupCount * 37d + 8);
        bool below = wanted <= roomBelow || roomBelow >= roomAbove;
        double cap = Math.Min(limit, below ? roomBelow : roomAbove);
        double width = Math.Min(Bounds.Width - 2, viewport.Width - 8);
        if (cap <= 0 || width <= 0) return;

        popup.SetCurrentValue(Popup.ShouldUseOverlayLayerProperty, true);
        popup.SetCurrentValue(Popup.TakesFocusFromNativeControlProperty, false);
        popup.SetCurrentValue(Popup.PlacementProperty,
            below ? PlacementMode.BottomEdgeAlignedLeft : PlacementMode.TopEdgeAlignedLeft);
        popup.SetCurrentValue(Popup.HorizontalOffsetProperty,
            Math.Clamp(position.X + 1, 0, viewport.Width - width) - position.X);
        popup.SetCurrentValue(Popup.VerticalOffsetProperty, 0d);
        popup.SetCurrentValue(WidthProperty, width);
        popup.SetCurrentValue(MinWidthProperty, width);
        popup.SetCurrentValue(MaxHeightProperty, cap);
    }

    private void RestoreNativePopupPosition(Popup popup)
    {
        if (!_editablePopupCustomized) return;
        _editablePopupCustomized = false;
        popup.SetCurrentValue(Popup.ShouldUseOverlayLayerProperty, _originalOverlay);
        popup.SetCurrentValue(Popup.TakesFocusFromNativeControlProperty, _originalFocusCapture);
        popup.SetCurrentValue(Popup.PlacementProperty, _originalPlacement);
        popup.SetCurrentValue(Popup.HorizontalOffsetProperty, 0d);
        popup.SetCurrentValue(WidthProperty, double.NaN);
        popup.SetCurrentValue(MinWidthProperty, Math.Max(0, Bounds.Width));
        popup.SetCurrentValue(MaxHeightProperty, MaxDropDownHeight);
    }

    private void OnPopupDropDownOpened()
    {
        if (IsEditable)
        {
            SetAwAPopupOffset();
            if (HasEditableFilter)
            {
                if (!_filterEditing) RefreshEditableFilter(false);
                if (_filterMatches.Length == 0) SetCurrentValue(IsDropDownOpenProperty, false);
            }
            else if (_editableHighlight < 0) UpdateEditableHighlight(FindEditableOption(-1, 1), false);
            ApplyEditableSelection();
        }
        BeginPopupReveal();
    }

    private void OnPopupDropDownClosed()
    {
        StopPopupReveal();
        if (!IsEditable) return;
        UpdateEditableHighlight(-1, false);
        ApplyEditableSelection();
        _editableSelection = null;
        FilterPopupClosed();
    }

    private void BeginPopupReveal()
    {
        StopPopupReveal();
        if (ReduceMotion || !IsDropDownOpen || EditablePopupCount == 0 || _popupSurface is not { Clip: null } surface ||
            TopLevel.GetTopLevel(this) is not { } root) return;

        _popupRevealClip = new PopupRevealClipSource();
        _popupRevealSurface = surface;
        surface.PropertyChanged += PopupRevealSurfacePropertyChanged;
        _popupRevealIsEditable = IsEditable;
        _popupRevealProgress = 0;
        UpdatePopupRevealGeometry();
        // Animation priority is temporary and does not replace the control's clip binding.
        _popupRevealLease = surface.Bind(ClipProperty, _popupRevealClip, BindingPriority.Animation);
        QueuePopupRevealFrame(root);
    }

    private void QueuePopupRevealFrame(TopLevel root)
    {
        // Avalonia dispatches these through the shared MediaContext. A queued frame
        // can be reused for a new open; a close with no reopen is a cheap no-op.
        if (_popupRevealFrameQueued) return;
        _popupRevealFrameQueued = true;
        root.RequestAnimationFrame(_advancePopupReveal);
    }

    private void AdvancePopupReveal(TimeSpan now)
    {
        _popupRevealFrameQueued = false;
        if (_popupRevealSurface is not { } surface) return;
        if (ReduceMotion || IsEditable != _popupRevealIsEditable || !IsDropDownOpen ||
            TopLevel.GetTopLevel(this) is not { } root)
        {
            StopPopupReveal();
            return;
        }

        // Start the deadline even when a constrained surface has not measured yet.
        _popupRevealStart ??= now;
        double duration = _popupRevealIsEditable ? EditableRevealDurationMs : SelectionRevealDurationMs;
        _popupRevealProgress = Math.Clamp((now - _popupRevealStart.Value).TotalMilliseconds / duration, 0, 1);
        if (_popupRevealProgress >= 1)
        {
            StopPopupReveal();
            return;
        }

        if (surface.Bounds.Width > 0 && surface.Bounds.Height > 0)
            UpdatePopupRevealGeometry();
        QueuePopupRevealFrame(root);
    }

    private void PopupRevealSurfacePropertyChanged(object? sender, AvaloniaPropertyChangedEventArgs change)
    {
        if (change.Property == BoundsProperty) UpdatePopupRevealGeometry();
    }

    private void UpdatePopupRevealGeometry()
    {
        if (_popupRevealSurface is not { } surface || _popupRevealClip is not { } clip) return;

        var size = surface.Bounds.Size;
        double top, bottom;
        if (_popupRevealIsEditable)
        {
            double inset = SampleReveal(EditableRevealKeyframes, _popupRevealProgress) * size.Height;
            bool opensAbove = _appearancePopup?.Placement == PlacementMode.TopEdgeAlignedLeft;
            top = opensAbove ? inset : 0;
            bottom = opensAbove ? 0 : inset;
        }
        else
        {
            (top, bottom) = GetSplitRevealInsets(size.Height, GetSelectionRevealCenter(surface));
        }
        var reveal = new Rect(0, top, size.Width, Math.Max(0, size.Height - top - bottom));
        clip.SetRectangle(reveal);
    }

    private double GetSelectionRevealCenter(Border surface)
    {
        var triggerCenter = new Point(Bounds.Width / 2, Bounds.Height / 2);
        if (surface.Bounds.Height <= 0) return 0;

        // Avalonia's overlay host gets a size first, then applies its Canvas
        // position from BeginInvokeOnRender. Its temporary origin is not the
        // popup origin and would expose the wrong edge on the initial frame.
        if (surface.FindAncestorOfType<OverlayPopupHost>() is { } overlay)
        {
            double left = Canvas.GetLeft(overlay), top = Canvas.GetTop(overlay);
            if (!double.IsFinite(left) || !double.IsFinite(top) ||
                Math.Abs(overlay.Bounds.X - left) > 1 || Math.Abs(overlay.Bounds.Y - top) > 1)
                return GetPendingSelectionRevealCenter(surface);
        }

        // Non-editable Popup may have its own native window. Keep the reveal at the
        // actual trigger after native edge constraints rather than moving the popup.
        if (this.TranslatePoint(triggerCenter, surface) is { } sharedRoot)
            return sharedRoot.Y;
        if (TopLevel.GetTopLevel(this) is not null && TopLevel.GetTopLevel(surface) is not null)
            return surface.PointToClient(this.PointToScreen(triggerCenter)).Y;

        return GetPendingSelectionRevealCenter(surface);
    }

    private double GetPendingSelectionRevealCenter(Border surface)
    {
        int row = SelectedIndex >= 0 ? SelectedIndex : ItemCount / 2;
        if (ContainerFromIndex(row) is Control item && item.IsArrangeValid &&
            item.TranslatePoint(new Point(0, item.Bounds.Height / 2), surface) is { } center)
            return center.Y;

        return ItemCount <= 7 ? 6 + 16.5 + row * 37 : surface.Bounds.Height / 2;
    }

    private (double Top, double Bottom) GetSplitRevealInsets(double height, double center)
    {
        center = double.IsFinite(center) ? Math.Clamp(center, 0, height) : height / 2;
        double half = Math.Max(height * .25, Math.Abs(center - height / 2));
        double top = Math.Max(0, center - half);
        double bottom = Math.Max(0, height - center - half);
        double nearFactor = Math.Max(0, 1 - _popupRevealProgress / SplitNearEdgeCleared);
        double farFactor = SampleReveal(SelectionRevealKeyframes, _popupRevealProgress);
        return center > height / 2
            ? (top * farFactor, bottom * nearFactor)
            : (top * nearFactor, bottom * farFactor);
    }

    private static double SampleReveal((double Progress, double Inset)[] frames, double progress)
    {
        for (int i = 1; i < frames.Length; i++)
        {
            var (rightTime, rightInset) = frames[i];
            if (progress > rightTime) continue;
            var (leftTime, leftInset) = frames[i - 1];
            return leftInset + (rightInset - leftInset) * ((progress - leftTime) / (rightTime - leftTime));
        }
        return 0;
    }

    private void StopPopupReveal()
    {
        if (_popupRevealSurface is { } surface) surface.PropertyChanged -= PopupRevealSurfacePropertyChanged;
        _popupRevealSurface = null;
        _popupRevealStart = null;
        _popupRevealLease?.Dispose();
        _popupRevealLease = null;
        _popupRevealClip = null;
    }

    private sealed class PopupRevealClipSource : IObservable<Geometry?>
    {
        private RectangleGeometry? _geometry;
        private event Action<Geometry?>? GeometryChanged;

        public void SetRectangle(Rect bounds)
        {
            if (_geometry is { } previous && previous.Rect == bounds) return;

            // The compositor observes fresh Clip resources. Mutating Rect on
            // the attached Geometry left native popup captures at the first
            // inset until the temporary Clip was removed at completion.
            _geometry = new RectangleGeometry(bounds);
            GeometryChanged?.Invoke(_geometry);
        }

        public IDisposable Subscribe(IObserver<Geometry?> observer)
        {
            GeometryChanged += observer.OnNext;
            observer.OnNext(_geometry);
            return new Subscription(this, observer.OnNext);
        }

        private sealed class Subscription(PopupRevealClipSource source, Action<Geometry?> callback) : IDisposable
        {
            public void Dispose() => source.GeometryChanged -= callback;
        }
    }

    private void RememberEditableSelection()
    {
        _editableSelection = _editor is { IsFocused: true } editor
            ? (editor.Text, editor.SelectionStart, editor.SelectionEnd, editor.CaretIndex) : null;
    }

    private void ApplyEditableSelection()
    {
        if (_editableSelection is not { } snapshot || _editor is not { IsFocused: true } editor ||
            snapshot.Text != editor.Text) return;
        editor.SetCurrentValue(NativeTextBox.CaretIndexProperty, snapshot.Caret);
        editor.SetCurrentValue(NativeTextBox.SelectionStartProperty, snapshot.Start);
        editor.SetCurrentValue(NativeTextBox.SelectionEndProperty, snapshot.End);
    }

    private void MoveEditableCaretToEnd()
    {
        if (_editor is not { IsFocused: true } editor) return;
        int length = editor.Text?.Length ?? 0;
        editor.SetCurrentValue(NativeTextBox.CaretIndexProperty, length);
        editor.SetCurrentValue(NativeTextBox.SelectionStartProperty, length);
        editor.SetCurrentValue(NativeTextBox.SelectionEndProperty, length);
    }

    public override bool UpdateSelectionFromEvent(Control container, RoutedEventArgs eventArgs)
    {
        if (!IsEditable) return base.UpdateSelectionFromEvent(container, eventArgs);
        if (!HasEditableFilter)
        {
            var selected = base.UpdateSelectionFromEvent(container, eventArgs);
            if (selected) MoveEditableCaretToEnd();
            return selected;
        }
        int index = IndexFromContainer(container);
        if ((uint)index >= (uint)ItemCount || Array.BinarySearch(_filterMatches, index) < 0 || !FilterAccepts(Items[index])) return false;
        _filterSettling = true;
        try
        {
            bool selected = base.UpdateSelectionFromEvent(container, eventArgs);
            if (selected) ResetFilteredDraft(false);
            return selected;
        }
        finally { _filterSettling = false; }
    }

    private bool CanHandleEditorInput => IsEditable && IsEffectivelyEnabled &&
        _editor is { IsFocused: true, IsReadOnly: false };

    private void EditableKeyDown(object? sender, KeyEventArgs e)
    {
        if (e.Handled || !CanHandleEditorInput || HandleFilteredKey(e)) return;
        if ((e.Key == Key.F4 && e.KeyModifiers == KeyModifiers.None) ||
            (e.KeyModifiers == KeyModifiers.Alt && e.Key is Key.Down or Key.Up))
        {
            SetCurrentValue(IsDropDownOpenProperty, !IsDropDownOpen);
            e.Handled = true;
            return;
        }
        if (e.KeyModifiers != KeyModifiers.None) return;
        if (e.Key is Key.Delete or Key.Back)
        {
            QueueEditableInput();
            return;
        }

        if (e.Key == Key.Tab && IsDropDownOpen)
            SetCurrentValue(IsDropDownOpenProperty, false);
        else if (e.Key == Key.Escape && IsDropDownOpen)
        {
            SetCurrentValue(IsDropDownOpenProperty, false);
            e.Handled = true;
        }
        else if (e.Key == Key.Enter && IsDropDownOpen && IsEditableOptionEnabled(_editableHighlight))
        {
            SelectedIndex = _editableHighlight;
            SetCurrentValue(IsDropDownOpenProperty, false);
            MoveEditableCaretToEnd();
            e.Handled = true;
        }
        else if (e.Key is Key.Down or Key.Up or Key.PageDown or Key.PageUp)
        {
            if (!IsDropDownOpen)
            {
                // An editable WinUI combo opens in either arrow direction without moving selection.
                if (ItemCount > 0 && e.Key is Key.Up or Key.Down or Key.PageDown)
                    SetCurrentValue(IsDropDownOpenProperty, true);
            }
            else
            {
                var step = e.Key is Key.Down or Key.PageDown ? 1 : -1;
                var jumps = e.Key is Key.PageDown or Key.PageUp ? 5 : 1;
                var index = _editableHighlight;
                for (int i = 0; i < jumps; i++) index = FindEditableOption(index, step);
                UpdateEditableHighlight(index, true);
            }
            e.Handled = true;
        }
    }

    private void EditableTextInput(object? sender, TextInputEventArgs e)
    {
        if (!HasEditableFilter && !e.Handled && CanHandleEditorInput) QueueEditableInput();
    }

    private void QueueEditableInput()
    {
        var editor = _editor;
        var before = editor?.Text;
        int version = ++_editVersion;
        Dispatcher.UIThread.Post(() =>
        {
            if (version != _editVersion || editor is null || editor != _editor || !CanHandleEditorInput ||
                string.Equals(before, editor.Text, StringComparison.Ordinal)) return;
            SetCurrentValue(IsDropDownOpenProperty, ItemCount > 0 && !string.IsNullOrEmpty(editor.Text));
            if (IsDropDownOpen) UpdateEditableHighlight(FindEditableOption(-1, 1), true);
        });
    }

    private int FindEditableOption(int from, int step)
    {
        if (ItemCount == 0) return -1;
        var index = from;
        for (int i = 0; i < ItemCount; i++)
        {
            index = (index + step + ItemCount) % ItemCount;
            if (IsEditableOptionEnabled(index)) return index;
        }
        return -1;
    }

    private bool IsEditableOptionEnabled(int index) => index >= 0 && index < ItemCount &&
        Items[index] is not NativeComboBoxItem { IsEnabled: false } &&
        ContainerFromIndex(index) is not NativeComboBoxItem { IsEffectivelyEnabled: false };

    private void UpdateEditableHighlight(int index, bool scroll)
    {
        if (_editableHighlight >= 0 && ContainerFromIndex(_editableHighlight) is ComboBoxItem previous)
            previous.IsEditableHighlighted = false;
        _editableHighlight = index;
        if (index < 0) return;
        if (ContainerFromIndex(index) is ComboBoxItem option) option.IsEditableHighlighted = true;
        if (scroll) ScrollIntoView(index);
    }

    private sealed class SmallChevron : Control
    {
        public static readonly StyledProperty<IBrush?> FillProperty =
            AvaloniaProperty.Register<SmallChevron, IBrush?>("Fill");

        // Exact small-chevron outline from the AwA ComboBox mask; its coordinate frame is -6..6.
        private static readonly Geometry Outline = Geometry.Parse(
            "M -3.8540001 -2.1040001 C -3.6589999 -2.299 -3.3410001 -2.299 -3.1459999 -2.1040001 " +
            "L 0 1.043 L 3.1459999 -2.1040001 C 3.3410001 -2.299 3.6589999 -2.299 3.8540001 -2.1040001 " +
            "C 4.0489998 -1.909 4.0489998 -1.591 3.8540001 -1.396 L 0.354 2.1040001 " +
            "C 0.159 2.299 -0.159 2.299 -0.354 2.1040001 L -3.8540001 -1.396 " +
            "C -4.0489998 -1.591 -4.0489998 -1.909 -3.8540001 -2.1040001 Z");

        private static readonly StyledProperty<double> VerticalOffsetProperty =
            AvaloniaProperty.Register<SmallChevron, double>(nameof(VerticalOffset));

        public double VerticalOffset { get => GetValue(VerticalOffsetProperty); set => SetValue(VerticalOffsetProperty, value); }

        static SmallChevron() => AffectsRender<SmallChevron>(FillProperty, VerticalOffsetProperty);

        public override void Render(DrawingContext context)
        {
            base.Render(context);
            using var translation = context.PushTransform(Matrix.CreateTranslation(Bounds.Width / 2, Bounds.Height / 2 + VerticalOffset));
            context.DrawGeometry(GetValue(FillProperty), null, Outline);
        }
    }
}

/// <summary>A native option container, with a rounded plate and a 3-by-16 DIP selected indicator.</summary>
public sealed class ComboBoxItem : NativeComboBoxItem
{
    internal static readonly StyledProperty<bool> IsEditableHighlightedProperty =
        AvaloniaProperty.Register<ComboBoxItem, bool>(nameof(IsEditableHighlighted));

    private IDisposable? _editableFocus;
    private static readonly TranslateTransform DarkLabelBaseline = new(0, .5);
    private bool _editableOwner, _generatedTypography;
    private ContentPresenter? _labelPresenter;
    private TextBlock? _styledLabel;
    private IDisposable? _labelOffset;
    private bool _labelRenderingModeChanged;
    internal bool IsEditableHighlighted
    {
        get => GetValue(IsEditableHighlightedProperty);
        set => SetCurrentValue(IsEditableHighlightedProperty, value);
    }

    internal void SetGeneratedTypography(bool generated)
    {
        _generatedTypography = generated;
        RefreshPlainLabel();
    }

    internal void SetEditableOwner(bool editable)
    {
        _editableOwner = editable;
        if (editable)
            _editableFocus ??= SetValue(FocusableProperty, false, BindingPriority.StyleTrigger);
        else
        {
            _editableFocus?.Dispose();
            _editableFocus = null;
            IsEditableHighlighted = false;
        }
        RefreshPlainLabel();
    }

    private static readonly FuncControlTemplate<ComboBoxItem> OptionTemplate = new((_, scope) =>
    {
        // Keep the standard presenter name and all standard property bindings. The stock
        // Fluent theme can continue to drive hover, press, selection and disabled states.
        var presenter = new ContentPresenter { Name = "PART_ContentPresenter" };
        presenter.Bind(ContentPresenter.ForegroundProperty, Source(ForegroundProperty));
        presenter.Bind(ContentPresenter.BackgroundProperty, Source(BackgroundProperty));
        presenter.Bind(ContentPresenter.BorderBrushProperty, Source(BorderBrushProperty));
        presenter.Bind(ContentPresenter.BorderThicknessProperty, Source(BorderThicknessProperty));
        presenter.Bind(ContentPresenter.CornerRadiusProperty, Source(CornerRadiusProperty));
        presenter.Bind(ContentPresenter.ContentTemplateProperty, Source(ContentTemplateProperty));
        presenter.Bind(ContentPresenter.ContentProperty, Source(ContentProperty));
        presenter.Bind(ContentPresenter.HorizontalContentAlignmentProperty, Source(HorizontalContentAlignmentProperty));
        presenter.Bind(ContentPresenter.VerticalContentAlignmentProperty, Source(VerticalContentAlignmentProperty));
        presenter.Bind(ContentPresenter.PaddingProperty, Source(PaddingProperty));
        scope.Register("PART_ContentPresenter", presenter);

        var pill = new Border
        {
            Name = "PART_SelectionPill",
            Width = 3,
            Height = 16,
            CornerRadius = new CornerRadius(2),
            Margin = new Thickness(1, 0, 0, 0),
            HorizontalAlignment = HorizontalAlignment.Left,
            VerticalAlignment = VerticalAlignment.Center,
            IsHitTestVisible = false,
        };
        ComboPalette.Bind(pill, Border.BackgroundProperty, ComboBox.SelectionIndicatorResourceKey, ComboPalette.Role.Indicator);
        pill.Bind(IsVisibleProperty, Source(IsSelectedProperty));
        scope.Register("PART_SelectionPill", pill);

        var highlight = new Border
        {
            Name = "PART_AwAEditableHighlight",
            CornerRadius = new CornerRadius(4),
            IsHitTestVisible = false,
        };
        ComboPalette.Bind(highlight, Border.BackgroundProperty, "AwAComboEditableHighlightBrush", ComboPalette.Role.EditableHighlight);
        highlight.Bind(IsVisibleProperty, Source(IsEditableHighlightedProperty));
        scope.Register("PART_AwAEditableHighlight", highlight);
        return new Grid { Children = { presenter, highlight, pill } };
    });

    public ComboBoxItem()
    {
        Classes.Add("aw-fluent-combo-box-item");
        // Local property values/bindings still win over this scoped default skin.
        SetValue(TemplateProperty, OptionTemplate, BindingPriority.StyleTrigger);
        SetValue(MinHeightProperty, 33d, BindingPriority.StyleTrigger);
        SetValue(MarginProperty, new Thickness(0, 2), BindingPriority.StyleTrigger);
        SetValue(PaddingProperty, new Thickness(12, 5, 12, 7), BindingPriority.StyleTrigger);
        SetValue(CornerRadiusProperty, new CornerRadius(4), BindingPriority.StyleTrigger);
        SetValue(VerticalContentAlignmentProperty, VerticalAlignment.Center, BindingPriority.StyleTrigger);
        Resources.MergedDictionaries.Add(new ComboPalette.NativeResourceOverrides(this, true));
        ActualThemeVariantChanged += (_, _) => RefreshPlainLabel();
        AttachedToVisualTree += (_, _) => RefreshPlainLabel();
        DetachedFromVisualTree += (_, _) => ClearPlainLabel();
    }

    public ComboBoxItem(object? content) : this() => Content = content;

    protected override Type StyleKeyOverride => typeof(NativeComboBoxItem);

    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        if (_labelPresenter is { } old) old.PropertyChanged -= OnLabelPresenterChanged;
        ClearPlainLabel();
        base.OnApplyTemplate(e);
        _labelPresenter = e.NameScope.Find<ContentPresenter>("PART_ContentPresenter");
        if (_labelPresenter is { } presenter) presenter.PropertyChanged += OnLabelPresenterChanged;
        RefreshPlainLabel();
    }

    private void OnLabelPresenterChanged(object? sender, AvaloniaPropertyChangedEventArgs e)
    {
        if (e.Property == ContentPresenter.ChildProperty || e.Property == ContentPresenter.ContentProperty ||
            e.Property == ContentPresenter.ContentTemplateProperty)
            RefreshPlainLabel();
    }

    private void RefreshPlainLabel()
    {
        var label = _generatedTypography && !_editableOwner && ComboPalette.UsesDarkPlainText(this) &&
            _labelPresenter is { Child: TextBlock text, Content: string value, ContentTemplate: null } presenter &&
            presenter.FindDataTemplate(value) is null ? text : null;
        if (ReferenceEquals(label, _styledLabel)) return;
        ClearPlainLabel();
        if (label is null) return;

        // AwA dark plain labels use color-neutral antialiasing and sit one pixel
        // lower at 200% DPI. Keep plate, pill, focus and custom text untouched.
        _styledLabel = label;
        if (label.RenderTransform is null)
            _labelOffset = label.SetValue(Visual.RenderTransformProperty, DarkLabelBaseline, BindingPriority.Style);
        if (TextOptions.GetTextRenderingMode(label) == TextRenderingMode.Unspecified)
        {
            TextOptions.SetTextRenderingMode(label, TextRenderingMode.Antialias);
            _labelRenderingModeChanged = true;
        }
    }

    private void ClearPlainLabel()
    {
        _labelOffset?.Dispose();
        _labelOffset = null;
        if (_labelRenderingModeChanged && _styledLabel is { } label &&
            TextOptions.GetTextRenderingMode(label) == TextRenderingMode.Antialias)
            TextOptions.SetTextRenderingMode(label, TextRenderingMode.Unspecified);
        _labelRenderingModeChanged = false;
        _styledLabel = null;
    }

    private static TemplateBinding Source(AvaloniaProperty property) => new(property);


}

internal static class ComboPalette
{
    internal enum Role { Popup, PopupBorder, Accent, Indicator, EditableSelectionBackground, EditableSelectionForeground, EditableHighlight }

    private const string NativeRestChevron = "ComboBoxDropDownGlyphForeground";
    private const string FluentRestChevronSource = "SystemControlForegroundBaseMediumHighBrush";
    private static readonly IBrush LightRestChevron = Brush.Parse("#9E000000");
    private static readonly IBrush LightPopup = Brush.Parse("#FFF9F9F9");
    // The AwA default dark capture's acrylic is #2E in the flat area; an
    // Avalonia solid brush does not pretend to reproduce the underlying material.
    private static readonly IBrush DarkPopup = Brush.Parse("#FF2E2E2E");
    private static readonly IBrush DarkField = Brush.Parse("#0FFFFFFF");
    private static readonly IBrush LightPlate = Brush.Parse("#FFF1F1F1");
    private static readonly IBrush LightHoverPlate = Brush.Parse("#FFF3F3F3");
    private static readonly IBrush DarkPlate = Brush.Parse("#FF3A3A3A");
    private static readonly IBrush DarkHoverPlate = Brush.Parse("#FF383838");
    private static readonly IBrush LightAccent = Brush.Parse("#FF0067C0");
    private static readonly IBrush DarkAccent = Brush.Parse("#FF4CC2FF");
    private static readonly IBrush DefaultTextSelection = Brush.Parse("#FF0078D4");
    private static readonly IBrush LightHighlight = Brush.Parse("#09000000");
    private static readonly IBrush DarkHighlight = Brush.Parse("#0FFFFFFF");
    private static readonly Color ReferenceSystemAccent = Color.FromRgb(0, 120, 212);
    private static readonly Color AvaloniaDefaultAccent = Color.FromRgb(0, 120, 215);

    internal static void Bind(Control target, AvaloniaProperty property, string key, Role role) =>
        target.Bind(property, target.GetResourceObservable(key, value => AsBrush(value) ?? Resolve(target, role)));

    private static IBrush? AsBrush(object? value) => value switch
    {
        IBrush brush => brush,
        Color color => new SolidColorBrush(color),
        _ => null,
    };

    private static IBrush? FindBrush(Control control, string key, ThemeVariant? theme) =>
        AsBrush(control.FindResource(theme, key));

    internal static bool UsesDarkPlainText(Control owner) =>
        IsDark(owner.ActualThemeVariant) && !IsHighContrast(owner.ActualThemeVariant, PlatformColors(owner));

    private static bool IsDark(ThemeVariant? theme)
    {
        for (var variant = theme; variant is not null; variant = variant.InheritVariant)
            if (variant == ThemeVariant.Dark) return true;
        return false;
    }

    private static bool UsesInheritedFluentRestChevron(Control control, ThemeVariant theme)
    {
        // Local Resources are checked before this merged provider. Account for styles and inherited
        // raw overrides as well: the stock Fluent key is a StaticResource alias of this exact brush.
        if (((IResourceNode)control.Styles).TryGetResource(NativeRestChevron, theme, out _))
            return false;
        var inherited = ((IStyleHost)control).StylingParent as IResourceHost ?? Application.Current;
        if (inherited is null || !inherited.TryFindResource(NativeRestChevron, theme, out var brush))
            return true;
        if (!ReferenceEquals(brush, inherited.FindResource(theme, FluentRestChevronSource)))
            return false;
        for (IStyleHost? parent = inherited as IStyleHost; parent is not null; parent = parent.StylingParent)
        {
            // An explicit dictionary can intentionally reuse even the same stock brush instance.
            if (parent is StyledElement element && ((IResourceNode)element).HasResources &&
                element.Resources.TryGetResource(NativeRestChevron, theme, out _))
                return false;
            if (parent is Application app && app.Resources.TryGetResource(NativeRestChevron, theme, out _))
                return false;
        }
        return true;
    }

    private static PlatformColorValues? PlatformColors(Control owner) =>
        (owner.GetPlatformSettings() ?? Application.Current?.PlatformSettings)?.GetColorValues();

    private static bool IsHighContrast(ThemeVariant? theme, PlatformColorValues? platform)
    {
        if (platform?.ContrastPreference == ColorContrastPreference.High) return true;
        for (var variant = theme; variant is not null; variant = variant.InheritVariant)
            if (variant.Key is string name && (name.Equals("HighContrast", StringComparison.OrdinalIgnoreCase) ||
                name.Equals("High-Contrast", StringComparison.OrdinalIgnoreCase))) return true;
        return false;
    }

    private static IBrush Resolve(Control owner, Role role)
    {
        var theme = owner.ActualThemeVariant;
        bool dark = IsDark(theme);
        var platform = PlatformColors(owner);
        if (IsHighContrast(theme, platform))
        {
            return role switch
            {
                Role.Popup => ContrastBrush(5, dark, platform),
                Role.PopupBorder or Role.Accent => ContrastBrush(8, dark, platform),
                Role.Indicator or Role.EditableSelectionForeground => ContrastBrush(14, dark, platform),
                Role.EditableSelectionBackground => ContrastBrush(13, dark, platform),
                // Preserve option text (this plate is drawn over the presenter).
                Role.EditableHighlight => ContrastBrush(13, dark, platform, 64),
                _ => Brushes.Transparent,
            };
        }

        return role switch
        {
            Role.Popup => dark ? DarkPopup : LightPopup,
            Role.PopupBorder => FindBrush(owner, "ComboBoxDropDownBorderBrush", theme) ??
                (dark ? Brushes.DimGray : Brushes.LightGray),
            Role.Accent or Role.Indicator => FindBrush(owner, "AccentFillColorDefaultBrush", theme) ??
                Accent(owner, theme, dark, platform, false),
            Role.EditableSelectionBackground => FindBrush(owner, "AccentFillColorSelectedTextBackgroundBrush", theme) ??
                Accent(owner, theme, dark, platform, true),
            Role.EditableSelectionForeground => Brushes.White,
            Role.EditableHighlight => dark ? DarkHighlight : LightHighlight,
            _ => Brushes.Transparent,
        };
    }

    private static IBrush Accent(Control owner, ThemeVariant? theme, bool dark, PlatformColorValues? platform, bool text)
    {
        var primary = FindBrush(owner, "SystemAccentColor", theme) as ISolidColorBrush;
        Color? color = primary?.Color ?? platform?.AccentColor1;
        // Preserve the measured Windows-blue palette. Avalonia's headless
        // fallback is one RGB unit away in blue, but denotes the same default.
        if (color is not { } accent || accent == ReferenceSystemAccent || accent == AvaloniaDefaultAccent)
            return text ? DefaultTextSelection : dark ? DarkAccent : LightAccent;

        if (!text && accent == platform?.AccentColor1 &&
            FindBrush(owner, dark ? "SystemAccentColorLight2" : "SystemAccentColorDark1", theme) is { } shade)
            return shade;
        return primary ?? new SolidColorBrush(accent);
    }

    private static IBrush ContrastBrush(int role, bool dark, PlatformColorValues? platform, byte alpha = 255)
    {
        Color color;
        if (OperatingSystem.IsWindows() && platform?.ContrastPreference == ColorContrastPreference.High)
        {
            uint bgr = GetSysColor(role);
            color = Color.FromRgb((byte)bgr, (byte)(bgr >> 8), (byte)(bgr >> 16));
        }
        else
        {
            color = role switch
            {
                5 => dark ? Colors.Black : Colors.White,
                8 => dark ? Colors.White : Colors.Black,
                13 => dark ? Color.FromRgb(76, 194, 255) : Color.FromRgb(0, 85, 165),
                14 => dark ? Colors.Black : Colors.White,
                17 => dark ? Colors.LightGray : Colors.DimGray,
                _ => Colors.Transparent,
            };
        }
        return new SolidColorBrush(Color.FromArgb(alpha, color.R, color.G, color.B));
    }

    [DllImport("user32.dll", ExactSpelling = true)]
    private static extern uint GetSysColor(int index);

    // Stock selectors still control hover/press/selection; override their
    // resource lookup only on this picker and the options it generates.
    internal sealed class NativeResourceOverrides(Control control, bool option) : ResourceProvider
    {
        public override bool HasResources => true;

        public override bool TryGetResource(object key, ThemeVariant? theme, out object? value)
        {
            value = null;
            if (key is not string name) return false;
            theme ??= control.ActualThemeVariant;
            var platform = PlatformColors(control);
            bool high = IsHighContrast(theme, platform);
            bool dark = IsDark(theme);

            if (option)
            {
                if (name is "ComboBoxItemBackgroundSelected" or "ComboBoxItemBackgroundSelectedPressed" or
                    "ComboBoxItemBackgroundSelectedDisabled" or "ComboBoxItemBackgroundSelectedPointerOver")
                {
                    if (high)
                        value = ContrastBrush(name.EndsWith("Disabled", StringComparison.Ordinal) ? 5 : 13, dark, platform);
                    else if (name.EndsWith("PointerOver", StringComparison.Ordinal))
                        value = FindBrush(control, "AwAComboSelectedItemHoverBackground", theme) ??
                            FindBrush(control, ComboBox.SelectedItemBackgroundResourceKey, theme) ??
                            (dark ? DarkHoverPlate : LightHoverPlate);
                    else
                        value = FindBrush(control, ComboBox.SelectedItemBackgroundResourceKey, theme) ??
                            (dark ? DarkPlate : LightPlate);
                    return true;
                }

                if (high && name.StartsWith("ComboBoxItemForeground", StringComparison.Ordinal))
                {
                    value = ContrastBrush(name.EndsWith("Disabled", StringComparison.Ordinal) ? 17 :
                        name.Contains("Selected", StringComparison.Ordinal) ? 14 : 8, dark, platform);
                    return true;
                }
                return false;
            }

            if (high && (name.StartsWith("ComboBoxBackground", StringComparison.Ordinal) ||
                         name.StartsWith("ComboBoxBorderBrush", StringComparison.Ordinal) ||
                         name.StartsWith("ComboBoxForeground", StringComparison.Ordinal) ||
                         name.StartsWith("ComboBoxPlaceHolderForeground", StringComparison.Ordinal) ||
                         name.StartsWith("ComboBoxDropDownGlyphForeground", StringComparison.Ordinal)))
            {
                bool background = name.StartsWith("ComboBoxBackground", StringComparison.Ordinal) &&
                                  !name.Contains("BorderBrush", StringComparison.Ordinal);
                value = ContrastBrush(background ? 5 :
                    name.EndsWith("Disabled", StringComparison.Ordinal) ? 17 : 8, dark, platform);
                return true;
            }

            if (theme == ThemeVariant.Light && name == NativeRestChevron &&
                control is ComboBox { IsEditable: false } && UsesInheritedFluentRestChevron(control, theme))
            {
                value = FindBrush(control, ComboBox.LightChevronBrushResourceKey, theme) ??
                    FindBrush(control, "TextFillColorSecondaryBrush", theme) ?? LightRestChevron;
                return true;
            }

            if (dark && name == "ComboBoxBackground")
            {
                value = FindBrush(control, "ControlFillColorDefaultBrush", theme) ?? DarkField;
                return true;
            }
            return false;
        }
    }
}

