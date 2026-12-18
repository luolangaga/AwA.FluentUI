using System.Globalization;
using System.Security;
using AwAUI.Controls;
using AwAUI.Svg;
using AwAUI.UI;
using NativeImage = AwAUI.UI.Image;

namespace AwA.FluentUI;

public abstract partial class IconElement : Control
{
    public float Size { get; set; } = 20;
    public string Foreground { get; set; } = "currentColor";
    public bool MirroredWhenRightToLeft { get; set; }
    protected T Icon<T>(T node, string extra = "") where T : ElementNode
    {
        node.Style = FormattableString.Invariant($"width:{Size}px;height:{Size}px;color:{Foreground};{extra}");
        return Apply(node, MirroredWhenRightToLeft ? "fw-visual fw-mirror" : "fw-visual");
    }
}

public partial class FontIcon : IconElement
{
    public FontIcon(string glyph = "") => Glyph = glyph;
    public string Glyph { get; set; }
    public string FontFamily { get; set; } = "'Segoe Fluent Icons','Segoe MDL2 Assets'";
    public int FontWeight { get; set; } = 400;
    protected override Node Build() => Icon(new Text(Glyph), FormattableString.Invariant(
        $"font-family:{FontFamily};font-size:{Size}px;line-height:{Size}px;font-weight:{FontWeight};text-align:center;"));
}

public sealed partial class SymbolIcon(Symbol symbol = Symbol.Accept) : IconElement
{
    public Symbol Symbol { get; set; } = symbol;
    protected override Node Build() => Icon(new Text(char.ConvertFromUtf32((int)Symbol)), FormattableString.Invariant(
        $"font-family:'Segoe Fluent Icons','Segoe MDL2 Assets';font-size:{Size}px;line-height:{Size}px;text-align:center;"));
}

public sealed partial class PathIcon(string data = "") : IconElement
{
    public string Data { get; set; } = data;
    public string ViewBox { get; set; } = "0 0 24 24";
    protected override Node Build() => Icon(new Svg(SvgDocument.Parse(
        $"<svg xmlns='http://www.w3.org/2000/svg' viewBox='{SecurityElement.Escape(ViewBox)}'><path fill='currentColor' d='{SecurityElement.Escape(Data)}'/></svg>")));
}

public sealed record BitmapImage(string UriSource)
{
    public bool AutoPlay { get; init; } = true;
    public int? DecodePixelWidth { get; init; }
    public int? DecodePixelHeight { get; init; }
    public string? DecodePixelType { get; init; }
    public static implicit operator ImageSource(BitmapImage value) => ImageSource.FromUri(value.UriSource);
}

public sealed record SvgImageSource(string UriSource)
{
    public double? RasterizePixelWidth { get; init; }
    public double? RasterizePixelHeight { get; init; }
    public static implicit operator ImageSource(SvgImageSource value) => ImageSource.FromUri(value.UriSource);
}

public partial class ImageIcon(ImageSource? source = null) : IconElement
{
    public ImageSource? Source { get; set; } = source;
    protected override Node Build() => Icon(new NativeImage { Source = Source, Alt = AriaLabel ?? "" }, "object-fit:contain;");
}

public sealed partial class BitmapIcon(ImageSource? source = null) : ImageIcon(source)
{
    public bool ShowAsMonochrome { get; set; } = true;
    protected override Node Build() => Icon(new NativeImage { Source = Source, Alt = AriaLabel ?? "" },
        ShowAsMonochrome ? "object-fit:contain;filter:grayscale(1);" : "object-fit:contain;");
}

public abstract record IconSource
{
    public abstract IconElement Create();
}

public sealed record SymbolIconSource(Symbol Symbol) : IconSource { public override IconElement Create() => new SymbolIcon(Symbol); }
public sealed record FontIconSource(string Glyph) : IconSource { public override IconElement Create() => new FontIcon(Glyph); }
public sealed record PathIconSource(string Data) : IconSource { public override IconElement Create() => new PathIcon(Data); }
public sealed record ImageIconSource(ImageSource Source) : IconSource { public override IconElement Create() => new ImageIcon(Source); }
public sealed record BitmapIconSource(ImageSource Source) : IconSource { public override IconElement Create() => new BitmapIcon(Source); }

public sealed partial class IconSourceElement(IconSource source) : Control
{
    public IconSource IconSource { get; set; } = source;
    protected override Node Build() => Apply(new Div { Children = [IconSource.Create()] }, "fw-visual");
}

public enum Stretch { None, Fill, Uniform, UniformToFill }

public sealed partial class Image(ImageSource? source = null) : Control
{
    public ImageSource? Source { get; set; } = source;
    public string Alt { get; set; } = "";
    public float? Width { get; set; }
    public float? Height { get; set; }
    public Stretch Stretch { get; set; } = Stretch.Uniform;
    protected override Node Build() => Apply(new NativeImage
    {
        Source = Source, Alt = Alt, Width = Width, Height = Height,
        Style = "object-fit:" + (Stretch switch { Stretch.None => "none", Stretch.Fill => "fill", Stretch.UniformToFill => "cover", _ => "contain" })
    }, "fw-image");
}

public sealed partial class PersonPicture(string displayName = "") : Control
{
    public string DisplayName { get; set; } = displayName;
    public string? Initials { get; set; }
    public bool IsGroup { get; set; }
    public ImageSource? ProfilePicture { get; set; }
    public float Size { get; set; } = 48;
    public int BadgeNumber { get; set; }
    public string? BadgeGlyph { get; set; }

    public static string GetInitials(string name)
    {
        var parts = name.Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        if (parts.Length == 0) return "";
        var first = StringInfo.GetNextTextElement(parts[0]);
        var last = parts.Length > 1 ? StringInfo.GetNextTextElement(parts[^1]) : "";
        return (first + last).ToUpperInvariant();
    }

    protected override Node Build()
    {
        var initials = Initials ?? GetInitials(DisplayName);
        Node portrait = IsGroup ? new FontIcon("\uE716") { Size = Size / 2 }
            : ProfilePicture != null ? new NativeImage { Width = Size, Height = Size, Source = ProfilePicture, Alt = DisplayName, Style = "border-radius:50%;object-fit:cover" }
            : initials.Length > 0 ? new Text(initials) : new FontIcon("\uE77B") { Size = Size / 2 };
        var badge = BadgeNumber > 0 ? new Text(BadgeNumber > 99 ? "99+" : BadgeNumber.ToString()) as Node
            : BadgeGlyph != null ? new FontIcon(BadgeGlyph) { Size = Size / 4 } : null;
        var node = Apply(new Div
        {
            Style = FormattableString.Invariant($"width:{Size}px;height:{Size}px;font-size:{Size * .42f}px"),
            Children = [portrait, badge == null ? null : new Div { Class = "fw-person-badge", Children = [badge] }]
        }, "fw-person");
        node.AriaLabel ??= DisplayName;
        return node;
    }
}
