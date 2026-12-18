using AwAUI.UI;
using AwAUI;
using UI = AwAUI.UI;
using Source = AwA.FluentUI.AnimatedVisualSource;

namespace AwA.FluentUI.Gallery;

internal static class VisualExamples
{
    static readonly string Icon = System.IO.Path.Combine(AppContext.BaseDirectory, "Shell", "Assets", "AppIcon-192.png");
    static Div Row(params Node[] nodes) => new() { Style = "display:flex;align-items:center;gap:18px;flex-wrap:wrap;", Children = [..nodes] };

    public static IEnumerable<GalleryEntry> All()
    {
        yield return new("图标", "FontIcon", "通过字形编码和字号显示系统字体图标。", () => Row(new FontIcon("\uE713"), new FontIcon("\uE713"){Size=32}, new FontIcon("\uE713"){Size=48}), "new FontIcon(\"\\uE713\") { Size = 32 }");
        yield return new("图标", "SymbolIcon", "选择系统符号。将指针停在图标上可查看名称。", () => Row(Enum.GetNames<Symbol>().Select(name => new AwAUI.Controls.ToolTip { Key=name, Content=name, Children=[new Div { Children=[new SymbolIcon(Enum.Parse<Symbol>(name)) {AriaLabel=name}] }] } as Node).ToArray()), "new SymbolIcon(Symbol.Accept)");
        yield return new("图标", "PathIcon", "缩放矢量路径，图形颜色跟随主题。", () => new PathIcon("M2 12L9 19L22 5L20 3L9 15L4 10Z"){Size=44,Foreground="var(--aw-accent)"}, "new PathIcon(\"M2 12L9 19L22 5L20 3L9 15L4 10Z\") { Size = 44 }");
        yield return new("图标", "IconSourceElement", "从可复用的图标源创建独立的原生节点。", () => Row(new IconSourceElement(new SymbolIconSource(Symbol.Calendar)), new IconSourceElement(new FontIconSource("\uE8D4"))), "new IconSourceElement(new SymbolIconSource(Symbol.Calendar))");
        yield return new("图标", "BitmapIcon", "比较单色与原始颜色。", () => Row(new BitmapIcon(ImageSource.FromFile(Icon)){Size=48},new BitmapIcon(ImageSource.FromFile(Icon)){Size=48,ShowAsMonochrome=false}), "new BitmapIcon(ImageSource.FromFile(\"icon.png\")) { Size = 48 }");
        yield return new("图标", "ImageIcon", "保留图像颜色的图标。", () => new ImageIcon(ImageSource.FromFile(Icon)){Size=48}, "new ImageIcon(ImageSource.FromFile(\"icon.png\"))");
        yield return new("媒体", "Image", "适应容器并保留图像宽高比。", () => new Image(ImageSource.FromFile(Icon)){Width=100,Alt="Gallery"}, "new Image(ImageSource.FromFile(\"image.png\")) { Width = 100 }");
        yield return new("媒体", "BitmapImage", "从本地图片创建可复用的位图源。", () => new Image(new BitmapImage(Icon)){Width=80,Alt="Gallery"}, "new Image(new BitmapImage(\"image.png\"))");
        yield return new("媒体", "SvgImageSource", "从矢量图像源加载并缩放图形。", () => new Image(new SvgImageSource("data:image/svg+xml;base64," + Convert.ToBase64String(System.Text.Encoding.UTF8.GetBytes("<svg xmlns='http://www.w3.org/2000/svg' width='96' height='96'><circle cx='48' cy='48' r='40' fill='#0078d4'/><path stroke='white' fill='none' stroke-width='6' d='M25 48 L42 65 L70 32'/></svg>")))) {Width=96,Alt="已完成"}, "new Image(new SvgImageSource(\"check.svg\"))");
        yield return new("媒体", "PersonPicture", "头像、姓名首字母、群组与未读数。", () => Row(new PersonPicture("Ada Lovelace"),new PersonPicture("徐") {BadgeNumber=3}, new PersonPicture{IsGroup=true},new PersonPicture{ProfilePicture=ImageSource.FromFile(Icon)}), "new PersonPicture(\"Ada Lovelace\") { BadgeNumber = 3 }");
        yield return new("动画", "AnimatedIcon", "悬停、按下或单击按钮，观察每种图标的不同状态。", () => Row(Enum.GetValues<Source>().Where(s=>s!=Source.LottieLogo1).Select(Trigger).ToArray()), "var icon = new AnimatedIcon(AnimatedVisualSource.AnimatedSettingsVisualSource);\nicon.SetState(\"PointerOver\");");
        yield return new("动画", "AnimatedVisualPlayer", "播放、暂停、继续或倒放 Gallery 的矢量动画。", Player, "new AnimatedVisualPlayer { AutoPlay = true, IsLooping = true }");
        yield return new("动画", "CopyFeedbackIcon", "单击图标播放复制完成的确认动效。", () => Trigger(Source.AnimatedCopyVisualSource), "var icon = new CopyFeedbackIcon();\nicon.ShowCopied();");
        yield return new("设计", "DesignResourceTable", "切换主题查看 WinUI 画笔的实际颜色。", () => new DesignResourceTable(), "new DesignResourceTable()");
        yield return new("设计", "ThemeShadow", "对比不同高度对应的阴影。", () => Row(new ThemeShadow{Elevation=4,Content="4 px"},new ThemeShadow{Elevation=12,Content="12 px"},new ThemeShadow{Elevation=24,Content="24 px"}), "new ThemeShadow { Elevation = 16, Content = \"内容\" }");
        yield return new("设计", "RadialGradientBrush", "使用多个渐变色标和可调焦点。", () => new RadialGradientBrush { Style="width:260px;height:140px",CenterX=.3f,CenterY=.2f }, "new RadialGradientBrush { CenterX = .3f, CenterY = .2f, Style = \"width:260px;height:140px\" }");
        yield return new("设计", "SystemBackdropElement", "对比四种应用内背景材质。", () => Row(Enum.GetValues<BackdropKind>().Select(k=>new SystemBackdropElement{Key=k,Kind=k,Content=k.ToString()} as Node).ToArray()), "new SystemBackdropElement { Kind = BackdropKind.Acrylic, Content = \"Acrylic\" }");
        yield return new("设计", "SolidColorBrush", "为主题资源或字面颜色填充背景。", () => Row(
            new SolidColorBrush("var(--aw-accent)") { Content = "强调色", Style = "width:120px;height:64px" },
            new SolidColorBrush("#4576e8") { Content = "#4576e8", Style = "width:120px;height:64px" },
            new SolidColorBrush(ThemeResources.Brush("SystemFillColorSuccessBrush")) { Content = "成功", Style = "width:120px;height:64px" }),
            "new SolidColorBrush(\"#4576e8\") { Content = \"#4576e8\" }");
        yield return new("设计", "LinearGradientBrush", "旋转线性渐变并调整色标顺序。", () => Row(
            new LinearGradientBrush { Style = "width:150px;height:80px", EndPoint = new Point(1, 0) },
            new LinearGradientBrush { Style = "width:150px;height:80px", GradientStops = [new("#fce100",0), new("#e81123",1)] }),
            "new LinearGradientBrush { GradientStops = [new(\"#fce100\", 0), new(\"#e81123\", 1)] }");
        yield return new("设计", "AcrylicBrush", "对比不同着色不透明度的半透明材质。", () => Row(new AcrylicBrush{TintOpacity=.5f,Style="width:120px;height:70px"},new AcrylicBrush{TintColor="#8b5cf6",TintOpacity=.7f,Style="width:120px;height:70px"}),
            "new AcrylicBrush { TintColor = \"#8b5cf6\", TintOpacity = .7 }");
        yield return new("设计", "MicaBackdrop", "使用 Mica 材质承载内容。", () => new MicaBackdrop().ToElement(), "new MicaBackdrop()");
        yield return new("设计", "DesktopAcrylicBackdrop", "使用桌面亚克力材质承载内容。", () => new DesktopAcrylicBackdrop("#0f6cbd", .6).ToElement(), "new DesktopAcrylicBackdrop(\"#0f6cbd\", .6)");
        yield return new("设计", "Style", "复用一组声明，并覆盖单个属性。", () => Row(
            new Border { Child = new Text("强调文本"), Style = new Style(new Setter("color","var(--aw-accent)"), new Setter("font-weight","600")).ToCss() },
            new Border { Child = new Text("辅助文本"), Style = new Style(new Setter("color","var(--aw-text-muted)")).ToCss() }),
            "var style = new Style(new Setter(\"color\", \"var(--aw-accent)\"));\nstyle.ApplyTo(title);");
        yield return new("设计", "ResourceDictionary", "在局部作用域覆盖主题资源并让子项读取。", () =>
        {
            var resources = new ResourceDictionary { ["BrandTint"] = "#0f6cbd", ["BrandRadius"] = "8px" };
            return new ResourceScope(resources) { Content = new Border { Child = new Text("局部主题资源"), Style = "background:var(--BrandTint);color:white;border-radius:var(--BrandRadius);padding:10px 14px" } };
        }, "var resources = new ResourceDictionary { [\"BrandTint\"] = \"#0f6cbd\" };\nnew ResourceScope(resources) { Content = view }");
        yield return new("设计", "HorizontalAlignment", "对比四种水平对齐与三种垂直对齐。", () => new Grid(
            Grid.At(new Border { Child = new Text("Left"), Style = "text-align:left;border:1px solid var(--aw-border)" }, 0, 0),
            Grid.At(new Border { Child = new Text("Center"), Style = "text-align:center;border:1px solid var(--aw-border)" }, 0, 1),
            Grid.At(new Border { Child = new Text("Right"), Style = "text-align:right;border:1px solid var(--aw-border)" }, 1, 0),
            Grid.At(new Border { Child = new Text("Stretch"), Style = "text-align:justify;border:1px solid var(--aw-border)" }, 1, 1))
            { RowDefinitions = "Auto,Auto", ColumnDefinitions = "1*,1*", RowSpacing = 8, ColumnSpacing = 8 },
            "layout.Align(child, HorizontalAlignment.Center, VerticalAlignment.Top);");
    }

    static Node Trigger(Source source)
    {
        var icon = new AnimatedIcon(source) {Size=30};
        var toggle = AnimatedVisual.Load(source).Markers.Keys.Any(k=>k.StartsWith("NormalOffTo"));
        var on = false;
        void Show(string state) => icon.SetState(state + (toggle ? on ? "On" : "Off" : ""));
        return new UI.Button
        {
            AriaLabel=source.ToString(), Class="fw-motion-trigger", Children=[icon],
            OnPointerEnter=_=>Show("PointerOver"), OnPointerLeave=_=>Show("Normal"),
            OnPointerDown=_=>Show("Pressed"), OnPointerUp=_=>Show("PointerOver"),
            OnClick=_=> { on=!on; if (source==Source.AnimatedCopyVisualSource) icon.SetState("Copied"); else Show("PointerOver"); }
        };
    }

    static Node Player()
    {
        var visual = new AnimatedVisualPlayer();
        return Row(visual, new Button("播放"){OnClick=_=>visual.Play()}, new Button("暂停"){OnClick=_=>visual.Pause()},
            new Button("继续"){OnClick=_=>visual.Resume()}, new Button("倒放"){OnClick=_=>visual.Play(1,0)});
    }
}
