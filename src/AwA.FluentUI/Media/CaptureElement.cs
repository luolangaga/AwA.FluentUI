using AwAUI;
using AwAUI.Graphics;
using AwAUI.Media;
using AwAUI.UI;

namespace AwA.FluentUI;

/// <summary>Push fresh, owned bitmaps to publish. Release the camera when cancellation is requested.</summary>
public delegate Task CaptureSource(Action<Bitmap> publish, CancellationToken cancellationToken);

/// <summary>Native live preview. Only one not-yet-presented frame is retained when the camera outruns the UI.</summary>
public sealed partial class CaptureElement : Component
{
    readonly Ref<Element> _surface = new();
    Bitmap? _preview;
    public CaptureSource? Source { get; set; }
    public float Height { get; set; } = 280;
    public VideoStretch Stretch { get; set; } = VideoStretch.Uniform;
    public Action<Exception>? PreviewFailed { get; set; }
    public Action? PreviewStarted { get; set; }
    public string AriaLabel { get; set; } = "相机预览";

    public Bitmap? CaptureFrame()
    {
        if (_preview == null) return null;
        var snapshot = new Bitmap(_preview.Size, _preview.Format);
        _preview.CopyTo(snapshot);
        return snapshot;
    }

    protected override Node Build()
    {
        UseEffect(Attach, Source);
        return new DrawingSurface(Paint)
        {
            Ref = _surface, Height = Height, AriaLabel = AriaLabel, ClipToBounds = true,
            Style = "width:100%;background:#000;", AlwaysRepaint = true
        };
    }

    Action? Attach()
    {
        var source = Source;
        if (source is null) return null;
        var dispatcher = Root?.Host?.Dispatcher;
        var cancellation = new CancellationTokenSource();
        var token = cancellation.Token;
        Bitmap? pending = null;
        void Publish(Bitmap bitmap)
        {
            if (token.IsCancellationRequested) { bitmap.Dispose(); return; }
            var previous = Interlocked.Exchange(ref pending, bitmap);
            if (previous != null) { previous.Dispose(); return; }
            if (dispatcher != null) dispatcher.Post(Display);
            else Display();
        }
        void Display()
        {
            using var frame = Interlocked.Exchange(ref pending, null);
            if (frame == null || token.IsCancellationRequested || !IsMounted) return;
            bool first = _preview == null;
            if (_preview == null || _preview.Size != frame.Size || _preview.Format != frame.Format)
                _preview = new Bitmap(frame.Size, frame.Format);
            frame.CopyTo(_preview);
            Repaint();
            if (first) PreviewStarted?.Invoke();
        }
        async Task Run()
        {
            try { await source(Publish, token).ConfigureAwait(false); }
            catch (OperationCanceledException) when (token.IsCancellationRequested) { }
            catch (Exception ex)
            {
                void Fail() { if (IsMounted && !token.IsCancellationRequested) { _preview = null; Repaint(); PreviewFailed?.Invoke(ex); } }
                if (dispatcher != null) dispatcher.Post(Fail);
                else Fail();
            }
        }
        var task = Run();
        return () =>
        {
            cancellation.Cancel();
            _ = task.ContinueWith(_ => cancellation.Dispose(), TaskScheduler.Default);
            Interlocked.Exchange(ref pending, null)?.Dispose();
            // Recorded native display lists may still own the last displayed bitmap.
            _preview = null;
            Repaint();
        };
    }

    void Repaint() => (_surface.Current as DrawingSurfaceElement)?.InvalidatePaint();
    void Paint(DrawingSurfacePaintContext ctx)
    {
        if (_preview is not { } bitmap) return;
        var b = ctx.ContentBox;
        float sx = b.Width / bitmap.Width, sy = b.Height / bitmap.Height;
        var scale = Stretch switch { VideoStretch.None => 1, VideoStretch.UniformToFill => Math.Max(sx, sy), _ => Math.Min(sx, sy) };
        float w = bitmap.Width * scale, h = bitmap.Height * scale;
        ctx.DrawingContext.DrawImage(bitmap, Stretch == VideoStretch.Fill ? b : new Rect(b.Left + (b.Width - w) / 2, b.Top + (b.Height - h) / 2, w, h));
    }
}
