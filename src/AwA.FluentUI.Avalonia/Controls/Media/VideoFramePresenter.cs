using System.Runtime.InteropServices;
using global::Avalonia;
using global::Avalonia.Controls;
using global::Avalonia.Media;
using global::Avalonia.Media.Imaging;
using global::Avalonia.Platform;
using global::Avalonia.Threading;
using global::Avalonia.VisualTree;

namespace AwA.FluentUI.Avalonia;

/// <summary>
/// Draws a decoded BGRA video frame into Avalonia's visual tree. This control never creates
/// a native child window, so neighboring or overlapping controls use ordinary Avalonia layout.
/// It does not schedule frames or decode audio.
/// </summary>
public sealed class VideoFramePresenter : Image
{
    private WriteableBitmap? _bitmap;
    internal event EventHandler? FrameInvalidated;

    public VideoFramePresenter() => Stretch = Stretch.Uniform;

    /// <summary>Copies all rows synchronously on the UI thread; caller retains the frame.</summary>
    public void Present(DecodedVideoFrame frame)
    {
        Dispatcher.UIThread.VerifyAccess();
        ArgumentNullException.ThrowIfNull(frame);
        if (frame.Width <= 0 || frame.Width > int.MaxValue / 4 || frame.Height <= 0 || frame.Pixels is null ||
            (long)frame.Width * 4 * frame.Height != frame.Pixels.LongLength)
            throw new ArgumentException("Expected tightly packed BGRA32 pixels matching the frame dimensions.", nameof(frame));

        var size = new PixelSize(frame.Width, frame.Height);
        var current = _bitmap;
        var replacement = current is null || current.PixelSize != size;
        var target = replacement ? new WriteableBitmap(size, new Vector(96, 96), PixelFormat.Bgra8888, AlphaFormat.Opaque) : current!;
        try
        {
            using var pixels = target.Lock();
            if (pixels.RowBytes < frame.Stride)
                throw new InvalidOperationException("Avalonia framebuffer row is too short.");
            for (int y = 0; y < frame.Height; y++)
                Marshal.Copy(frame.Pixels, y * frame.Stride, IntPtr.Add(pixels.Address, y * pixels.RowBytes), frame.Stride);
        }
        catch
        {
            if (replacement) target.Dispose();
            throw;
        }

        if (replacement)
        {
            _bitmap = target;
            SetCurrentValue(SourceProperty, target);
            current?.Dispose();
        }
        InvalidateVisual();
        FrameInvalidated?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>Releases the owned frame image and leaves the presenter empty.</summary>
    public void Clear()
    {
        Dispatcher.UIThread.VerifyAccess();
        SetCurrentValue(SourceProperty, null);
        _bitmap?.Dispose();
        _bitmap = null;
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        Clear();
        base.OnDetachedFromVisualTree(e);
    }
}