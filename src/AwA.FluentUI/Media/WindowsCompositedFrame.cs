namespace AwA.FluentUI.WindowsMedia;

internal sealed record DecodedVideoFrame(int Width, int Height, TimeSpan Timestamp, byte[] Pixels)
{
    public int Stride => checked(Width * 4);
}
