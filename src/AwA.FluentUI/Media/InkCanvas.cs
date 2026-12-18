using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading;
using System.Threading.Tasks;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Platform;
using AwAUI.UI;

namespace AwA.FluentUI;

[Flags]
public enum InkInputDeviceTypes { None = 0, Touch = 1, Pen = 2, Mouse = 4, All = Touch | Pen | Mouse }
public enum InkToolbarTool { BallpointPen, FountainPen, Pencil, Highlighter, Eraser }
public readonly record struct InkPoint(float X, float Y, float Pressure = .5f);
public sealed record InkToolSettings(InkToolbarTool Tool, string Color, float Width);
public sealed record InkStroke(InkToolbarTool Tool, string Color, float Width, IReadOnlyList<InkPoint> Points);

internal sealed record InkDocument(string Format, int Version, List<InkStroke> Strokes);
[JsonSerializable(typeof(InkDocument))]
[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase, UseStringEnumConverter = true)]
internal partial class InkJson : JsonSerializerContext;

/// <summary>Native, pressure-sensitive vector ink. Save files are compatible with winuionweb-ink v1.</summary>
public sealed partial class InkCanvas : Component
{
    readonly Ref<Element> _surface = new();
    readonly List<InkStroke> _strokes = [];
    readonly List<InkPoint> _pending = [];
    InkToolSettings? _settings, _active;
    long? _pointer;
    InkPoint _last;
    int _version;

    public InkInputDeviceTypes InputDeviceTypes { get; set; } = InkInputDeviceTypes.Pen;
    public bool IsInputEnabled { get; set; } = true;
    public string InkColor { get; set; } = "#000000";
    public float StrokeWidth { get; set; } = 4;
    public float Height { get; set; } = 240;
    public string Background { get; set; } = "transparent";
    public string AriaLabel { get; set; } = "Ink canvas";
    public Action<IReadOnlyList<InkStroke>>? StrokesCollected { get; set; }
    public Action<IReadOnlyList<InkStroke>>? StrokesErased { get; set; }
    public Action<int>? StrokesChanged { get; set; }
    public InkCanvas InkPresenter => this;
    public InkCanvas StrokeContainer => this;
    public int StrokeCount => _strokes.Count;
    public void UpdateDefaultDrawingAttributes(InkToolSettings? settings = null) => _settings = settings;
    public InkToolSettings CopyDefaultDrawingAttributes() => _settings ?? new(InkToolbarTool.BallpointPen, InkColor, StrokeWidth);

    public InkStroke[] GetStrokes() => _strokes.Select(s => s with { Points = s.Points.ToArray() }).ToArray();
    public string Save() => JsonSerializer.Serialize(new InkDocument("winuionweb-ink", 1, _strokes), InkJson.Default.InkDocument);
    public Task SaveAsync(Stream output, CancellationToken cancellationToken = default) =>
        JsonSerializer.SerializeAsync(output, new InkDocument("winuionweb-ink", 1, [.. _strokes]), InkJson.Default.InkDocument, cancellationToken);

    public async Task LoadAsync(Stream input, CancellationToken cancellationToken = default)
    {
        using var data = new MemoryStream();
        var buffer = new byte[32768];
        int n;
        while ((n = await input.ReadAsync(buffer, cancellationToken)) != 0)
        {
            if (data.Length + n > 24_000_000) throw new InvalidDataException("Ink document too large.");
            data.Write(buffer, 0, n);
        }
        Replace(JsonSerializer.Deserialize(data.GetBuffer().AsSpan(0, (int)data.Length), InkJson.Default.InkDocument));
    }

    public void Load(string json)
    {
        if (json.Length > 24_000_000) throw new InvalidDataException("Ink document too large.");
        Replace(JsonSerializer.Deserialize(json, InkJson.Default.InkDocument));
    }

    // Validate the entire document before changing the active canvas.
    void Replace(InkDocument? doc)
    {
        if (doc is not { Format: "winuionweb-ink", Version: 1, Strokes.Count: <= 5000 })
            throw new InvalidDataException("Invalid ink document.");
        int points = 0;
        foreach (var s in doc.Strokes)
            if (s is null || !Enum.IsDefined(s.Tool) || s.Tool == InkToolbarTool.Eraser ||
                !TryColor(s.Color, out _) || !(s.Width is >= 1 and <= 100) || s.Points is not { Count: > 0 } ||
                (points += s.Points.Count) > 250000 || s.Points.Any(p => !float.IsFinite(p.X) || !float.IsFinite(p.Y) || p.Pressure is < 0 or > 1))
                throw new InvalidDataException("Invalid ink stroke.");
        Cancel();
        _strokes.Clear();
        _strokes.AddRange(doc.Strokes);
        Commit();
    }

    static bool TryColor(string? value, out Color color)
    {
        if (Color.TryParse(value, out color)) return true;
        if (value is not { Length: > 0 and <= 25 }) return false;
        var named = System.Drawing.Color.FromName(value);
        if (!named.IsKnownColor || named.IsSystemColor) return false;
        color = Color.FromRgba(named.R, named.G, named.B, named.A);
        return true;
    }

    public void Clear()
    {
        Cancel();
        var removed = GetStrokes();
        _strokes.Clear();
        if (removed.Length > 0) StrokesErased?.Invoke(removed);
        Commit();
    }

    public void Undo()
    {
        if (_strokes.Count == 0) return;
        var stroke = _strokes[^1];
        _strokes.RemoveAt(_strokes.Count - 1);
        StrokesErased?.Invoke([stroke]);
        Commit();
    }

    void Commit() { Repaint(); StrokesChanged?.Invoke(_strokes.Count); }
    void Repaint()
    {
        _version++;
        if (_surface.Current is DrawingSurfaceElement surface) surface.InvalidatePaint();
    }

    protected override Node Build() => new DrawingSurface(Paint)
    {
        Ref = _surface, Height = Height, AriaLabel = AriaLabel, PaintVersion = _version,
        Style = $"width:100%;background:{Background};cursor:{(IsInputEnabled ? "crosshair" : "default")};",
        ClipToBounds = true, AlwaysRepaint = false,
        OnPointerDown = Begin, OnPointerMove = Move, OnPointerUp = End,
        OnPointerCancel = e => { if (_pointer == e.PointerId) Cancel(); }
    };

    protected override void OnUnmount() => Cancel();
    void Cancel()
    {
        var captured = _pointer;
        _pointer = null;
        _active = null;
        _pending.Clear();
        if (captured is long id) { _surface.Current?.ReleasePointerCapture(id); Repaint(); }
    }

    static InkPoint Local(PointerEvent e)
    {
        var rect = e.CurrentTarget!.GetBoundingClientRect();
        return new(e.Position.X - rect.Left, e.Position.Y - rect.Top,
            e.PointerType == PointerType.Pen && e.Pressure > 0 ? Math.Min(1, e.Pressure) : .5f);
    }

    void Begin(PointerEvent e)
    {
        var device = e.PointerType switch
        {
            PointerType.Mouse => InkInputDeviceTypes.Mouse, PointerType.Pen => InkInputDeviceTypes.Pen,
            PointerType.Touch => InkInputDeviceTypes.Touch, _ => InkInputDeviceTypes.None
        };
        if (!IsInputEnabled || _pointer.HasValue || (device & InputDeviceTypes) == 0 ||
            (device == InkInputDeviceTypes.Mouse && e.Button != PointerButtons.Left)) return;
        e.PreventDefault();
        _pointer = e.PointerId;
        e.CurrentTarget!.SetPointerCapture(e.PointerId);
        var settings = CopyDefaultDrawingAttributes();
        _active = settings with { Width = float.IsFinite(settings.Width) ? Math.Clamp(settings.Width, 1, 100) : 4 };
        _last = Local(e);
        if (_active.Tool == InkToolbarTool.Eraser) Erase(_last, _last);
        else _pending.Add(_last);
        Repaint();
    }

    void Move(PointerEvent e)
    {
        if (_pointer != e.PointerId || _active is null) return;
        if (!IsInputEnabled) { Cancel(); return; }
        var p = Local(e);
        if (_active.Tool == InkToolbarTool.Eraser) Erase(_last, p);
        else
        {
            if (float.Hypot(p.X - _last.X, p.Y - _last.Y) < .2f) return;
            _pending.Add(p);
            Repaint();
        }
        _last = p;
    }

    void End(PointerEvent e)
    {
        if (_pointer != e.PointerId) return;
        Move(e);
        InkStroke? stroke = _active is { Tool: not InkToolbarTool.Eraser } pen
            ? new(pen.Tool, pen.Color, pen.Width, _pending.ToArray()) : null;
        Cancel();
        if (stroke is null) return;
        _strokes.Add(stroke);
        StrokesCollected?.Invoke([stroke]);
        Commit();
    }

    // Segment/segment test preserves fast eraser swipes between pointer samples.
    public void Erase(InkPoint a, InkPoint b)
    {
        static float Side(InkPoint a, InkPoint b, InkPoint p) => (b.X - a.X) * (p.Y - a.Y) - (b.Y - a.Y) * (p.X - a.X);
        static float Distance(InkPoint p, InkPoint a, InkPoint b)
        {
            float x = b.X - a.X, y = b.Y - a.Y;
            float t = x == 0 && y == 0 ? 0 : Math.Clamp(((p.X - a.X) * x + (p.Y - a.Y) * y) / (x * x + y * y), 0, 1);
            return float.Hypot(p.X - a.X - t * x, p.Y - a.Y - t * y);
        }
        List<InkStroke> removed = [];
        _strokes.RemoveAll(s =>
        {
            float radius = s.Width * .5f + 7;
            var c = s.Points[0];
            foreach (var d in s.Points)
            {
                if (Distance(a, c, d) <= radius || Distance(b, c, d) <= radius || Distance(c, a, b) <= radius ||
                    Distance(d, a, b) <= radius || (Side(c, d, a) * Side(c, d, b) < 0 && Side(a, b, c) * Side(a, b, d) < 0))
                { removed.Add(s); return true; }
                c = d;
            }
            return false;
        });
        if (removed.Count > 0) { StrokesErased?.Invoke(removed); Commit(); }
    }

    void Paint(DrawingSurfacePaintContext context)
    {
        foreach (var stroke in _strokes) Draw(stroke.Tool, stroke.Width, stroke.Color, stroke.Points);
        if (_active is { } pen && _pending.Count > 0) Draw(pen.Tool, pen.Width, pen.Color, _pending);

        void Draw(InkToolbarTool tool, float width, string hex, IReadOnlyList<InkPoint> points)
        {
            var dc = context.DrawingContext;
            Point At(InkPoint p) => new(context.ContentBox.Left + p.X, context.ContentBox.Top + p.Y);
            if (!TryColor(hex, out var color)) color = Color.Black;
            color = color.WithAlpha(color.A * (tool switch { InkToolbarTool.Highlighter => .32f, InkToolbarTool.Pencil => .68f, _ => 1 }));
            var start = At(points[0]);
            if (points.Count == 1) { dc.FillCircle(start, width * .5f, color); return; }
            var path = new PathBuilder();
            path.MoveTo(start.X, start.Y);
            if (tool == InkToolbarTool.Highlighter || points.All(p => p.Pressure == .5f))
            {
                for (int i = 1; i < points.Count; i++) { var pt = At(points[i]); path.LineTo(pt.X, pt.Y); }
                dc.StrokePath(path.ToPath(), color, new Stroke(width, StrokeCap.Round, StrokeJoin.Round));
                return;
            }
            for (int i = 1; i < points.Count; i++)
            {
                var end = At(points[i]);
                var pressure = (points[i - 1].Pressure + points[i].Pressure) * .5f;
                dc.DrawLine(start, end, color, new Stroke(width * (.6f + pressure * .8f), StrokeCap.Round, StrokeJoin.Round));
                start = end;
            }
        }
    }
}
