using System;
using System.Collections.Generic;
using System.Linq;
using AwAUI;
using AwAUI.Controls.Primitives;
using AwAUI.Graphics;
using AwAUI.UI;
using PopupParts = AwAUI.Controls.Primitives.Popover;
using UIAction = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.FluentUI;

public sealed partial class InkToolbar : Component
{
    readonly State<InkToolbarTool> _active = new(InkToolbarTool.BallpointPen);
    readonly Dictionary<InkToolbarTool, InkToolSettings> _tools = new()
    {
        [InkToolbarTool.BallpointPen] = new(InkToolbarTool.BallpointPen, "#000000", 2),
        [InkToolbarTool.FountainPen] = new(InkToolbarTool.FountainPen, "#000000", 3),
        [InkToolbarTool.Pencil] = new(InkToolbarTool.Pencil, "#000000", 4),
        [InkToolbarTool.Highlighter] = new(InkToolbarTool.Highlighter, "#ffe600", 16),
        [InkToolbarTool.Eraser] = new(InkToolbarTool.Eraser, "#000000", 8)
    };
    readonly State<int> _revision = new(0);
    readonly InkToolbarToolButton[] _defaults = [new InkToolbarBallpointPenButton(), new InkToolbarPencilButton(), new InkToolbarHighlighterButton(), new InkToolbarEraserButton()];
    InkCanvas? _bound;
    public InkCanvas? TargetInkCanvas { get; set; }
    public bool InitialControls { get; set; } = true;
    public Side ButtonFlyoutPlacement { get; set; } = Side.Bottom;
    public IReadOnlyList<InkToolbarToolButton> Children { get; set; } = [];
    public Action<InkToolbarTool>? ActiveToolChanged { get; set; }
    public InkToolbarTool ActiveTool
    {
        get => _active.Value;
        set
        {
            if (value == _active.Peek()) return;
            _active.Value = value;
            TargetInkCanvas?.UpdateDefaultDrawingAttributes(_tools[value]);
            ActiveToolChanged?.Invoke(value);
        }
    }

    public InkToolSettings GetSettings(InkToolbarTool tool) => _tools[tool];
    public void Configure(InkToolSettings settings)
    {
        _tools[settings.Tool] = settings;
        if (settings.Tool == _active.Peek()) TargetInkCanvas?.UpdateDefaultDrawingAttributes(settings);
        _revision.Value = _revision.Peek() + 1;
    }

    protected override void OnUnmount() => _bound?.UpdateDefaultDrawingAttributes();

    protected override Node Build()
    {
        _ = _revision.Value;
        if (_bound != TargetInkCanvas) _bound?.UpdateDefaultDrawingAttributes();
        _bound = TargetInkCanvas;
        _bound?.UpdateDefaultDrawingAttributes(_tools[ActiveTool]);
        var row = new Div { Role = Role.Group, AriaLabel = "墨迹工具", Style = "display:flex;flex-direction:row;gap:4px;flex-wrap:wrap;" };
        foreach (var button in InitialControls ? _defaults.Concat(Children) : Children) row.Children.Add(button.Render(this));
        return row;
    }
}

public partial class InkToolbarToolButton : Component
{
    // Microsoft WinUI palette as used in WinUIonWeb's inkToolbarVisuals.ts.
    static readonly string[] PenColors = ["#000000", "#ffffff", "#d1d3d4", "#a7a9ac", "#808285", "#58595b", "#b31564", "#e61b1b", "#ff5500", "#ffaa00", "#ffce00", "#ffe600", "#a2e61b", "#26e600", "#008055", "#00aacc", "#004de6", "#3d00b8", "#6600cc", "#600080", "#f7d7c4", "#bb9167", "#8e562e", "#613d30", "#ff80ff", "#ffc680", "#ffff80", "#80ff9e", "#80d6ff", "#bcb3ff"];
    static readonly string[] HighlightColors = ["#ffe600", "#26e600", "#44c8f5", "#ec008c", "#ff5500", "#6600cc"];
    static readonly string[] Glyphs = ["\uE76D", "\uEDFB", "\uED63", "\uE7E6", "\uE75C"];
    static readonly string[] Fills = ["\uE88F", "\uF0C7", "\uF0C6", "\uE891", ""];
    static readonly string[] Labels = ["圆珠笔", "钢笔", "铅笔", "荧光笔", "橡皮擦"];
    readonly State<bool> _expanded = new(false);
    public InkToolbarTool ToolKind { get; set; }
    public InkToolbar? Owner { get; set; }
    public string? AriaLabel { get; set; }

    protected override Node Build() => Owner is { } toolbar ? Render(toolbar) : new Div();

    internal Node Render(InkToolbar toolbar)
    {
        int index = (int)ToolKind;
        bool active = toolbar.ActiveTool == ToolKind;
        var settings = toolbar.GetSettings(ToolKind);
        var icon = new Div { Style = "width:16px;height:16px;position:relative;pointer-events:none;font-family:'Segoe Fluent Icons','Segoe MDL2 Assets';font-size:16px;" };
        if (Fills[index].Length > 0) icon.Children.Add(new UIText(Fills[index]) { Style = $"position:absolute;left:0;top:0;color:{settings.Color};" });
        icon.Children.Add(new UIText(Glyphs[index]) { Style = "position:absolute;left:0;top:0;" });
        if (active) icon.Children.Add(new UIText("\uE70D") { Style = "position:absolute;bottom:-9px;left:4px;font-size:8px;color:var(--aw-accent);" });
        return new PopupParts.Root
        {
            Key = ToolKind.ToString(), Open = active && _expanded.Value,
            OnOpenChange = open =>
            {
                if (open && !active) { toolbar.ActiveTool = ToolKind; _expanded.Value = false; }
                else _expanded.Value = open;
            },
            Children = [
                new PopupParts.Trigger
                {
                    Class = active ? "fl-media-tool selected" : "fl-media-tool",
                    Attributes = new() { ["aria-label"] = AriaLabel ?? Labels[index], ["aria-pressed"] = active ? "true" : "false" },
                    Children = [icon]
                },
                new PopupParts.Portal { Children = [new PopupParts.Content
                {
                    Side = toolbar.ButtonFlyoutPlacement, SideOffset = 6, Class = "fl-ink-options",
                    Children = [Options(toolbar, settings)]
                }] }
            ]
        };
    }

    Node Options(InkToolbar toolbar, InkToolSettings settings)
    {
        if (ToolKind == InkToolbarTool.Eraser) return new UIAction
        {
            Class = "fl-media-tool", Style = "width:auto;padding:0 12px;", Children = [new UIText("擦除所有墨迹")],
            OnClick = _ => { toolbar.TargetInkCanvas?.Clear(); _expanded.Value = false; }
        };
        bool highlighter = ToolKind == InkToolbarTool.Highlighter;
        var swatches = new Div { Style = "display:flex;flex-direction:row;flex-wrap:wrap;width:312px;" };
        foreach (var color in highlighter ? HighlightColors : PenColors)
            swatches.Children.Add(new UIAction
            {
                AriaLabel = color, Class = "fl-media-tool", Style = "width:52px;height:52px;",
                OnClick = _ => toolbar.Configure(settings with { Color = color }),
                Children = [new Div { Style = $"width:36px;height:36px;border-radius:18px;background:{color};border:1px solid #80808066;" +
                    (settings.Color == color ? "box-shadow:0 0 0 2px var(--aw-surface),0 0 0 4px var(--aw-accent);" : "") }]
            });
        return new Div
        {
            Style = "display:flex;flex-direction:column;gap:8px;", Children = [
                new UIText("颜色") { Style = "font-weight:600;" }, swatches,
                new UIText($"大小   {settings.Width:0} px") { Style = "font-weight:600;" },
                new DrawingSurface(ctx =>
                {
                    var box = ctx.ContentBox;
                    var path = new PathBuilder();
                    path.MoveTo(box.Left + 24, box.Top + 42);
                    path.CubicTo(new(box.Left + 106, box.Top - 20), new(box.Right - 106, box.Top + 82), new(box.Right - 24, box.Top + 20));
                    if (Color.TryParse(settings.Color, out var color)) ctx.DrawingContext.StrokePath(path.ToPath(), color.WithAlpha(highlighter ? .32f : 1), new Stroke(settings.Width, StrokeCap.Round, StrokeJoin.Round));
                }) { Width = 296, Height = 62, ClipToBounds = true },
                new AwAUI.Controls.Slider { AriaLabel = "大小", Minimum = highlighter ? 12 : 1, Maximum = highlighter ? 64 : 24,
                    Value = settings.Width, ValueChanged = v => toolbar.Configure(settings with { Width = (float)v }) }
            ]
        };
    }
}

public sealed partial class InkToolbarBallpointPenButton : InkToolbarToolButton { public InkToolbarBallpointPenButton() => ToolKind = InkToolbarTool.BallpointPen; }
public sealed partial class InkToolbarFountainPenButton : InkToolbarToolButton { public InkToolbarFountainPenButton() => ToolKind = InkToolbarTool.FountainPen; }
public sealed partial class InkToolbarPencilButton : InkToolbarToolButton { public InkToolbarPencilButton() => ToolKind = InkToolbarTool.Pencil; }
public sealed partial class InkToolbarHighlighterButton : InkToolbarToolButton { public InkToolbarHighlighterButton() => ToolKind = InkToolbarTool.Highlighter; }
public sealed partial class InkToolbarEraserButton : InkToolbarToolButton { public InkToolbarEraserButton() => ToolKind = InkToolbarTool.Eraser; }
