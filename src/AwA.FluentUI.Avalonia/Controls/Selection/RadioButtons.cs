using System;
using System.Collections.Generic;
using System.Collections.Specialized;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Automation.Peers;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Templates;
using Avalonia.Data;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Threading;

namespace AwA.FluentUI.Avalonia;

/// <summary>A named group of independent native radio choices with one binding-compatible selected index.</summary>
public sealed class RadioButtons : TemplatedControl
{
    public static readonly StyledProperty<string?> HeaderProperty = AvaloniaProperty.Register<RadioButtons, string?>(nameof(Header));
    public static readonly StyledProperty<IReadOnlyList<string>> ItemsSourceProperty =
        AvaloniaProperty.Register<RadioButtons, IReadOnlyList<string>>(nameof(ItemsSource), Array.Empty<string>(), validate: value => value is not null);
    public static readonly StyledProperty<IDataTemplate?> ItemTemplateProperty =
        AvaloniaProperty.Register<RadioButtons, IDataTemplate?>(nameof(ItemTemplate));
    public static readonly StyledProperty<Func<int, bool>?> IsItemEnabledProperty =
        AvaloniaProperty.Register<RadioButtons, Func<int, bool>?>(nameof(IsItemEnabled));
    public static readonly StyledProperty<int> MaxColumnsProperty = AvaloniaProperty.Register<RadioButtons, int>(
        nameof(MaxColumns), 1, coerce: (_, value) => Math.Max(1, value));
    public static readonly StyledProperty<int> DefaultSelectedIndexProperty =
        AvaloniaProperty.Register<RadioButtons, int>(nameof(DefaultSelectedIndex), -1);
    public static readonly StyledProperty<int> SelectedIndexProperty = AvaloniaProperty.Register<RadioButtons, int>(
        nameof(SelectedIndex), -1, defaultBindingMode: BindingMode.TwoWay, validate: value => value >= -1);

    private static readonly IControlTemplate GroupTemplate = new FuncControlTemplate<RadioButtons>((_, scope) =>
    {
        var label = new TextBlock { Name = "PART_RadioHeader", TextWrapping = global::Avalonia.Media.TextWrapping.Wrap };
        var grid = new Grid { Name = "PART_RadioOptions", ColumnSpacing = 16 };
        AutomationProperties.SetAccessibilityView(label, AccessibilityView.Raw);
        scope.Register(label.Name!, label);
        scope.Register(grid.Name!, grid);
        return new StackPanel { Spacing = 4, Children = { label, grid } };
    });

    private readonly string _group = "AwA.RadioButtons." + Guid.NewGuid().ToString("N");
    private readonly List<RadioButton> _buttons = new();
    private TextBlock? _label;
    private Grid? _grid;
    private INotifyCollectionChanged? _source;
    private bool _attached, _updating;

    static RadioButtons() => TemplateProperty.OverrideDefaultValue<RadioButtons>(GroupTemplate);

    public RadioButtons()
    {
        Initialized += (_, _) =>
        {
            if (!IsSet(SelectedIndexProperty) && DefaultSelectedIndex >= 0 && DefaultSelectedIndex < ItemsSource.Count)
                SetCurrentValue(SelectedIndexProperty, DefaultSelectedIndex);
        };
        AttachedToVisualTree += (_, _) => { _attached = true; ObserveSource(); Rebuild(); };
        DetachedFromVisualTree += (_, _) => { _attached = false; ObserveSource(); };
    }

    public RadioButtons(params string[] options) : this() => ItemsSource = options;
    public string? Header { get => GetValue(HeaderProperty); set => SetValue(HeaderProperty, value); }
    public IReadOnlyList<string> ItemsSource { get => GetValue(ItemsSourceProperty); set => SetValue(ItemsSourceProperty, value); }
    public IDataTemplate? ItemTemplate { get => GetValue(ItemTemplateProperty); set => SetValue(ItemTemplateProperty, value); }
    public Func<int, bool>? IsItemEnabled { get => GetValue(IsItemEnabledProperty); set => SetValue(IsItemEnabledProperty, value); }
    public int MaxColumns { get => GetValue(MaxColumnsProperty); set => SetValue(MaxColumnsProperty, value); }
    public int DefaultSelectedIndex { get => GetValue(DefaultSelectedIndexProperty); set => SetValue(DefaultSelectedIndexProperty, value); }
    public int SelectedIndex { get => GetValue(SelectedIndexProperty); set => SetValue(SelectedIndexProperty, value); }
    public string? SelectedItem => SelectedIndex >= 0 && SelectedIndex < ItemsSource.Count ? ItemsSource[SelectedIndex] : null;
    public event EventHandler<RadioButtonsSelectionChangedEventArgs>? SelectionChanged;
    public event EventHandler<RadioButtonsSelectionChangedEventArgs>? SelectedIndexChanged;

    protected override AutomationPeer OnCreateAutomationPeer() => new GroupPeer(this);

    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        foreach (var button in _buttons) button.IsCheckedChanged -= OnChecked;
        _buttons.Clear();
        base.OnApplyTemplate(e);
        _label = e.NameScope.Find<TextBlock>("PART_RadioHeader");
        _grid = e.NameScope.Find<Grid>("PART_RadioOptions");
        UpdateHeader();
        Rebuild();
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs e)
    {
        base.OnPropertyChanged(e);
        if (e.Property == ItemsSourceProperty)
        {
            ObserveSource();
            Rebuild();
        }
        else if (e.Property == SelectedIndexProperty)
        {
            SyncSelection();
            var args = new RadioButtonsSelectionChangedEventArgs(e.GetOldValue<int>(), SelectedIndex, SelectedItem);
            SelectedIndexChanged?.Invoke(this, args);
            SelectionChanged?.Invoke(this, args);
        }
        else if (e.Property == HeaderProperty) UpdateHeader();
        else if (e.Property == MaxColumnsProperty) ArrangeColumns();
        else if (e.Property == IsItemEnabledProperty || e.Property == ItemTemplateProperty) SyncSelection();
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (e.Handled || e.KeyModifiers != KeyModifiers.None || e.Source is not RadioButton from ||
            _buttons.Count < 2 || !IsEffectivelyEnabled)
            return;
        int start = _buttons.IndexOf(from);
        if (start < 0) return;
        bool rtl = FlowDirection == global::Avalonia.Media.FlowDirection.RightToLeft;
        int step = e.Key switch
        {
            Key.Left => rtl ? 1 : -1, Key.Right => rtl ? -1 : 1, Key.Up => -1, Key.Down => 1, _ => 0,
        };
        if (step == 0) return;
        for (int i = 1; i < _buttons.Count; i++)
        {
            int index = (start + step * i + _buttons.Count) % _buttons.Count;
            if (!_buttons[index].IsEffectivelyEnabled) continue;
            SetCurrentValue(SelectedIndexProperty, index);
            _buttons[index].Focus(NavigationMethod.Directional);
            e.Handled = true;
            return;
        }
    }

    private void UpdateHeader()
    {
        if (_label is not { } label) return;
        label.Text = Header;
        label.IsVisible = !string.IsNullOrWhiteSpace(Header);
    }

    private void ObserveSource()
    {
        if (_source is not null) _source.CollectionChanged -= SourceChanged;
        _source = _attached ? ItemsSource as INotifyCollectionChanged : null;
        if (_source is not null) _source.CollectionChanged += SourceChanged;
    }

    private void SourceChanged(object? sender, NotifyCollectionChangedEventArgs args)
    {
        if (Dispatcher.UIThread.CheckAccess()) Rebuild();
        else Dispatcher.UIThread.Post(() => { if (ReferenceEquals(sender, _source)) Rebuild(); });
    }

    private void Rebuild()
    {
        if (_grid is not { } grid) return;
        foreach (var previous in _buttons) previous.IsCheckedChanged -= OnChecked;
        _buttons.Clear();
        grid.Children.Clear();
        if (IsInitialized && SelectedIndex >= ItemsSource.Count)
            SetCurrentValue(SelectedIndexProperty, -1);
        foreach (var item in ItemsSource)
        {
            var button = new RadioButton(item, _group) { MinWidth = 0 };
            AutomationProperties.SetName(button, item);
            button.IsCheckedChanged += OnChecked;
            _buttons.Add(button);
            grid.Children.Add(button);
        }
        ArrangeColumns();
        SyncSelection();
    }

    private void ArrangeColumns()
    {
        if (_grid is not { } grid) return;
        int columns = Math.Min(MaxColumns, Math.Max(1, _buttons.Count));
        grid.ColumnDefinitions = new ColumnDefinitions();
        grid.RowDefinitions = new RowDefinitions();
        for (int i = 0; i < columns; i++)
            grid.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));
        for (int i = 0; i < (_buttons.Count + columns - 1) / columns; i++)
            grid.RowDefinitions.Add(new RowDefinition(GridLength.Auto));
        for (int i = 0; i < _buttons.Count; i++)
        {
            Grid.SetRow(_buttons[i], i / columns);
            Grid.SetColumn(_buttons[i], i % columns);
        }
    }

    private void SyncSelection()
    {
        if (_updating) return;
        _updating = true;
        try
        {
            int tabIndex = -1;
            for (int i = 0; i < _buttons.Count; i++)
            {
                var button = _buttons[i];
                button.ContentTemplate = ItemTemplate;
                button.IsEnabled = IsItemEnabled?.Invoke(i) ?? true;
                button.IsChecked = i == SelectedIndex;
                if (button.IsEnabled && (tabIndex == -1 || i == SelectedIndex)) tabIndex = i;
            }
            for (int i = 0; i < _buttons.Count; i++) _buttons[i].IsTabStop = i == tabIndex;
        }
        finally { _updating = false; }
    }

    private void OnChecked(object? sender, RoutedEventArgs e)
    {
        if (!_updating && sender is RadioButton { IsChecked: true } button &&
            _buttons.IndexOf(button) is int index && index >= 0 && button.IsEffectivelyEnabled)
            SetCurrentValue(SelectedIndexProperty, index);
    }

    private sealed class GroupPeer(RadioButtons owner) : ControlAutomationPeer(owner)
    {
        protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.Group;
        protected override string GetClassNameCore() => nameof(RadioButtons);
        protected override string? GetNameCore()
        {
            var name = base.GetNameCore();
            return string.IsNullOrWhiteSpace(name) ? owner.Header : name;
        }
    }
}

public sealed class RadioButtonsSelectionChangedEventArgs(int previousIndex, int selectedIndex, string? selectedItem) : EventArgs
{
    public int PreviousIndex { get; } = previousIndex;
    public int SelectedIndex { get; } = selectedIndex;
    public string? SelectedItem { get; } = selectedItem;
}
