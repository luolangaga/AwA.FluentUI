using AwAUI.Controls.Primitives;
using AwAUI.UI;
using Native = AwAUI.Controls;

namespace AwA.FluentUI;

/// <summary>Common dimensions are logical pixels. Unset dimensions are measured by AwAUI.</summary>
public abstract partial class LayoutControl : Native.Control
{
    public double? Width { get; set; }
    public double? Height { get; set; }
    public double? MinWidth { get; set; }
    public double? MinHeight { get; set; }
    public double? MaxWidth { get; set; }
    public double? MaxHeight { get; set; }
    public double? Margin { get; set; }
    public double? Padding { get; set; }
    public string? Background { get; set; }
    public string? BorderBrush { get; set; }
    public double? BorderThickness { get; set; }
    public double? CornerRadius { get; set; }

    protected static string Length(double value)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(value);
        if (!double.IsFinite(value)) throw new ArgumentOutOfRangeException(nameof(value));
        return FormattableString.Invariant($"{value}px");
    }

    protected string LayoutStyle()
    {
        static string Size(string property, double? value) => value is { } n ? $"{property}:{Length(n)};" : "";
        return "box-sizing:border-box;" + Size("width", Width) + Size("height", Height)
            + Size("min-width", MinWidth) + Size("min-height", MinHeight)
            + Size("max-width", MaxWidth) + Size("max-height", MaxHeight)
            + Size("padding", Padding) + Size("margin", Margin) + Size("border-radius", CornerRadius)
            + (Background is null ? "" : $"background:{Background};")
            + (BorderThickness is null && BorderBrush is null ? "" :
                $"border:{Length(BorderThickness ?? 1)} solid {BorderBrush ?? "currentColor"};");
    }

    protected Node Box(NodeList children, string layout = "") => Apply(new Div
    {
        Style = layout + LayoutStyle(), Children = children
    }, "fl-" + GetType().Name);

    protected T Host<T>(T panel) where T : Native.Control
    {
        panel.Id = Id;
        panel.Class = Class;
        panel.Ref = Ref;
        panel.AriaLabel = AriaLabel;
        panel.Attributes = Attributes;
        panel.Style = LayoutStyle() + Style.Text;
        return panel;
    }
}

public abstract partial class Panel : LayoutControl
{
    public NodeList Children { get; set; } = [];
    protected Panel(params Node[] children) => Children = new NodeList(children);
}

public sealed partial class StackPanel : Panel
{
    public StackPanel(params Node[] children) : base(children) { }
    public Orientation Orientation { get; set; } = Orientation.Vertical;
    public double Spacing { get; set; }
    protected override Node Build() => Host(new Native.StackPanel
    {
        Children = Children, Orientation = Orientation, Spacing = Spacing
    });
}

public sealed partial class WrapPanel : Panel
{
    public string? ItemsStretch { get; set; }
    public double? ItemSpacing { get; set; }
    public double? LineSpacing { get; set; }
    public WrapPanel(params Node[] children) : base(children) { }
    public Orientation Orientation { get; set; } = Orientation.Horizontal;
    public double Spacing { get; set; }
    public double? ItemWidth { get; set; }
    public double? ItemHeight { get; set; }

    protected override Node Build()
    {
        var nodes = Children;
        if (ItemWidth.HasValue || ItemHeight.HasValue)
        {
            var size = (ItemWidth is { } w ? $"width:{Length(w)};" : "")
                + (ItemHeight is { } h ? $"height:{Length(h)};" : "");
            nodes = [.. Children.Select(n => new Div { Style = size, Key = n.Key, Children = [n] })];
        }
        return Host(new Native.WrapPanel { Children = nodes, Orientation = Orientation, Spacing = Spacing });
    }
}

/// <summary>Reuse a set of children with different native layout strategies.</summary>
public sealed partial class LayoutPanel : Panel
{
    public LayoutPanel(params Node[] children) : base(children) { }
    public Func<NodeList, Node>? Layout { get; set; }
    protected override Node Build() => Box([Layout?.Invoke(Children) ?? new StackPanel { Children = Children }]);
}

public sealed partial class Canvas : Panel
{
    public Canvas(params Node[] children) : base(children) { }
    public static T SetPosition<T>(T child, double? left = null, double? top = null,
        double? right = null, double? bottom = null) where T : Node =>
        Native.Canvas.SetPosition(child, left, top, right, bottom);

    protected override Node Build() => Host(new Native.Canvas { Children = Children });
}

public sealed partial class RelativePanel : Panel
{
    public RelativePanel(params Node[] children) : base(children) { }
    protected override Node Build() => Host(new Native.RelativePanel { Children = Children });

    public static T SetLeftOf<T>(T child, Node other) where T : Node => Native.RelativePanel.SetLeftOf(child, other);
    public static T SetRightOf<T>(T child, Node other) where T : Node => Native.RelativePanel.SetRightOf(child, other);
    public static T SetAbove<T>(T child, Node other) where T : Node => Native.RelativePanel.SetAbove(child, other);
    public static T SetBelow<T>(T child, Node other) where T : Node => Native.RelativePanel.SetBelow(child, other);
    public static T SetAlignLeftWith<T>(T child, Node other) where T : Node => Native.RelativePanel.SetAlignLeftWith(child, other);
    public static T SetAlignRightWith<T>(T child, Node other) where T : Node => Native.RelativePanel.SetAlignRightWith(child, other);
    public static T SetAlignTopWith<T>(T child, Node other) where T : Node => Native.RelativePanel.SetAlignTopWith(child, other);
    public static T SetAlignBottomWith<T>(T child, Node other) where T : Node => Native.RelativePanel.SetAlignBottomWith(child, other);
    public static T SetAlignHorizontalCenterWith<T>(T child, Node other) where T : Node => Native.RelativePanel.SetAlignHorizontalCenterWith(child, other);
    public static T SetAlignVerticalCenterWith<T>(T child, Node other) where T : Node => Native.RelativePanel.SetAlignVerticalCenterWith(child, other);
    public static T SetAlignLeftWithPanel<T>(T child, bool value = true) where T : Node => Native.RelativePanel.SetAlignLeftWithPanel(child, value);
    public static T SetAlignRightWithPanel<T>(T child, bool value = true) where T : Node => Native.RelativePanel.SetAlignRightWithPanel(child, value);
    public static T SetAlignTopWithPanel<T>(T child, bool value = true) where T : Node => Native.RelativePanel.SetAlignTopWithPanel(child, value);
    public static T SetAlignBottomWithPanel<T>(T child, bool value = true) where T : Node => Native.RelativePanel.SetAlignBottomWithPanel(child, value);
    public static T SetAlignHorizontalCenterWithPanel<T>(T child, bool value = true) where T : Node => Native.RelativePanel.SetAlignHorizontalCenterWithPanel(child, value);
    public static T SetAlignVerticalCenterWithPanel<T>(T child, bool value = true) where T : Node => Native.RelativePanel.SetAlignVerticalCenterWithPanel(child, value);
}

public sealed partial class Viewbox : LayoutControl
{
    public Viewbox(Node? child = null) => Child = child;
    public Node? Child { get; set; }
    public Native.ViewboxStretch Stretch { get; set; } = Native.ViewboxStretch.Uniform;
    protected override Node Build() => Host(new Native.Viewbox { Child = Child, Stretch = Stretch });
}
