using global::Avalonia;
using global::Avalonia.Automation;
using global::Avalonia.Controls;
using global::Avalonia.Controls.Presenters;
using global::Avalonia.Controls.Templates;
using global::Avalonia.Data;
using global::Avalonia.Layout;
using global::Avalonia.Media;
using global::Avalonia.Markup.Xaml.MarkupExtensions;
using NativeButton = global::Avalonia.Controls.Button;
using NativeBorder = global::Avalonia.Controls.Border;
using NativeContentPresenter = global::Avalonia.Controls.Presenters.ContentPresenter;
using NativePanel = global::Avalonia.Controls.Panel;
using NativePathIcon = global::Avalonia.Controls.PathIcon;
using NativeToolTip = global::Avalonia.Controls.ToolTip;

namespace AwA.FluentUI.Avalonia;

/// <summary>Native tab item with an accessible close button and a cancellation callback.</summary>
public sealed class TabViewItem : TabItem
{
    public static readonly StyledProperty<bool> IsClosableProperty =
        AvaloniaProperty.Register<TabViewItem, bool>(nameof(IsClosable), true);
    public static readonly StyledProperty<string> CloseButtonLabelProperty =
        AvaloniaProperty.Register<TabViewItem, string>(nameof(CloseButtonLabel), "Close tab");

    private static readonly FuncControlTemplate<TabViewItem> ItemTemplate = new(BuildTab);

    public TabViewItem()
    {
        Classes.Add("aw-fluent-tab-item");
        SetValue(TemplateProperty, ItemTemplate, BindingPriority.StyleTrigger);
    }

    public TabViewItem(object? header, object? content = null, object? icon = null) : this()
    {
        Header = header;
        Content = content;
        Icon = icon;
    }

    protected override Type StyleKeyOverride => typeof(TabItem);

    public bool IsClosable
    {
        get => GetValue(IsClosableProperty);
        set => SetValue(IsClosableProperty, value);
    }

    public string CloseButtonLabel
    {
        get => GetValue(CloseButtonLabelProperty);
        set => SetValue(CloseButtonLabelProperty, value);
    }

    public event EventHandler<TabViewItemCloseRequestedEventArgs>? CloseRequested;

    internal void RaiseCloseRequested(TabViewItemCloseRequestedEventArgs args) => CloseRequested?.Invoke(this, args);

    private static Control BuildTab(TabViewItem tab, INameScope scope)
    {
        var header = new NativeContentPresenter { Name = "PART_ContentPresenter", RecognizesAccessKey = true };
        header.Bind(NativeContentPresenter.ContentProperty, Source(HeaderProperty));
        header.Bind(NativeContentPresenter.ContentTemplateProperty, Source(HeaderTemplateProperty));
        header.Bind(HorizontalAlignmentProperty, Source(HorizontalContentAlignmentProperty));
        header.Bind(VerticalAlignmentProperty, Source(VerticalContentAlignmentProperty));
        scope.Register(header.Name, header);

        var icon = new NativeContentPresenter { VerticalAlignment = VerticalAlignment.Center };
        icon.Bind(NativeContentPresenter.ContentProperty, Source(IconProperty));
        icon.Bind(NativeContentPresenter.ContentTemplateProperty, Source(IconTemplateProperty));
        DockPanel.SetDock(icon, Dock.Left);

        var closeButton = new NativeButton
        {
            Name = "PART_CloseButton", Padding = new Thickness(4), Margin = new Thickness(6, 0, 0, 0),
            VerticalAlignment = VerticalAlignment.Center, MinHeight = 22, MinWidth = 22,
            Content = new NativePathIcon
            {
                Data = Geometry.Parse("M 0,0.7 L 0.7,0 5,4.3 9.3,0 10,0.7 5.7,5 10,9.3 9.3,10 5,5.7 0.7,10 0,9.3 4.3,5 Z"),
                Width = 10, Height = 10
            }
        };
        closeButton.Classes.Add("aw-fluent-tab-close");
        closeButton.Bind(IsVisibleProperty, Source(IsClosableProperty));
        closeButton.Bind(AutomationProperties.NameProperty, Source(CloseButtonLabelProperty));
        closeButton.Bind(NativeToolTip.TipProperty, Source(CloseButtonLabelProperty));
        closeButton.Click += (_, e) =>
        {
            e.Handled = true;
            if (ItemsControl.ItemsControlFromItemContainer(tab) is TabView owner)
            {
                var restoreFocus = closeButton.IsFocused;
                if (owner.CloseTab(tab) && restoreFocus)
                    owner.FocusNeighbor();
            }
        };
        DockPanel.SetDock(closeButton, Dock.Right);
        scope.Register(closeButton.Name, closeButton);

        var row = new DockPanel { Children = { icon, closeButton, header } };
        var indicator = new NativeBorder { Name = "PART_SelectedPipe", IsVisible = false, IsHitTestVisible = false };
        indicator.Bind(NativeBorder.BackgroundProperty, new DynamicResourceExtension("TabItemHeaderSelectedPipeFill"));
        indicator.Bind(NativeBorder.CornerRadiusProperty, new DynamicResourceExtension("ControlCornerRadius"));
        scope.Register(indicator.Name, indicator);

        var border = new NativeBorder { Name = "PART_LayoutRoot", Child = new NativePanel { Children = { row, indicator } } };
        border.Bind(NativeBorder.BackgroundProperty, Source(BackgroundProperty));
        border.Bind(NativeBorder.BorderBrushProperty, Source(BorderBrushProperty));
        border.Bind(NativeBorder.BorderThicknessProperty, Source(BorderThicknessProperty));
        border.Bind(NativeBorder.CornerRadiusProperty, Source(CornerRadiusProperty));
        border.Bind(NativeBorder.PaddingProperty, Source(PaddingProperty));
        scope.Register(border.Name, border);
        return border;
    }

    private static TemplateBinding Source(AvaloniaProperty property) => new(property);
}
