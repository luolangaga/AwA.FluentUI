using System.Collections;
using global::Avalonia;
using global::Avalonia.Automation;
using global::Avalonia.Controls;
using global::Avalonia.Controls.Presenters;
using global::Avalonia.Controls.Templates;
using global::Avalonia.Data;
using global::Avalonia.Input;
using global::Avalonia.Interactivity;
using global::Avalonia.Layout;
using global::Avalonia.Media;
using global::Avalonia.VisualTree;
using NativeButton = global::Avalonia.Controls.Button;
using NativeBorder = global::Avalonia.Controls.Border;
using NativeContentPresenter = global::Avalonia.Controls.Presenters.ContentPresenter;
using NativePanel = global::Avalonia.Controls.Panel;
using NativePathIcon = global::Avalonia.Controls.PathIcon;
using NativeToolTip = global::Avalonia.Controls.ToolTip;

namespace AwA.FluentUI.Avalonia;

/// <summary>Retained Avalonia tabs with add and cancelable close actions.</summary>
public sealed class TabView : TabControl
{
    public static readonly StyledProperty<bool> IsAddTabButtonVisibleProperty =
        AvaloniaProperty.Register<TabView, bool>(nameof(IsAddTabButtonVisible), true);
    public static readonly StyledProperty<object?> TabStripHeaderProperty =
        AvaloniaProperty.Register<TabView, object?>(nameof(TabStripHeader));
    public static readonly StyledProperty<object?> TabStripFooterProperty =
        AvaloniaProperty.Register<TabView, object?>(nameof(TabStripFooter));
    public static readonly StyledProperty<string> AddTabButtonLabelProperty =
        AvaloniaProperty.Register<TabView, string>(nameof(AddTabButtonLabel), "Add tab");

    private static readonly FuncControlTemplate<TabView> TabTemplate = new(BuildTabView);
    private readonly HashSet<TabViewItem> _closing = [];

    public TabView()
    {
        Classes.Add("aw-fluent-tab-view");
        // Retain Fluent resources and states, but extend the native template's tab strip.
        SetValue(TemplateProperty, TabTemplate, BindingPriority.StyleTrigger);
    }

    public TabView(params TabViewItem[] tabs) : this()
    {
        foreach (var tab in tabs)
            Items.Add(tab);
    }

    protected override Type StyleKeyOverride => typeof(TabControl);

    public bool IsAddTabButtonVisible
    {
        get => GetValue(IsAddTabButtonVisibleProperty);
        set => SetValue(IsAddTabButtonVisibleProperty, value);
    }

    public object? TabStripHeader
    {
        get => GetValue(TabStripHeaderProperty);
        set => SetValue(TabStripHeaderProperty, value);
    }

    public object? TabStripFooter
    {
        get => GetValue(TabStripFooterProperty);
        set => SetValue(TabStripFooterProperty, value);
    }

    public string AddTabButtonLabel
    {
        get => GetValue(AddTabButtonLabelProperty);
        set => SetValue(AddTabButtonLabelProperty, value);
    }

    /// <summary>Handle this event to provide and add a new tab.</summary>
    public event EventHandler? AddTabButtonClick;
    public event EventHandler<TabViewItemCloseRequestedEventArgs>? TabCloseRequested;

    /// <summary>Adds a tab to local items or a writable, observable IList ItemsSource.</summary>
    public bool AddTab(TabViewItem tab)
    {
        ArgumentNullException.ThrowIfNull(tab);
        if (Items.Contains(tab))
            return false;

        if (ItemsSource is null)
            Items.Add(tab);
        else if (MutableItemsSource() is { } list)
            list.Add(tab);
        else
            return false;

        if (tab.IsEnabled)
            SetCurrentValue(SelectedItemProperty, tab);
        return true;
    }

    /// <summary>Requests close and removes the tab if not canceled.</summary>
    public bool CloseTab(int index) =>
        index >= 0 && index < Items.Count && Items[index] is TabViewItem tab && CloseTab(tab);

    public bool CloseTab(TabViewItem tab)
    {
        ArgumentNullException.ThrowIfNull(tab);
        if (!tab.IsClosable || !tab.IsEffectivelyEnabled || !Items.Contains(tab) || !_closing.Add(tab))
            return false;

        try
        {
            var request = new TabViewItemCloseRequestedEventArgs(tab);
            TabCloseRequested?.Invoke(this, request);
            if (!request.Cancel)
                tab.RaiseCloseRequested(request);
            if (request.Cancel)
                return false;

            // A caller may remove the tab from its model in the event, or replace ItemsSource.
            var removedIndex = Items.IndexOf(tab);
            if (removedIndex < 0)
                return true;
            var wasSelected = ReferenceEquals(SelectedItem, tab);
            if (ItemsSource is null)
                Items.RemoveAt(removedIndex);
            else if (MutableItemsSource() is { } list)
                list.RemoveAt(removedIndex);
            else
                return false;

            if (wasSelected && Items.Count > 0)
            {
                var start = Math.Min(removedIndex, Items.Count - 1);
                for (var offset = 0; offset < Items.Count; offset++)
                {
                    var index = (start + offset) % Items.Count;
                    if (Items[index] is not Control { IsEffectivelyEnabled: false })
                    {
                        SetCurrentValue(SelectedIndexProperty, index);
                        break;
                    }
                }
            }
            return true;
        }
        finally
        {
            _closing.Remove(tab);
        }
    }

    public override bool UpdateSelectionFromEvent(Control container, RoutedEventArgs eventArgs)
    {
        // Clicking or tabbing into an inactive tab's close button must not select that tab.
        if (container is TabViewItem && eventArgs.Source is Visual source &&
            (source is NativeButton button && button.Classes.Contains("aw-fluent-tab-close") ||
                source.GetVisualAncestors().OfType<NativeButton>().Any(b => b.Classes.Contains("aw-fluent-tab-close"))))
            return false;
        return base.UpdateSelectionFromEvent(container, eventArgs);
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        if (!e.Handled && e.KeyModifiers == KeyModifiers.Control)
        {
            if (e.Key == Key.T && IsAddTabButtonVisible)
            {
                RequestAdd();
                e.Handled = true;
            }
            else if (e.Key == Key.W && SelectedItem is TabViewItem { IsClosable: true } selected)
            {
                var focused = TopLevel.GetTopLevel(this)?.FocusManager?.GetFocusedElement() as Visual;
                var restoreFocus = focused != null && (ReferenceEquals(focused, selected) ||
                    focused.GetVisualAncestors().Any(a => ReferenceEquals(a, selected)));
                e.Handled = true;
                if (CloseTab(selected) && restoreFocus)
                    FocusNeighbor();
            }
        }

        if (!e.Handled)
            base.OnKeyDown(e);
    }

    internal void FocusNeighbor()
    {
        if (SelectedIndex >= 0 && ContainerFromIndex(SelectedIndex)?.Focus() == true)
            return;
        this.GetVisualDescendants().OfType<NativeButton>().FirstOrDefault(b => b.Name == "PART_AddTabButton")?.Focus();
    }

    private IList? MutableItemsSource() =>
        ItemsSource is IList { IsReadOnly: false, IsFixedSize: false } list &&
        ItemsSource is System.Collections.Specialized.INotifyCollectionChanged ? list : null;

    private void RequestAdd()
    {
        if (AddTabButtonClick is { } callback)
            callback(this, EventArgs.Empty);
        else if (ItemsSource is null)
            AddTab(new TabViewItem("New tab"));
    }

    private static Control BuildTabView(TabView view, INameScope scope)
    {
        var strip = new DockPanel { Name = "PART_TabStrip" };
        strip.Bind(DockPanel.DockProperty, Source(TabStripPlacementProperty));

        var header = new NativeContentPresenter();
        header.Bind(NativeContentPresenter.ContentProperty, Source(TabStripHeaderProperty));
        DockPanel.SetDock(header, Dock.Left);
        strip.Children.Add(header);

        var footer = new NativeContentPresenter();
        footer.Bind(NativeContentPresenter.ContentProperty, Source(TabStripFooterProperty));
        DockPanel.SetDock(footer, Dock.Right);
        strip.Children.Add(footer);

        var addButton = new NativeButton
        {
            Name = "PART_AddTabButton", Padding = new Thickness(6), Margin = new Thickness(4, 0),
            VerticalAlignment = VerticalAlignment.Top, MinHeight = 28, MinWidth = 28,
            Content = new NativePathIcon
            {
                Data = Geometry.Parse("M 5.5,0 H 6.5 V 5.5 H 12 V 6.5 H 6.5 V 12 H 5.5 V 6.5 H 0 V 5.5 H 5.5 Z"),
                Width = 12, Height = 12
            }
        };
        addButton.Classes.Add("aw-fluent-tab-add");
        addButton.Bind(IsVisibleProperty, Source(IsAddTabButtonVisibleProperty));
        addButton.Bind(AutomationProperties.NameProperty, Source(AddTabButtonLabelProperty));
        addButton.Bind(NativeToolTip.TipProperty, Source(AddTabButtonLabelProperty));
        addButton.Click += (_, _) => view.RequestAdd();
        DockPanel.SetDock(addButton, Dock.Right);
        strip.Children.Add(addButton);
        scope.Register(addButton.Name, addButton);

        var items = new ItemsPresenter { Name = "PART_ItemsPresenter" };
        items.Bind(ItemsPresenter.ItemsPanelProperty, Source(ItemsPanelProperty));
        strip.Children.Add(items);
        scope.Register(items.Name, items);

        var page = new NativePanel { ClipToBounds = true };
        page.Children.Add(SelectedContentHost("PART_SelectedContentHost2", scope));
        page.Children.Add(SelectedContentHost("PART_SelectedContentHost", scope));
        var layout = new DockPanel { Children = { strip, page } };

        var border = new NativeBorder { Child = layout };
        border.Bind(NativeBorder.BackgroundProperty, Source(BackgroundProperty));
        border.Bind(NativeBorder.BorderBrushProperty, Source(BorderBrushProperty));
        border.Bind(NativeBorder.BorderThicknessProperty, Source(BorderThicknessProperty));
        border.Bind(NativeBorder.CornerRadiusProperty, Source(CornerRadiusProperty));
        return border;
    }

    private static NativeContentPresenter SelectedContentHost(string name, INameScope scope)
    {
        var host = new NativeContentPresenter { Name = name };
        host.Bind(MarginProperty, Source(PaddingProperty));
        host.Bind(NativeContentPresenter.HorizontalContentAlignmentProperty, Source(HorizontalContentAlignmentProperty));
        host.Bind(NativeContentPresenter.VerticalContentAlignmentProperty, Source(VerticalContentAlignmentProperty));
        scope.Register(name, host);
        return host;
    }

    private static TemplateBinding Source(AvaloniaProperty property) => new(property);
}

public sealed class TabViewItemCloseRequestedEventArgs(TabViewItem tab) : EventArgs
{
    public TabViewItem Tab { get; } = tab;
    public bool Cancel { get; set; }
}
