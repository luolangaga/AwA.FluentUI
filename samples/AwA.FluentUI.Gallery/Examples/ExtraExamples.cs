using AwAUI;
using AwAUI.Graphics;
using AwAUI.UI;
using AwA.FluentUI.Shapes;
using VectorPath = AwA.FluentUI.Shapes.Path;

namespace AwA.FluentUI.Gallery;

/// <summary>Vector geometry, navigation transitions and the split menu row.</summary>
internal static class ExtraExamples
{
    static Color Hex(string value) => Color.Parse(value);
    static Div Row(params Node[] nodes) => new() { Style = "display:flex;align-items:center;gap:24px;flex-wrap:wrap;", Children = [.. nodes] };

    public static IEnumerable<GalleryEntry> All()
    {
        yield return Entry("形状", "Line", "改变端点查看矢量线条。", () => Row(
            new Line { StartPoint = new(0, 36), EndPoint = new(96, 36), Stroke = Hex("#0078d4"), StrokeThickness = 3, Width = 96, Height = 72 },
            new Line { StartPoint = new(0, 0), EndPoint = new(96, 72), Stroke = Hex("#e81123"), StrokeThickness = 3, Width = 96, Height = 72 },
            new Line { StartPoint = new(0, 72), EndPoint = new(96, 0), Stroke = Hex("#0f7b0f"), StrokeThickness = 3, Width = 96, Height = 72 }),
            "new Line { StartPoint = new(0, 36), EndPoint = new(96, 36), Stroke = Color.Parse(\"#0078d4\"), StrokeThickness = 3 }");

        yield return Entry("形状", "Polyline", "开口折线与闭合多边形的对比。", () => Row(
            new Polyline { Points = [new(0, 72), new(24, 20), new(48, 60), new(72, 10), new(96, 44)], Stroke = Hex("#0078d4"), StrokeThickness = 3, Width = 96, Height = 80 },
            new Polygon { Points = [new(0, 72), new(24, 20), new(48, 60), new(72, 10), new(96, 44)], Stroke = Hex("#8764b8"), StrokeThickness = 2, Fill = Hex("#e8dff7"), Width = 96, Height = 80 }),
            "new Polyline { Points = [new(0, 72), new(24, 20), new(48, 60)], StrokeThickness = 3 }");

        yield return Entry("形状", "Path", "用 SVG 路径数据绘制图标与曲线。", () => Row(
            new VectorPath("M4 16 L16 28 L36 4") { Stroke = Hex("#0f7b0f"), StrokeThickness = 4, Width = 40, Height = 40 },
            new VectorPath("M0 40 C 20 0, 60 80, 80 40") { Stroke = Hex("#0078d4"), StrokeThickness = 3, Width = 80, Height = 80 },
            new VectorPath("M20 4 A 16 16 0 1 1 19.9 4 Z") { Fill = Hex("#fce100"), Width = 40, Height = 40 }),
            "new Path(\"M4 16 L16 28 L36 4\") { StrokeThickness = 4 }");

        yield return Entry("形状", "LineGeometry", "以几何对象描述线段，再交给形状绘制。", () => Row(
            new GeometryShape(new LineGeometry(new(0, 0), new(96, 64))) { Stroke = Hex("#0078d4"), StrokeThickness = 3, Width = 96, Height = 64 },
            new GeometryShape(new LineGeometry(new(0, 64), new(96, 0))) { Stroke = Hex("#e81123"), StrokeThickness = 3, Width = 96, Height = 64 }),
            "new GeometryShape(new LineGeometry(new(0, 0), new(96, 64))) { StrokeThickness = 3 }");

        yield return Entry("形状", "RectangleGeometry", "圆角矩形几何与绝对坐标。", () => Row(
            new GeometryShape(new RectangleGeometry(new(4, 4, 88, 56), 12, 12)) { Fill = Hex("#dff6dd"), Stroke = Hex("#0f7b0f"), StrokeThickness = 1, Width = 96, Height = 64 }),
            "new GeometryShape(new RectangleGeometry(new(4, 4, 88, 56), 12, 12))");

        yield return Entry("形状", "EllipseGeometry", "椭圆与正圆几何。", () => Row(
            new GeometryShape(new EllipseGeometry(new(48, 32), 44, 28)) { Fill = Hex("#deecf9"), Stroke = Hex("#0078d4"), StrokeThickness = 2, Width = 96, Height = 64 },
            new GeometryShape(new EllipseGeometry(new(32, 32), 30, 30)) { Fill = Hex("#fde7e9"), Stroke = Hex("#e81123"), StrokeThickness = 2, Width = 64, Height = 64 }),
            "new GeometryShape(new EllipseGeometry(new(48, 32), 44, 28))");

        yield return Entry("形状", "GeometryGroup", "合并多个几何，切换填充规则。", () => Row(
            new GeometryShape(new GeometryGroup(
                new RectangleGeometry(new(0, 0, 64, 64), 8, 8),
                new EllipseGeometry(new(64, 64), 24, 24)) { FillRule = FillRule.EvenOdd })
            { Fill = Hex("#0078d4"), Width = 96, Height = 96 }),
            "new GeometryShape(new GeometryGroup(new RectangleGeometry(rect), new EllipseGeometry(center, 24, 24)) { FillRule = FillRule.EvenOdd })");

        yield return Entry("导航", "PageTransition", "页面转场预览：选择八种转场并试试前进和返回。",
            () => new PageTransitionPreview(),
            "var frame = new Frame(new Text(\"Page 1\"));\nframe.Navigate(new Text(\"Page 2\"), new DrillInNavigationTransitionInfo());\nframe.GoBack();");

        yield return Entry("导航", "SlideNavigationTransitionInfo", "介绍页与详情页之间使用滑动过渡。", TransitionDemo,
            "frame.Navigate(detail, new SlideNavigationTransitionInfo { Effect = SlideNavigationTransitionEffect.FromRight });");

        yield return Entry("菜单和工具栏", "SplitMenuFlyoutItem", "主区域执行默认命令，箭头展开更多选项。", () => new Div
        {
            Children = [new MenuFlyout("文档", new SplitMenuFlyoutItem("保存", () => { }, new MenuFlyoutItem("另存为"), new MenuFlyoutItem("导出 PDF")))]
        }, "new SplitMenuFlyoutItem(\"保存\", () => Save(), new MenuFlyoutItem(\"另存为\"))");

        foreach (var entry in SourceExamples()) yield return entry;
        foreach (var entry in TransitionExamples()) yield return entry;
        foreach (var entry in ThemingExamples()) yield return entry;
    }


    /// <summary>Icon sources are reusable descriptions; an IconSourceElement projects one into the tree.</summary>
    static IEnumerable<GalleryEntry> SourceExamples()
    {
        yield return Entry("图标", "SymbolIconSource", "把系统符号封装成可复用图标源。",
            () => Row(new IconSourceElement(new SymbolIconSource(Symbol.Calendar)),
                new IconSourceElement(new SymbolIconSource(Symbol.Camera))),
            "new IconSourceElement(new SymbolIconSource(Symbol.Calendar))");
        yield return Entry("图标", "FontIconSource", "用字形与字号定义图标源。",
            () => Row(new IconSourceElement(new FontIconSource("\uE713")),
                new IconSourceElement(new FontIconSource("\uE80F"))),
            "new IconSourceElement(new FontIconSource(\"\\uE713\"))");
        yield return Entry("图标", "PathIconSource", "矢量路径作为图标源，可随主题着色。",
            () => new IconSourceElement(new PathIconSource("M2 12L9 19L22 5L20 3L9 15L4 10Z")),
            "new IconSourceElement(new PathIconSource(\"M2 12L9 19L22 5Z\"))");
        yield return Entry("图标", "ImageIconSource", "从图片创建图标源，保留原始颜色。",
            () => new IconSourceElement(new ImageIconSource(GalleryArt.AppIconSource)),
            "new IconSourceElement(new ImageIconSource(ImageSource.FromFile(\"icon.png\")))");
        yield return Entry("图标", "BitmapIconSource", "位图图标源，可切换单色显示。",
            () => Row(new IconSourceElement(new BitmapIconSource(GalleryArt.AppIconSource)),
                new BitmapIcon(GalleryArt.AppIconSource) { ShowAsMonochrome = false }),
            "new IconSourceElement(new BitmapIconSource(ImageSource.FromFile(\"icon.png\")))");
    }

    /// <summary>Every navigation transition shape, each driving the same two-page frame.</summary>
    static IEnumerable<GalleryEntry> TransitionExamples()
    {
        yield return Entry("导航", "EntranceNavigationTransitionInfo", "页面首次出现时的淡入滑动。",
            () => TransitionDemo(new EntranceNavigationTransitionInfo()),
            "frame.Navigate(page, new EntranceNavigationTransitionInfo());");
        yield return Entry("导航", "DrillInNavigationTransitionInfo", "进入详情页时的钻取过渡。",
            () => TransitionDemo(new DrillInNavigationTransitionInfo()),
            "frame.Navigate(detail, new DrillInNavigationTransitionInfo());");
        yield return Entry("导航", "SuppressNavigationTransitionInfo", "完全没有动画地替换页面。",
            () => TransitionDemo(new SuppressNavigationTransitionInfo()),
            "frame.Navigate(page, new SuppressNavigationTransitionInfo());");
        yield return Entry("导航", "CommonNavigationTransitionInfo", "兼容用法：与入场过渡一致。",
            () => TransitionDemo(new CommonNavigationTransitionInfo()),
            "frame.Navigate(page, new CommonNavigationTransitionInfo());");
        yield return Entry("导航", "ContinuumNavigationTransitionInfo", "兼容用法：以滑动呈现连续导航。",
            () => TransitionDemo(new ContinuumNavigationTransitionInfo()),
            "frame.Navigate(page, new ContinuumNavigationTransitionInfo());");
        yield return Entry("导航", "NavigationThemeTransition", "把默认过渡包装成主题过渡。",
            () => TransitionDemo(new NavigationThemeTransition { DefaultNavigationTransitionInfo = new DrillInNavigationTransitionInfo() }),
            "new NavigationThemeTransition { DefaultNavigationTransitionInfo = new DrillInNavigationTransitionInfo() }");
        yield return Entry("导航", "TransitionCollection", "一组过渡，最后一个生效。",
            () => new Div
            {
                Children = [TransitionDemo(new TransitionCollection([new EntranceNavigationTransitionInfo(), new DrillInNavigationTransitionInfo()]).Effective!)]
            },
            "frame.Navigate(page, new TransitionCollection { new DrillInNavigationTransitionInfo() });");
    }

    static IEnumerable<GalleryEntry> ThemingExamples()
    {
        yield return Entry("设计", "GradientStop", "渐变色标决定颜色与位置。",
            () => new LinearGradientBrush
            {
                Style = "width:220px;height:80px",
                GradientStops = [new GradientStop("#0078d4", 0), new GradientStop("#8764b8", .55), new GradientStop("#e81123", 1)]
            },
            "new LinearGradientBrush { GradientStops = [new(\"#0078d4\", 0), new(\"#e81123\", 1)] }");
        yield return Entry("设计", "Setter", "一条声明，可被多个控件复用。",
            () => Row(
                new Border { Child = new Text("强调"), Style = new Style(new Setter("color", "var(--aw-accent)")).ToCss() },
                new Border { Child = new Text("次要"), Style = new Style(new Setter("color", "var(--aw-text-muted)")).ToCss() }),
            "new Style(new Setter(\"color\", \"var(--aw-accent)\"))");
        yield return Entry("设计", "StaticResource", "用资源键引用主题画笔。",
            () => new Border
            {
                Child = new Text("主题资源"),
                Style = $"background:{new StaticResource("AcrylicInAppFillColorDefaultBrush").Css};padding:12px 16px;border-radius:6px"
            },
            "var brush = new StaticResource(\"TextFillColorPrimaryBrush\").Css;   // var(--TextFillColorPrimaryBrush)");
        yield return Entry("设计", "VerticalAlignment", "垂直方向的对齐方式。",
            () => new Grid(
                Grid.At(new Border { Child = new Text("Top"), Style = "border:1px solid var(--aw-border)" }, 0, 0),
                Grid.At(new Border { Child = new Text("Center"), Style = "border:1px solid var(--aw-border);text-align:center" }, 0, 1),
                Grid.At(new Border { Child = new Text("Bottom"), Style = "border:1px solid var(--aw-border);text-align:right" }, 0, 2))
            { ColumnDefinitions = "1*,1*,1*", ColumnSpacing = 8, RowDefinitions = "80" },
            "new Border { Child = content }.Align(HorizontalAlignment.Center, VerticalAlignment.Center);");
        yield return Entry("设计", "Thickness", "统一描述四边间距。",
            () =>
            {
                var padding = new AwAUI.Platform.Thickness(12, 8, 12, 8);
                return new Border
                {
                    Child = new Text($"padding {padding.Left}/{padding.Top}/{padding.Right}/{padding.Bottom}"),
                    Style = $"padding:{padding.Top}px {padding.Right}px;border:1px solid var(--aw-border);border-radius:6px"
                };
            },
            "var padding = new Thickness(12, 8, 12, 8);   // 左 上 右 下");
        yield return Entry("布局", "ControlTemplate", "把结构模板与控件实例分开。",
            () =>
            {
                var template = new ControlTemplate(owner => new Border
                {
                    Child = new Text("模板内容"),
                    Style = "border:1px dashed var(--aw-border);padding:16px;border-radius:6px"
                });
                var host = new UserControl();
                return new Div { Children = [template.Build(host)] };
            },
            "var template = new ControlTemplate(owner => new Border { Child = content });\nvar node = template.Build(myControl);");
        yield return Entry("集合", "SwipeItem", "在滑动控件上提供带颜色的命令。",
            () => new SwipeControl
            {
                RightItems = [new SwipeItem("删除", () => { }, "#c42b1c"), new SwipeItem("归档", () => { }, "#0078d4")],
                Content = new Border { Child = new Text("向左滑动查看命令"), Style = "padding:16px;border:1px solid var(--aw-border);border-radius:6px" },
                Style = "width:320px"
            },
            "new SwipeControl { RightItems = [new SwipeItem(\"删除\", () => Delete(), \"#c42b1c\")] }");
    }

    static GalleryEntry Entry(string category, string name, string description, Func<Node> create, string code)
        => new(category, name, description, create, code);

    static Node TransitionDemo()
    {
        var detail = new Page(new Text("详情页：这里承载控件文档。") { Class = "gal-muted" }) { Title = "详情" };
        var home = new Page(new Text("介绍页：点击按钮进入详情。") { Class = "gal-muted" }) { Title = "介绍" };
        var frame = new Frame(home) { Transition = NavigationTransition.Entrance };
        return new Div
        {
            Style = "display:flex;flex-direction:column;gap:10px",
            Children = [
                new Div { Style = "display:flex;gap:8px", Children = [
                    new Button("用 DrillIn 进入") { OnClick = _ => frame.Navigate(detail, new DrillInNavigationTransitionInfo()) },
                    new Button("用 Slide 进入") { OnClick = _ => frame.Navigate(detail, new SlideNavigationTransitionInfo { Effect = SlideNavigationTransitionEffect.FromRight }) },
                    new Button("返回") { OnClick = _ => frame.GoBack() }
                ] },
                new Border { Child = frame, Style = "padding:12px;border:1px solid var(--aw-border);border-radius:6px;height:140px" }
            ]
        };
    }

    /// <summary>Same two-page frame, navigating with the transition under test.</summary>
    static Node TransitionDemo(NavigationTransitionInfo info)
    {
        var detail = new Page(new Text("详情页：这里承载控件文档。") { Class = "gal-muted" }) { Title = "详情" };
        var home = new Page(new Text("介绍页：选择下面的按钮应用该过渡。") { Class = "gal-muted" }) { Title = "介绍" };
        var frame = new Frame(home);
        return new Div
        {
            Style = "display:flex;flex-direction:column;gap:10px",
            Children = [
                new Div
                {
                    Style = "display:flex;gap:8px",
                    Children = [
                        new Button("应用过渡") { OnClick = _ => frame.Navigate(detail, info) },
                        new Button("返回") { OnClick = _ => frame.GoBack() }
                    ]
                },
                new Border { Child = frame, Style = "padding:12px;border:1px solid var(--aw-border);border-radius:6px;height:140px" }
            ]
        };
    }
}
