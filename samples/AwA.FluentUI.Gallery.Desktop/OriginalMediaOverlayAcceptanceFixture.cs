using System.Globalization;
using AwAUI.Media;
using AwAUI.UI;

namespace AwA.FluentUI.Gallery;

internal sealed class OriginalMediaOverlayAcceptanceFixture(MediaController controller, string path) : Component
{
    readonly Ref<Element> _section = new();
    readonly State<string> _geometry = new("Media geometry pending");
    IDisposable? _sample;

    protected override Node Build()
    {
        UseEffect(() =>
        {
            _sample = Root?.Clock?.Schedule(TimeSpan.FromMilliseconds(1650), SampleGeometry);
            return () => _sample?.Dispose();
        }, path);
        return new Div
        {
            Ref = _section, Role = Role.Group, AriaLabel = "Overlay muted playback diagnostic",
            Style = "width:720px;display:flex;flex-direction:column;",
            Children =
            [
                new MediaPlayerElement
                {
                    Controller = controller,
                    Source = MediaSource.FromFile(path),
                    AutoPlay = true,
                    Height = 340,
                    AreTransportControlsEnabled = true,
                    TransportControls = new MediaTransportControls
                    {
                        ShowAndHideAutomatically = false, IsVolumeEnabled = false, IsStopButtonVisible = true,
                        IsRepeatButtonVisible = true, IsPlaybackRateButtonVisible = true,
                        IsSkipBackwardButtonVisible = true, IsSkipForwardButtonVisible = true,
                    },
                },
                new Text(_geometry.Value) { Role = Role.Text },
            ],
        };
    }

    void SampleGeometry()
    {
        if (_section.Current is not { } section ||
            WithClass(section, "fl-media-player") is not { } player ||
            (WithClass(player, "fl-media-video-surface") ?? WithClass(player, "aw-video") ??
                WithClass(player, "aw-video-surface")) is not { } video ||
            WithClass(player, "fl-transport-slot") is not { } transport)
        {
            _geometry.Value = "Media geometry could not inspect live layers";
            return;
        }

        var p = player.GetBoundingClientRect();
        var v = video.GetBoundingClientRect();
        var t = transport.GetBoundingClientRect();
        _geometry.Value = string.Create(CultureInfo.InvariantCulture,
            $"Media geometry player {p.Width:F2} {p.Height:F2}; video {v.X-p.X:F2} {v.Y-p.Y:F2} {v.Width:F2} {v.Height:F2}; transport {t.X-p.X:F2} {t.Y-p.Y:F2} {t.Width:F2} {t.Height:F2}");
    }

    static Element? WithClass(Element element, string name)
    {
        if (element.ClassName.Split(' ', StringSplitOptions.RemoveEmptyEntries).Contains(name)) return element;
        foreach (var child in element.Children)
            if (WithClass(child, name) is { } found) return found;
        return null;
    }
}
