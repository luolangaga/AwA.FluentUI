using Avalonia.Headless;
using System.Runtime.InteropServices;
using Avalonia.Headless.XUnit;
using Xunit;
using global::Avalonia;
using global::Avalonia.Media.Imaging;

namespace AwA.FluentUI.Avalonia.Tests;

public sealed class VideoFramePresenterTests
{
    [AvaloniaFact]
    public void PresenterCopiesTheBottomRowAndReusesTheCompositedBitmap()
    {
        var presenter = new VideoFramePresenter();
        byte[] colors =
        [
            0, 0, 255, 255, 0, 0, 255, 255, 0, 0, 255, 255,
            255, 0, 0, 255, 255, 0, 0, 255, 255, 0, 0, 255,
        ];
        presenter.Present(new DecodedVideoFrame(3, 2, TimeSpan.Zero, colors));
        var image = Assert.IsType<WriteableBitmap>(presenter.Source);
        Assert.Equal(new PixelSize(3, 2), image.PixelSize);
        using (var locked = image.Lock())
        {
            var first = new byte[12];
            var last = new byte[12];
            Marshal.Copy(locked.Address, first, 0, 12);
            Marshal.Copy(IntPtr.Add(locked.Address, locked.RowBytes), last, 0, 12);
            Assert.Equal(colors[..12], first);
            Assert.Equal(colors[12..], last);
        }
        presenter.Present(new DecodedVideoFrame(3, 2, TimeSpan.FromMilliseconds(40), colors));
        Assert.Same(image, presenter.Source);
        Assert.Throws<ArgumentException>(() => presenter.Present(new DecodedVideoFrame(3, 3, TimeSpan.Zero, colors)));
        Assert.Same(image, presenter.Source);
        presenter.Clear();
        Assert.Null(presenter.Source);
    }

    [AvaloniaFact]
    public void VideoSurfaceShowsBothHalvesAndDoesNotOccludeAvaloniaOverlays()
    {
        var presenter = new VideoFramePresenter { Stretch = global::Avalonia.Media.Stretch.Fill };
        presenter.Present(new DecodedVideoFrame(2, 2, TimeSpan.Zero,
        [
            0, 0, 255, 255, 0, 0, 255, 255,
            255, 0, 0, 255, 255, 0, 0, 255,
        ]));
        var overlay = new global::Avalonia.Controls.Border
        {
            Height = 24, VerticalAlignment = global::Avalonia.Layout.VerticalAlignment.Bottom,
            Background = global::Avalonia.Media.Brushes.Lime,
        };
        var window = new global::Avalonia.Controls.Window
        {
            Width = 200, Height = 128,
            Content = new global::Avalonia.Controls.Grid { Children = { presenter, overlay } },
        };
        window.Show();
        try
        {
            window.UpdateLayout();
            using var capture = window.CaptureRenderedFrame();
            Assert.NotNull(capture);
            using var pixels = capture.Lock();
            Assert.Equal((255, 0, 0), Pixel(20, 16));
            var lowerVideo = Pixel(20, 91);
            Assert.True(lowerVideo.B > 190 && lowerVideo.R < 65 && lowerVideo.G == 0, $"Missing lower video pixels: {lowerVideo}");
            Assert.Equal((0, 255, 0), Pixel(20, 116));

            (int R, int G, int B) Pixel(int x, int y)
            {
                var bytes = new byte[4];
                Marshal.Copy(IntPtr.Add(pixels.Address, y * pixels.RowBytes + 4 * x), bytes, 0, 4);
                return pixels.Format == global::Avalonia.Platform.PixelFormat.Bgra8888
                    ? (bytes[2], bytes[1], bytes[0]) : (bytes[0], bytes[1], bytes[2]);
            }
        }
        finally { window.Close(); }
    }
}