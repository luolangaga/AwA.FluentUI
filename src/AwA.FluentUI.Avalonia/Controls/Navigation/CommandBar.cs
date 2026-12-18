using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Input;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Collections;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Templates;
using Avalonia.Data;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Threading;
using Avalonia.VisualTree;
using NativeButton = global::Avalonia.Controls.Button;
using NativeToggleButton = global::Avalonia.Controls.Primitives.ToggleButton;

namespace AwA.FluentUI.Avalonia;

public enum CommandBarOverflowButtonVisibility { Auto, Visible, Collapsed }

/// <summary>A bindable command shared by a native toolbar button or overflow menu item.</summary>
public class AppBarButton : StyledElement
{
    public static readonly StyledProperty<string> LabelProperty =
        AvaloniaProperty.Register<AppBarButton, string>(nameof(Label), "");
    public static readonly StyledProperty<string?> IconProperty =
        AvaloniaProperty.Register<AppBarButton, string?>(nameof(Icon));
    public static readonly StyledProperty<ICommand?> CommandProperty =
        AvaloniaProperty.Register<AppBarButton, ICommand?>(nameof(Command));
    public static readonly StyledProperty<object?> CommandParameterProperty =
        AvaloniaProperty.Register<AppBarButton, object?>(nameof(CommandParameter));
    public static readonly StyledProperty<bool> IsEnabledProperty =
        AvaloniaProperty.Register<AppBarButton, bool>(nameof(IsEnabled), true);
    public static readonly StyledProperty<KeyGesture?> InputGestureProperty =
        AvaloniaProperty.Register<AppBarButton, KeyGesture?>(nameof(InputGesture));

    public static readonly StyledProperty<int> DynamicOverflowOrderProperty =
        AvaloniaProperty.Register<AppBarButton, int>(nameof(DynamicOverflowOrder));

    public AppBarButton() { }
    public AppBarButton(string label, string? icon = null) => (Label, Icon) = (label, icon);

    public string Label { get => GetValue(LabelProperty); set => SetValue(LabelProperty, value); }
    /// <summary>Optional text or glyph placed before the command label.</summary>
    public string? Icon { get => GetValue(IconProperty); set => SetValue(IconProperty, value); }
    public ICommand? Command { get => GetValue(CommandProperty); set => SetValue(CommandProperty, value); }
    public object? CommandParameter { get => GetValue(CommandParameterProperty); set => SetValue(CommandParameterProperty, value); }
    public bool IsEnabled { get => GetValue(IsEnabledProperty); set => SetValue(IsEnabledProperty, value); }
    /// <summary>Optional gesture displayed in the overflow menu. Register shortcuts separately.</summary>
    public KeyGesture? InputGesture { get => GetValue(InputGestureProperty); set => SetValue(InputGestureProperty, value); }

    /// <summary>Positive orders move together, smallest group first. Other commands move last, from the trailing end.</summary>
    public int DynamicOverflowOrder { get => GetValue(DynamicOverflowOrderProperty); set => SetValue(DynamicOverflowOrderProperty, value); }

    public event EventHandler? Click;

    public void Invoke()
    {
        var command = Command;
        var parameter = CommandParameter;
        if (this is AppBarSeparator || !IsEnabled || command?.CanExecute(parameter) == false)
            return;
        if (this is AppBarToggleButton toggle)
            toggle.SetCurrentValue(AppBarToggleButton.IsCheckedProperty, !toggle.IsChecked);
        RaiseClick();
        command?.Execute(parameter);
    }

    internal void RaiseClick() => Click?.Invoke(this, EventArgs.Empty);
}

public sealed class AppBarSeparator : AppBarButton;

public sealed class AppBarToggleButton : AppBarButton
{
    public static readonly StyledProperty<bool> IsCheckedProperty =
        AvaloniaProperty.Register<AppBarToggleButton, bool>(nameof(IsChecked), defaultBindingMode: BindingMode.TwoWay);

    public AppBarToggleButton() { }
    public AppBarToggleButton(string label, string? icon = null) : base(label, icon) { }

    public bool IsChecked { get => GetValue(IsCheckedProperty); set => SetValue(IsCheckedProperty, value); }
}

/// <summary>A native command strip with a dedicated, anchored menu for secondary commands.</summary>
public class CommandBar : ContentControl
{
    public static readonly StyledProperty<bool> IsOpenProperty =
        AvaloniaProperty.Register<CommandBar, bool>(nameof(IsOpen), defaultBindingMode: BindingMode.TwoWay);
    public static readonly StyledProperty<bool> IsStickyProperty =
        AvaloniaProperty.Register<CommandBar, bool>(nameof(IsSticky));
    public static readonly StyledProperty<string> OverflowButtonLabelProperty =
        AvaloniaProperty.Register<CommandBar, string>(nameof(OverflowButtonLabel), "More commands");
    public static readonly StyledProperty<CommandBarOverflowButtonVisibility> OverflowButtonVisibilityProperty =
        AvaloniaProperty.Register<CommandBar, CommandBarOverflowButtonVisibility>(nameof(OverflowButtonVisibility));

    public static readonly StyledProperty<bool> IsDynamicOverflowEnabledProperty =
        AvaloniaProperty.Register<CommandBar, bool>(nameof(IsDynamicOverflowEnabled), true);
    public static readonly DirectProperty<CommandBar, IReadOnlyList<AppBarButton>> OverflowedPrimaryCommandsProperty =
        AvaloniaProperty.RegisterDirect<CommandBar, IReadOnlyList<AppBarButton>>(nameof(OverflowedPrimaryCommands), bar => bar.OverflowedPrimaryCommands);

    private static readonly IControlTemplate DefaultTemplate = new FuncControlTemplate((control, scope) =>
    {
        var bar = (CommandBar)control;
        var content = new ContentPresenter
        {
            Name = "PART_ContentPresenter",
            VerticalContentAlignment = VerticalAlignment.Center,
            [!ContentPresenter.ContentProperty] = bar[!ContentProperty],
            [!ContentPresenter.ContentTemplateProperty] = bar[!ContentTemplateProperty],
        };
        var more = new NativeButton { Name = "PART_OverflowButton", Content = "\u22EF", MinWidth = 36, MinHeight = 32, VerticalAlignment = VerticalAlignment.Top };
        var strip = new CommandStrip(bar, content, more) { Name = "PART_PrimaryCommands" };
        scope.Register("PART_ContentPresenter", content);
        scope.Register("PART_PrimaryCommands", strip);
        scope.Register("PART_OverflowButton", more);
        return strip;
    });

    private readonly HashSet<AppBarButton> _logicalCommands = new();
    private readonly HashSet<AppBarButton> _trackedCommands = new();
    private readonly List<CommandPresentation> _primaryPresentations = new();
    private readonly List<CommandPresentation> _menuPresentations = new();
    private IReadOnlyList<AppBarButton> _overflowedPrimary = Array.Empty<AppBarButton>();
    private Panel? _primaryHost;
    private NativeButton? _moreButton;
    private MenuFlyout? _menu;
    private bool _syncingOpen;

    static CommandBar() => TemplateProperty.OverrideDefaultValue<CommandBar>(DefaultTemplate);

    public CommandBar()
    {
        Classes.Add("aw-fluent-command-bar");
        PrimaryCommands.CollectionChanged += (_, _) => CommandsChanged();
        SecondaryCommands.CollectionChanged += (_, _) => CommandsChanged();
        Loaded += (_, _) => ApplyOpenState();
    }

    public CommandBar(params AppBarButton[] primary) : this() => PrimaryCommands.AddRange(primary);

    public AvaloniaList<AppBarButton> PrimaryCommands { get; } = new();
    public AvaloniaList<AppBarButton> SecondaryCommands { get; } = new();

    public bool IsOpen { get => GetValue(IsOpenProperty); set => SetValue(IsOpenProperty, value); }
    public bool IsSticky { get => GetValue(IsStickyProperty); set => SetValue(IsStickyProperty, value); }
    public string OverflowButtonLabel { get => GetValue(OverflowButtonLabelProperty); set => SetValue(OverflowButtonLabelProperty, value); }
    public CommandBarOverflowButtonVisibility OverflowButtonVisibility
    {
        get => GetValue(OverflowButtonVisibilityProperty);
        set => SetValue(OverflowButtonVisibilityProperty, value);
    }

    public bool IsDynamicOverflowEnabled { get => GetValue(IsDynamicOverflowEnabledProperty); set => SetValue(IsDynamicOverflowEnabledProperty, value); }

    /// <summary>Primary descriptors moved to the overflow menu by the available width, in source order.</summary>
    public IReadOnlyList<AppBarButton> OverflowedPrimaryCommands => _overflowedPrimary;

    public event EventHandler? Opened;
    public event EventHandler? Closed;

    public void Show()
    {
        if (IsEffectivelyEnabled)
            SetCurrentValue(IsOpenProperty, true);
    }
    public void Hide() => SetCurrentValue(IsOpenProperty, false);

    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        if (_menu is { } oldMenu)
        {
            oldMenu.Opened -= OnMenuOpened;
            oldMenu.Closed -= OnMenuClosed;
            oldMenu.Hide();
            if (_moreButton is { } oldButton)
                oldButton.Flyout = null;
        }
        if (_moreButton is { } previousButton)
            previousButton.KeyDown -= OnMoreKeyDown;

        base.OnApplyTemplate(e);
        _primaryHost = e.NameScope.Find("PART_PrimaryCommands") as Panel;
        _moreButton = e.NameScope.Find("PART_OverflowButton") as NativeButton;
        _menu = null;
        if (_moreButton is { } more)
        {
            _menu = new MenuFlyout { Placement = PlacementMode.BottomEdgeAlignedRight };
            _menu.Opened += OnMenuOpened;
            _menu.Closed += OnMenuClosed;
            more.Flyout = _menu;
            more.KeyDown += OnMoreKeyDown;
        }
        RebuildPresentations();
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == IsOpenProperty && !_syncingOpen)
            ApplyOpenState();
        else if (change.Property == OverflowButtonVisibilityProperty ||
                 change.Property == OverflowButtonLabelProperty || change.Property == IsStickyProperty ||
                 change.Property == IsEffectivelyEnabledProperty || change.Property == IsDynamicOverflowEnabledProperty)
        {
            UpdateOverflowOptions();
            foreach (var presentation in _menuPresentations)
                presentation.Update();
            ApplyOpenState();
        }
    }

    private void CommandsChanged()
    {
        var commands = PrimaryCommands.Concat(SecondaryCommands).ToHashSet();
        foreach (var command in _logicalCommands.Where(x => !commands.Contains(x)).ToArray())
        {
            LogicalChildren.Remove(command);
            _logicalCommands.Remove(command);
        }

        foreach (var command in _trackedCommands.Where(command => !commands.Contains(command)).ToArray())
        {
            command.PropertyChanged -= OnCommandLayoutPropertyChanged;
            _trackedCommands.Remove(command);
        }

        foreach (var command in commands)
        {
            if (_trackedCommands.Add(command))
                command.PropertyChanged += OnCommandLayoutPropertyChanged;
            if (command.Parent is null && _logicalCommands.Add(command))
                LogicalChildren.Add(command);
        }
        RebuildPresentations();
    }

    private void OnCommandLayoutPropertyChanged(object? sender, AvaloniaPropertyChangedEventArgs e)
    {
        if (e.Property == AppBarButton.DynamicOverflowOrderProperty)
            _primaryHost?.InvalidateMeasure();
    }

    private void RebuildPresentations()
    {
        foreach (var view in _primaryPresentations)
            view.Dispose();
        _primaryPresentations.Clear();
        var strip = _primaryHost as CommandStrip;
        if (strip is not null)
            strip.ClearPrimary();
        else
            _primaryHost?.Children.Clear();

        if (_primaryHost is { } primary)
            foreach (var descriptor in TrimSeparators(PrimaryCommands))
            {
                Control control;
                if (descriptor is AppBarSeparator)
                    control = new Separator { Width = 8 };
                else
                {
                    NativeButton button = descriptor is AppBarToggleButton ? new NativeToggleButton() : new NativeButton();
                    button.Classes.Add("aw-fluent-primary-command");
                    button.MinHeight = 32;
                    _primaryPresentations.Add(new CommandPresentation(this, descriptor, button, null));
                    control = button;
                }

                if (strip is not null)
                    strip.AddPrimary(descriptor, control);
                else
                    primary.Children.Add(control);
            }

        var currentPrimary = PrimaryCommands.ToHashSet();
        ApplyOverflow(strip is not null ? _overflowedPrimary.Where(currentPrimary.Contains).ToArray() : [], true);
    }

    private void ApplyOverflow(AppBarButton[] primaryOverflow, bool forceMenuRefresh = false)
    {
        var changed = !_overflowedPrimary.SequenceEqual(primaryOverflow);
        if (changed)
            SetAndRaise(OverflowedPrimaryCommandsProperty, ref _overflowedPrimary, Array.AsReadOnly(primaryOverflow));

        if (changed || forceMenuRefresh)
        {
            foreach (var view in _menuPresentations)
                view.Dispose();
            _menuPresentations.Clear();
            if (_menu is { } menu)
            {
                menu.Items.Clear();
                foreach (var descriptor in TrimSeparators(_overflowedPrimary.Concat(SecondaryCommands)))
                {
                    if (descriptor is AppBarSeparator)
                    {
                        menu.Items.Add(new Separator());
                        continue;
                    }
                    var item = new MenuItem();
                    if (descriptor is AppBarToggleButton)
                        item.ToggleType = MenuItemToggleType.CheckBox;
                    _menuPresentations.Add(new CommandPresentation(this, descriptor, null, item));
                    menu.Items.Add(item);
                }
            }
        }

        UpdateOverflowOptions();
        ApplyOpenState();
    }

    private static IEnumerable<AppBarButton> TrimSeparators(IEnumerable<AppBarButton> source)
    {
        AppBarSeparator? pending = null;
        var hadCommand = false;
        foreach (var command in source)
        {
            if (command is AppBarSeparator separator)
            {
                if (hadCommand)
                    pending = separator;
                continue;
            }
            if (pending is not null)
                yield return pending;
            pending = null;
            hadCommand = true;
            yield return command;
        }
    }

    private void UpdateOverflowOptions()
    {
        if (_moreButton is not { } more || _menu is not { } menu)
            return;
        if (_primaryHost is CommandStrip strip)
        {
            strip.Configure(OverflowButtonVisibility, IsDynamicOverflowEnabled,
                SecondaryCommands.Any(command => command is not AppBarSeparator));
            more.IsVisible = true;
        }
        else
        {
            more.IsVisible = OverflowButtonVisibility == CommandBarOverflowButtonVisibility.Visible ||
                (OverflowButtonVisibility == CommandBarOverflowButtonVisibility.Auto && menu.Items.Count > 0);
        }
        more.IsEnabled = menu.Items.Count > 0;
        AutomationProperties.SetName(more, OverflowButtonLabel);
        global::Avalonia.Controls.ToolTip.SetTip(more, OverflowButtonLabel);
        menu.Popup.IsLightDismissEnabled = !IsSticky;
    }

    private void ApplyOpenState()
    {
        if (_menu is not { } menu || _moreButton is not { } button || TopLevel.GetTopLevel(button) is null)
            return;
        if (IsOpen && _primaryHost is CommandStrip { HasLayout: false })
            return;
        if (!IsOpen || !IsEffectivelyEnabled || !button.IsVisible || !button.IsEnabled ||
            _primaryHost is CommandStrip { IsMorePresented: false })
        {
            if (menu.IsOpen)
                menu.Hide();
            else if (IsOpen)
                SetPopupOpen(false);
        }
        else if (!menu.IsOpen)
            menu.ShowAt(button);
    }

    private void OnMoreKeyDown(object? sender, KeyEventArgs e)
    {
        if (e.Key != Key.Down || _moreButton?.IsEnabled != true || IsOpen)
            return;
        e.Handled = true;
        Show();
    }

    private void OnMenuOpened(object? sender, EventArgs e) { SetPopupOpen(true); Opened?.Invoke(this, EventArgs.Empty); }
    private void OnMenuClosed(object? sender, EventArgs e) { SetPopupOpen(false); Closed?.Invoke(this, EventArgs.Empty); }

    private void SetPopupOpen(bool open)
    {
        _syncingOpen = true;
        try { SetCurrentValue(IsOpenProperty, open); }
        finally { _syncingOpen = false; }
    }

    /// <summary>Measures every real command at its native preferred width, then arranges the visible subset.</summary>
    private sealed class CommandStrip : Panel
    {
        private const double Gap = 4;
        private readonly CommandBar _owner;
        private readonly ContentPresenter _content;
        private readonly CommandCell _more;
        private readonly List<Slot> _primary = new();
        private CommandBarOverflowButtonVisibility _visibility;
        private bool _dynamic;
        private bool _hasSecondary;
        private double _naturalContentWidth;
        private AppBarButton[] _plannedOverflow = [];
        private bool _posted;
        private Control? _displacedFocus;

        public CommandStrip(CommandBar owner, ContentPresenter content, NativeButton more)
        {
            _owner = owner;
            _content = content;
            _more = new CommandCell(more);
            ClipToBounds = true;
            Children.Add(_content);
            Children.Add(_more);
        }

        public bool HasLayout { get; private set; }
        public bool IsMorePresented { get; private set; }

        public void Configure(CommandBarOverflowButtonVisibility visibility, bool allowDynamic, bool hasSecondary)
        {
            if ((_visibility, _dynamic, _hasSecondary) == (visibility, allowDynamic, hasSecondary))
                return;
            (_visibility, _dynamic, _hasSecondary) = (visibility, allowDynamic, hasSecondary);
            InvalidateMeasure();
        }

        public void ClearPrimary()
        {
            foreach (var slot in _primary)
                Children.Remove(slot.Cell);
            _primary.Clear();
            HasLayout = false;
        }

        public void AddPrimary(AppBarButton descriptor, Control child)
        {
            var cell = new CommandCell(child);
            _primary.Add(new Slot(descriptor, cell));
            Children.Add(cell);
        }

        protected override Size MeasureOverride(Size availableSize)
        {
            var unrestricted = new Size(double.PositiveInfinity, double.PositiveInfinity);
            _content.Measure(unrestricted);
            _naturalContentWidth = _content.DesiredSize.Width;
            _more.Measure(unrestricted);
            foreach (var slot in _primary)
                slot.Cell.Measure(unrestricted);

            var plan = Plan(availableSize.Width);
            _content.Measure(new Size(plan.ContentWidth, availableSize.Height));
            var contentWidth = _content.DesiredSize.Width;
            var moreWidth = plan.ShowMore ? _more.DesiredSize.Width : 0;
            var widestRow = plan.Rows.Count > 0 ? plan.Rows.Max(WidthOf) : 0;
            var count = (contentWidth > 0 ? 1 : 0) + (moreWidth > 0 ? 1 : 0) + (widestRow > 0 ? 1 : 0);
            var totalWidth = contentWidth + moreWidth + widestRow + Math.Max(0, count - 1) * Gap;
            var rowsHeight = plan.Rows.Sum(HeightOf) + Math.Max(0, plan.Rows.Count - 1) * Gap;
            var totalHeight = Math.Max(_content.DesiredSize.Height, Math.Max(rowsHeight, plan.ShowMore ? _more.DesiredSize.Height : 0));
            return new Size(Math.Min(availableSize.Width, totalWidth), Math.Min(availableSize.Height, totalHeight));
        }

        protected override Size ArrangeOverride(Size finalSize)
        {
            var plan = Plan(finalSize.Width);
            _content.Arrange(new Rect(0, 0, plan.ContentWidth, finalSize.Height));

            var visible = plan.Rows.SelectMany(row => row).ToHashSet();
            foreach (var slot in _primary)
            {
                if (visible.Contains(slot))
                    continue;
                HideCell(slot.Cell);
            }

            if (plan.ShowMore)
            {
                _more.Present(true);
                var moreWidth = Math.Min(finalSize.Width, _more.DesiredSize.Width);
                _more.Arrange(new Rect(finalSize.Width - moreWidth, 0, moreWidth,
                    Math.Min(finalSize.Height, _more.DesiredSize.Height)));
            }
            else
                HideCell(_more);

            var right = plan.ShowMore ? Math.Max(0, finalSize.Width - _more.DesiredSize.Width - Gap) : finalSize.Width;
            var left = plan.ContentWidth > 0 ? plan.ContentWidth + Gap : 0;
            var y = 0d;
            foreach (var row in plan.Rows)
            {
                var height = Math.Min(HeightOf(row), Math.Max(0, finalSize.Height - y));
                var x = Math.Max(left, right - WidthOf(row));
                foreach (var slot in row)
                {
                    var width = Math.Min(slot.Cell.DesiredSize.Width, Math.Max(0, right - x));
                    slot.Cell.Present(true);
                    slot.Cell.Arrange(new Rect(x, y, width, height));
                    x += width + Gap;
                }
                y += height + Gap;
            }

            if (!HasLayout || IsMorePresented != plan.ShowMore ||
                !_plannedOverflow.SequenceEqual(plan.Overflow) || _displacedFocus is not null)
            {
                HasLayout = true;
                IsMorePresented = plan.ShowMore;
                _plannedOverflow = plan.Overflow;
                if (!_posted)
                {
                    _posted = true;
                    Dispatcher.UIThread.Post(PublishLayout);
                }
            }
            return finalSize;
        }

        private void HideCell(CommandCell cell)
        {
            if (cell.Child is Control { IsKeyboardFocusWithin: true } focused)
                _displacedFocus = focused;
            cell.Present(false);
            cell.Arrange(new Rect(0, 0, 0, 0));
        }

        private void PublishLayout()
        {
            _posted = false;
            if (!HasLayout || !ReferenceEquals(_owner._primaryHost, this))
                return;

            _owner.ApplyOverflow(_plannedOverflow);
            var displaced = _displacedFocus;
            _displacedFocus = null;
            if (displaced is null)
                return;
            var focus = TopLevel.GetTopLevel(this)?.FocusManager?.GetFocusedElement();
            if (focus is not null && !ReferenceEquals(focus, displaced) &&
                (focus is not Visual visual || !displaced.IsVisualAncestorOf(visual)))
                return;

            if (IsMorePresented && _more.Child is Control { IsEffectivelyEnabled: true } more)
            {
                more.Focus();
                return;
            }
            _primary.Select(slot => slot.Cell)
                .FirstOrDefault(cell => cell.IsPresented && cell.Child is NativeButton { IsEffectivelyEnabled: true })
                ?.Child?.Focus();
        }

        private StripPlan Plan(double width)
        {
            var primaryWidth = WidthOf(_primary);
            var moreWidth = _more.DesiredSize.Width;
            if (!double.IsFinite(width))
                width = _naturalContentWidth + primaryWidth + moreWidth + 2 * Gap;

            var mayOverflow = _dynamic && _visibility != CommandBarOverflowButtonVisibility.Collapsed;
            var occupied = _naturalContentWidth + primaryWidth + (_naturalContentWidth > 0 && primaryWidth > 0 ? Gap : 0);
            var showMore = _visibility == CommandBarOverflowButtonVisibility.Visible ||
                (_visibility == CommandBarOverflowButtonVisibility.Auto &&
                 (_hasSecondary || (mayOverflow && occupied > width && _primary.Count > 0)));

            var remaining = Math.Max(0, width - (showMore ? moreWidth + Gap : 0));
            var contentWidth = Math.Min(remaining, _naturalContentWidth);
            var commandWidth = Math.Max(0, remaining - contentWidth - (contentWidth > 0 ? Gap : 0));
            var overflow = new HashSet<Slot>();

            if (mayOverflow)
            {
                // Direction is logical: the framework mirrors the strip for right-to-left layouts.
                foreach (var candidate in _primary.AsEnumerable().Reverse()
                    .OrderBy(slot => slot.Descriptor.DynamicOverflowOrder > 0 ? 0 : 1)
                    .ThenBy(slot => Math.Max(0, slot.Descriptor.DynamicOverflowOrder)))
                {
                    if (WidthOf(TrimPrimarySlots(_primary.Where(slot => !overflow.Contains(slot)))) <= commandWidth)
                        break;
                    if (!overflow.Add(candidate))
                        continue;
                    var rank = candidate.Descriptor.DynamicOverflowOrder;
                    if (rank > 0)
                        foreach (var peer in _primary.Where(slot => slot.Descriptor.DynamicOverflowOrder == rank))
                            overflow.Add(peer);
                }
            }

            var visible = TrimPrimarySlots(_primary.Where(slot => !overflow.Contains(slot))).ToArray();
            var rows = new List<Slot[]>();
            if (mayOverflow)
            {
                if (visible.Length > 0)
                    rows.Add(visible);
            }
            else
            {
                var row = new List<Slot>();
                var rowWidth = 0d;
                foreach (var slot in visible)
                {
                    var slotWidth = slot.Cell.DesiredSize.Width;
                    if (row.Count > 0 && rowWidth + Gap + slotWidth > commandWidth)
                    {
                        rows.Add(row.ToArray());
                        row.Clear();
                        rowWidth = 0;
                    }
                    rowWidth += slotWidth + (row.Count > 0 ? Gap : 0);
                    row.Add(slot);
                }
                if (row.Count > 0)
                    rows.Add(row.ToArray());
            }

            var moved = _primary.Where(overflow.Contains).Select(slot => slot.Descriptor).ToArray();
            if (showMore && _visibility == CommandBarOverflowButtonVisibility.Auto && !_hasSecondary &&
                !moved.Any(descriptor => descriptor is not AppBarSeparator))
                showMore = false;
            return new StripPlan(contentWidth, showMore, rows, moved);
        }

        private static IEnumerable<Slot> TrimPrimarySlots(IEnumerable<Slot> entries)
        {
            Slot? divider = null;
            var hadCommand = false;
            foreach (var slot in entries)
            {
                if (slot.Descriptor is AppBarSeparator)
                {
                    if (hadCommand)
                        divider = slot;
                    continue;
                }
                if (divider is not null)
                    yield return divider;
                divider = null;
                hadCommand = true;
                yield return slot;
            }
        }

        private static double WidthOf(IEnumerable<Slot> slots)
        {
            double width = 0;
            var count = 0;
            foreach (var slot in slots)
            {
                width += slot.Cell.DesiredSize.Width;
                if (count++ > 0)
                    width += Gap;
            }
            return width;
        }

        private static double HeightOf(IEnumerable<Slot> slots) =>
            slots.Max(slot => slot.Cell.DesiredSize.Height);

        private sealed record Slot(AppBarButton Descriptor, CommandCell Cell);
        private sealed record StripPlan(double ContentWidth, bool ShowMore, List<Slot[]> Rows, AppBarButton[] Overflow);
    }

    /// <summary>Suppressed cells remain measurable, but neither render nor take pointer/keyboard focus.</summary>
    private sealed class CommandCell : Decorator
    {
        public CommandCell(Control child)
        {
            Child = child;
            ClipToBounds = true;
        }

        public bool IsPresented { get; private set; } = true;

        public void Present(bool presented)
        {
            if (IsPresented == presented)
                return;
            IsPresented = presented;
            Opacity = presented ? 1 : 0;
            IsHitTestVisible = presented;
            if (Child is not NativeButton button)
                return;
            if (presented)
            {
                button.ClearValue(InputElement.IsTabStopProperty);
                button.ClearValue(InputElement.FocusableProperty);
                button.ClearValue(AutomationProperties.AccessibilityViewProperty);
            }
            else
            {
                button.IsTabStop = false;
                button.Focusable = false;
                AutomationProperties.SetAccessibilityView(button, AccessibilityView.Raw);
            }
        }
    }

    private sealed class CommandPresentation : IDisposable
    {
        private readonly CommandBar _owner;
        private readonly AppBarButton _descriptor;
        private readonly NativeButton? _button;
        private readonly MenuItem? _item;
        private bool _updating;

        public CommandPresentation(CommandBar owner, AppBarButton descriptor, NativeButton? button, MenuItem? item)
        {
            (_owner, _descriptor, _button, _item) = (owner, descriptor, button, item);
            descriptor.PropertyChanged += OnDescriptorChanged;
            if (button is not null)
            {
                button.Click += OnClick;
                button.PropertyChanged += OnViewChanged;
            }
            if (item is not null)
            {
                item.Click += OnClick;
                item.PropertyChanged += OnViewChanged;
            }
            Update();
        }

        private void OnDescriptorChanged(object? sender, AvaloniaPropertyChangedEventArgs e)
        {
            if (e.Property == AppBarButton.LabelProperty || e.Property == AppBarButton.IconProperty ||
                e.Property == AppBarButton.IsEnabledProperty || e.Property == AppBarButton.CommandProperty ||
                e.Property == AppBarButton.CommandParameterProperty || e.Property == AppBarButton.InputGestureProperty ||
                e.Property == AppBarToggleButton.IsCheckedProperty)
                Update();
        }

        private void OnViewChanged(object? sender, AvaloniaPropertyChangedEventArgs e)
        {
            if (_updating || _descriptor is not AppBarToggleButton toggle)
                return;
            if (e.Property == NativeToggleButton.IsCheckedProperty && _button is NativeToggleButton button)
                toggle.SetCurrentValue(AppBarToggleButton.IsCheckedProperty, button.IsChecked == true);
            else if (e.Property == MenuItem.IsCheckedProperty && _item is { } item)
                toggle.SetCurrentValue(AppBarToggleButton.IsCheckedProperty, item.IsChecked);
        }

        private void OnClick(object? sender, global::Avalonia.Interactivity.RoutedEventArgs e)
        {
            _descriptor.RaiseClick();
            if (_button is not null && !_owner.IsSticky && _owner.IsOpen)
                _owner.Hide();
        }

        public void Update()
        {
            _updating = true;
            try
            {
                if (_button is { } button)
                {
                    button.Content = string.IsNullOrEmpty(_descriptor.Icon) ? _descriptor.Label :
                        string.IsNullOrEmpty(_descriptor.Label) ? _descriptor.Icon : $"{_descriptor.Icon}  {_descriptor.Label}";
                    AutomationProperties.SetName(button, string.IsNullOrWhiteSpace(_descriptor.Label) ? _descriptor.Icon : _descriptor.Label);
                    button.IsEnabled = _descriptor.IsEnabled;
                    button.CommandParameter = _descriptor.CommandParameter;
                    button.Command = _descriptor.Command;
                    if (button is NativeToggleButton check && _descriptor is AppBarToggleButton toggle)
                        check.IsChecked = toggle.IsChecked;
                }
                if (_item is { } item)
                {
                    item.Header = _descriptor.Label;
                    item.Icon = _descriptor.Icon is { Length: > 0 } icon ? new TextBlock { Text = icon } : null;
                    item.InputGesture = _descriptor.InputGesture;
                    item.IsEnabled = _descriptor.IsEnabled;
                    item.CommandParameter = _descriptor.CommandParameter;
                    item.Command = _descriptor.Command;
                    item.StaysOpenOnClick = _owner.IsSticky;
                    if (_descriptor is AppBarToggleButton toggle)
                        item.IsChecked = toggle.IsChecked;
                }
            }
            finally { _updating = false; }
        }

        public void Dispose()
        {
            _descriptor.PropertyChanged -= OnDescriptorChanged;
            if (_button is not null)
            {
                _button.Click -= OnClick;
                _button.PropertyChanged -= OnViewChanged;
            }
            if (_item is not null)
            {
                _item.Click -= OnClick;
                _item.PropertyChanged -= OnViewChanged;
            }
        }
    }
}
