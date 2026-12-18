using System.Linq;
using System.Runtime.InteropServices;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Xunit;
using global::Avalonia;
using global::Avalonia.Automation;
using global::Avalonia.Automation.Peers;
using global::Avalonia.Controls;
using global::Avalonia.Media;
using global::Avalonia.Platform;
using global::Avalonia.Styling;
using global::Avalonia.Threading;
using global::Avalonia.VisualTree;

namespace AwA.FluentUI.Avalonia.Tests;

public sealed class PersonPictureTests
{
    [Theory]
    [InlineData("  Ada  Byron Lovelace  ", "AL")]
    [InlineData("陈", "陈")]
    [InlineData("👩‍💻  Garcia", "👩‍💻G")]
    [InlineData("e\u0301lodie Durand", "E\u0301D")]
    [InlineData("  ", "")]
    public void InitialsUseWholeGraphemesAndTheOuterNameParts(string name, string expected) =>
        Assert.Equal(expected, PersonPicture.GetInitials(name));

    [AvaloniaFact]
    public void PortraitSizePrioritizesGroupThenImageThenInitialsAndExposesAnImagePeer()
    {
        var picture = new PersonPicture("Ada Lovelace") { BadgeNumber = 121, BadgeGlyph = "!" };
        var window = Show(picture);
        try
        {
            var surface = Part<Border>(picture, "PART_PortraitSurface");
            var badge = Part<Border>(picture, "PART_Badge");
            var label = Part<TextBlock>(picture, "PART_InitialsOrSymbol");
            var badgeText = Part<TextBlock>(picture, "PART_BadgeText");
            var photo = Part<Image>(picture, "PART_ProfilePicture");
            var peer = ControlAutomationPeer.CreatePeerForElement(picture)!;
            Assert.Equal(new Size(48, 48), picture.Bounds.Size);
            Assert.Equal(new CornerRadius(24), surface.CornerRadius);
            Assert.Equal("AL", label.Text);
            Assert.Equal(AutomationControlType.Image, peer.GetAutomationControlType());
            Assert.Equal("Ada Lovelace", peer.GetName());
            Assert.Equal("99+", badgeText.Text);
            Assert.True(badge.Bounds.Width >= 20);
            Assert.Equal(20, badge.Bounds.Height);
            Assert.Equal(50, badge.Bounds.Right);
            Assert.Equal(50, badge.Bounds.Bottom);

            picture.DisplayName = "Grace Hopper";
            Assert.Equal("Grace Hopper", peer.GetName());
            AutomationProperties.SetName(picture, "Engineer");
            Assert.Equal("Engineer", peer.GetName());
            picture.Initials = "RX";
            Assert.Equal("RX", label.Text);
            picture.ProfilePicture = RedImage();
            picture.IsGroup = true;
            Flush(window);
            Assert.False(photo.IsVisible);
            Assert.True(OperatingSystem.IsWindows()
                ? label.IsVisible && label.Text == "\uE716"
                : Part<global::Avalonia.Controls.Shapes.Path>(picture, "PART_PortraitVector").IsVisible);
            picture.IsGroup = false;
            Flush(window);
            Assert.Same(picture.ProfilePicture, photo.Source);
            Assert.True(photo.IsVisible);
            Assert.False(label.IsVisible);
            picture.ProfilePicture = null;
            picture.Initials = "";
            Assert.True(OperatingSystem.IsWindows()
                ? label.IsVisible && label.Text == "\uE77B"
                : Part<global::Avalonia.Controls.Shapes.Path>(picture, "PART_PortraitVector").IsVisible);

            picture.BadgeNumber = 0;
            Assert.Equal("!", badgeText.Text);
            picture.BadgeGlyph = null;
            Assert.False(badge.IsVisible);
            picture.Size = 64;
            Flush(window);
            Assert.Equal(new Size(64, 64), picture.Bounds.Size);
        }
        finally { window.Close(); }
    }

    [AvaloniaFact]
    public void WidePhotoRendersCircularAt200PercentAndBadgeInheritsLiveAccent()
    {
        var picture = new PersonPicture("Photo") { ProfilePicture = RedImage() };
        var window = Show(picture);
        try
        {
            window.SetRenderScaling(2);
            Flush(window);
            Assert.Equal(Stretch.UniformToFill, Part<Image>(picture, "PART_ProfilePicture").Stretch);
            var origin = picture.TranslatePoint(default, window)!.Value;
            using var frame = window.CaptureRenderedFrame();
            Assert.NotNull(frame);
            using var pixels = frame.Lock();
            Color Read(int x, int y)
            {
                var bytes = new byte[4];
                var at = 4 * ((int)Math.Round(origin.X * 2) + x) + pixels.RowBytes * ((int)Math.Round(origin.Y * 2) + y);
                Marshal.Copy(IntPtr.Add(pixels.Address, at), bytes, 0, 4);
                return pixels.Format == PixelFormat.Bgra8888
                    ? Color.FromRgb(bytes[2], bytes[1], bytes[0])
                    : Color.FromRgb(bytes[0], bytes[1], bytes[2]);
            }

            Assert.Equal(Colors.Magenta, Read(48, 48));
            Assert.Equal(Colors.Magenta, Read(48, 4));
            Assert.Equal(Colors.Lime, Read(2, 2));
            Assert.Equal(Colors.Lime, Read(93, 93));

            picture.BadgeNumber = 3;
            var badge = Part<Border>(picture, "PART_Badge");
            var badgeText = Part<TextBlock>(picture, "PART_BadgeText");
            var accent = new SolidColorBrush(Colors.SteelBlue);
            var text = new SolidColorBrush(Colors.WhiteSmoke);
            window.Resources["AccentFillColorDefaultBrush"] = accent;
            window.Resources["TextOnAccentFillColorPrimaryBrush"] = text;
            window.RequestedThemeVariant = ThemeVariant.Dark;
            Flush(window);
            Assert.Same(accent, badge.Background);
            Assert.Same(text, badgeText.Foreground);
        }
        finally { window.Close(); }
    }

    private static DrawingImage RedImage() =>
        new() { Drawing = new GeometryDrawing { Brush = Brushes.Magenta, Geometry = new RectangleGeometry(new Rect(0, 0, 120, 60)) } };

    private static T Part<T>(PersonPicture picture, string name) where T : Control =>
        Assert.Single(picture.GetVisualDescendants().OfType<T>(), control => control.Name == name);

    private static Window Show(PersonPicture picture)
    {
        AwATheme.Install(Application.Current!);
        var window = new Window
        {
            Width = 220, Height = 160, RequestedThemeVariant = ThemeVariant.Light,
            Content = new Grid { Background = Brushes.Lime, Children = { picture } },
        };
        window.Show();
        Flush(window);
        return window;
    }

    private static void Flush(Window window)
    {
        window.UpdateLayout();
        Dispatcher.UIThread.RunJobs();
        window.UpdateLayout();
        Dispatcher.UIThread.RunJobs();
    }
}
