using System;
using global::Avalonia;
using global::Avalonia.Controls;
using global::Avalonia.Controls.Presenters;
using global::Avalonia.Controls.Templates;
using global::Avalonia.Data;
using global::Avalonia.Input;
using global::Avalonia.Interactivity;
using global::Avalonia.Styling;
using global::Avalonia.VisualTree;

namespace AwA.FluentUI.Avalonia;

/// <summary>A retained tab-based Pivot. Native selection returns the original item or data object.</summary>
/// <remarks>Uses Avalonia's tab theme, keyboard input and optional native PageTransition.</remarks>
public sealed class Pivot : TabControl
{
    public static readonly StyledProperty<object?> TitleProperty =
        AvaloniaProperty.Register<Pivot, object?>(nameof(Title));
    public static readonly StyledProperty<object?> LeftHeaderProperty =
        AvaloniaProperty.Register<Pivot, object?>(nameof(LeftHeader));
    public static readonly StyledProperty<object?> RightHeaderProperty =
        AvaloniaProperty.Register<Pivot, object?>(nameof(RightHeader));
    public static readonly StyledProperty<bool> IsLockedProperty =
        AvaloniaProperty.Register<Pivot, bool>(nameof(IsLocked));

    private static readonly FuncControlTemplate<Pivot> HeaderSlotsTemplate = new(BuildWithHeaders);
    private bool _headerTemplateInstalled;

    public Pivot()
    {
        Classes.Add("aw-fluent-pivot");

        // The native per-header pipe already follows :selected without travel.
        // AwA's horizontal Pivot target is 3 DIP high, 2 DIP above the
        // bottom of the header; leave selection, focus and content hosting native.
        Styles.Add(HorizontalPipeStyle(Dock.Top));
        Styles.Add(HorizontalPipeStyle(Dock.Bottom));
    }

    private static Style HorizontalPipeStyle(Dock placement) =>
        new(x => x.OfType<TabItem>().Class("aw-fluent-pivot-item")
            .PropertyEquals(TabItem.TabStripPlacementProperty, (Dock?)placement)
            .Template().OfType<Border>().Name("PART_SelectedPipe"))
        {
            Setters =
            {
                new Setter(HeightProperty, 3d),
                new Setter(Border.CornerRadiusProperty, new CornerRadius(1)),
                new Setter(IsHitTestVisibleProperty, false),
            },
        };

    public Pivot(params PivotItem[] items) : this()
    {
        ArgumentNullException.ThrowIfNull(items);
        foreach (var item in items)
            Items.Add(item);
    }

    public object? Title { get => GetValue(TitleProperty); set => SetValue(TitleProperty, value); }
    public object? LeftHeader { get => GetValue(LeftHeaderProperty); set => SetValue(LeftHeaderProperty, value); }
    public object? RightHeader { get => GetValue(RightHeaderProperty); set => SetValue(RightHeaderProperty, value); }

    /// <summary>Blocks header input and selection helpers, but not direct selection property binding.</summary>
    public bool IsLocked { get => GetValue(IsLockedProperty); set => SetValue(IsLockedProperty, value); }

    /// <summary>Selects an enabled visible item by index, returning whether the selection changed.</summary>
    public bool Select(int index)
    {
        if (IsLocked || index == SelectedIndex || !CanSelect(index))
            return false;
        SetCurrentValue(SelectedIndexProperty, index);
        return SelectedIndex == index;
    }

    /// <summary>Moves to the next enabled tab, wrapping at the end.</summary>
    public bool SelectNext() => Navigate(1);

    /// <summary>Moves to the previous enabled tab, wrapping at the start.</summary>
    public bool SelectPrevious() => Navigate(-1);

    public override bool UpdateSelectionFromEvent(Control container, RoutedEventArgs eventArgs) =>
        !IsLocked && base.UpdateSelectionFromEvent(container, eventArgs);

    protected override void OnKeyDown(KeyEventArgs e)
    {
        if (IsLocked && (e.Key is Key.Left or Key.Right or Key.Up or Key.Down or Key.Home or Key.End
                or Key.PageUp or Key.PageDown or Key.Enter or Key.Space)
            && e.Source is Visual source
            && source.FindAncestorOfType<TabItem>(includeSelf: true) is { } tab && IndexFromContainer(tab) >= 0)
        {
            e.Handled = true;
            return;
        }
        base.OnKeyDown(e);
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (!_headerTemplateInstalled
            && (change.Property == TitleProperty || change.Property == LeftHeaderProperty || change.Property == RightHeaderProperty)
            && (Title is not null || LeftHeader is not null || RightHeader is not null))
        {
            _headerTemplateInstalled = true;
            // The normal case retains the stock TabControl template. Header slots are opt-in;
            // a consumer's explicitly assigned Template still has precedence.
            SetValue(TemplateProperty, HeaderSlotsTemplate, BindingPriority.StyleTrigger);
        }
    }

    protected override Control CreateContainerForItemOverride(object? item, int index, object? recycleKey) =>
        new PivotItem();

    protected override Type StyleKeyOverride => typeof(TabControl);

    private bool Navigate(int direction)
    {
        var count = Items.Count;
        if (IsLocked || count == 0)
            return false;
        var index = SelectedIndex >= 0 ? SelectedIndex : direction > 0 ? -1 : 0;
        for (var tries = 0; tries < count; tries++)
        {
            index = (index + direction + count) % count;
            if (CanSelect(index))
                return Select(index);
        }
        return false;
    }

    private bool CanSelect(int index)
    {
        if ((uint)index >= (uint)Items.Count)
            return false;
        var container = ContainerFromIndex(index) ?? Items[index] as Control;
        return container is null || (container.IsEffectivelyEnabled && container.IsVisible);
    }

    private static Control BuildWithHeaders(Pivot view, INameScope scope)
    {
        var title = Slot(TitleProperty);
        DockPanel.SetDock(title, Dock.Top);

        var strip = new DockPanel();
        strip.Bind(DockPanel.DockProperty, Source(TabStripPlacementProperty));
        var left = Slot(LeftHeaderProperty);
        var right = Slot(RightHeaderProperty);
        DockPanel.SetDock(left, Dock.Left);
        DockPanel.SetDock(right, Dock.Right);
        strip.Children.Add(left);
        strip.Children.Add(right);

        var items = new ItemsPresenter { Name = "PART_ItemsPresenter" };
        items.Bind(ItemsPresenter.ItemsPanelProperty, Source(ItemsPanelProperty));
        strip.Children.Add(items);
        scope.Register(items.Name, items);

        var page = new Panel { ClipToBounds = true };
        page.Children.Add(ContentHost("PART_SelectedContentHost2", scope));
        page.Children.Add(ContentHost("PART_SelectedContentHost", scope));
        var layout = new DockPanel { Children = { title, strip, page } };
        var border = new Border { Child = layout };
        border.Bind(Border.BackgroundProperty, Source(BackgroundProperty));
        border.Bind(Border.BorderBrushProperty, Source(BorderBrushProperty));
        border.Bind(Border.BorderThicknessProperty, Source(BorderThicknessProperty));
        border.Bind(Border.CornerRadiusProperty, Source(CornerRadiusProperty));
        return border;
    }

    private static ContentPresenter Slot(AvaloniaProperty property)
    {
        var presenter = new ContentPresenter();
        presenter.Bind(ContentPresenter.ContentProperty, Source(property));
        return presenter;
    }

    private static ContentPresenter ContentHost(string name, INameScope scope)
    {
        var presenter = new ContentPresenter { Name = name };
        presenter.Bind(MarginProperty, Source(PaddingProperty));
        presenter.Bind(ContentPresenter.HorizontalContentAlignmentProperty, Source(HorizontalContentAlignmentProperty));
        presenter.Bind(ContentPresenter.VerticalContentAlignmentProperty, Source(VerticalContentAlignmentProperty));
        scope.Register(name, presenter);
        return presenter;
    }

    private static TemplateBinding Source(AvaloniaProperty property) => new(property);
}

/// <summary>A Pivot header and retained page content, using native Avalonia tab states.</summary>
public sealed class PivotItem : TabItem
{
    public PivotItem() => Classes.Add("aw-fluent-pivot-item");

    public PivotItem(object? header, object? content = null) : this() => (Header, Content) = (header, content);

    public string Text
    {
        get => Header as string ?? string.Empty;
        set => SetCurrentValue(HeaderProperty, value);
    }

    protected override Type StyleKeyOverride => typeof(TabItem);
}
