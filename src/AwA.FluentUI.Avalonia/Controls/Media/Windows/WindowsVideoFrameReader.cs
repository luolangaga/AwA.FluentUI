using System.Runtime.InteropServices;
using System.Runtime.Versioning;

namespace AwA.FluentUI.Avalonia;

/// <summary>A CPU video sample. Pixels are tightly packed, top-down BGRA with opaque alpha.</summary>
public sealed record DecodedVideoFrame(int Width, int Height, TimeSpan Timestamp, byte[] Pixels)
{
    public int Stride => checked(Width * 4);
}

/// <summary>
/// Windows Media Foundation video-only decoder. Own it on a dedicated MTA thread and use
/// that same thread for every operation. This does not play audio, schedule frames, or draw UI.
/// </summary>
[SupportedOSPlatform("windows")]
public sealed class WindowsVideoFrameReader : IDisposable
{
    // Windows SDK 10.0.26100 mfapi.h, mfreadwrite.h and mfobjects.h.
    private const uint MediaFoundationVersion = 0x00020070;
    private const uint MediaSource = 0xffffffff;
    private const uint AllStreams = 0xfffffffe;
    private const uint FirstVideo = 0xfffffffc;
    private const uint Error = 0x01, EndOfStream = 0x02, CurrentMediaTypeChanged = 0x20;
    private const ushort VariantI8 = 20, VariantUI8 = 21;
    private const uint Rgb32Format = 22; // D3DFMT_X8R8G8B8
    private const int MaxFrameBytes = 64 * 1024 * 1024;

    private static readonly Guid EnableVideoProcessing = new("fb394f3d-ccf1-42ee-bbb3-f9b845d5681d");
    private static readonly Guid MajorType = new("48eba18e-f8c9-4687-bf11-0a74c9f96a8f");
    private static readonly Guid Subtype = new("f7e34c9a-42e8-4714-b74b-cb29d72c35e5");
    private static readonly Guid Video = new("73646976-0000-0010-8000-00aa00389b71");
    private static readonly Guid Rgb32 = new("00000016-0000-0010-8000-00aa00389b71");
    private static readonly Guid FrameSize = new("1652c33d-d6b2-4012-b834-72030849a37d");
    private static readonly Guid DefaultStride = new("644b4e48-1e02-4516-b0eb-c01ca9d49ac6");
    private static readonly Guid PresentationDuration = new("6c990d33-bb8e-477a-8598-0d5d96fcd88a");
    private static readonly Guid Buffer2D = new("7dc9d5f9-9ed9-44ec-9bbf-0600bb589fbb");

    private readonly int _owner = Environment.CurrentManagedThreadId;
    private nint _reader;
    private int _width, _height, _stride;
    private bool _ended;

    private WindowsVideoFrameReader(nint reader)
    {
        _reader = reader;
        LoadFormat();
        Duration = ReadDuration();
    }

    /// <summary>Media Foundation's presentation duration, or null when the source does not report it.</summary>
    public TimeSpan? Duration { get; }

    /// <summary>Opens a local media file, selecting only the first video stream.</summary>
    public static WindowsVideoFrameReader OpenFile(string path)
    {
        if (!OperatingSystem.IsWindows())
            throw new PlatformNotSupportedException("Media Foundation is available only on Windows.");
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        var fullPath = Path.GetFullPath(path);
        if (!File.Exists(fullPath))
            throw new FileNotFoundException("The video file does not exist.", fullPath);

        Check(CoInitializeEx(0, 0), "CoInitializeEx (requires an MTA thread)");
        var started = false;
        var ownershipTransferred = false;
        nint attributes = 0, reader = 0, mediaType = 0;
        try
        {
            Check(MFStartup(MediaFoundationVersion, 0), "MFStartup");
            started = true;
            Check(MFCreateAttributes(out attributes, 1), "MFCreateAttributes");
            Check(Method<SetUInt32>(attributes, 21)(attributes, in EnableVideoProcessing, 1),
                "Enable Source Reader video processing");
            Check(MFCreateSourceReaderFromURL(fullPath, attributes, out reader), "Open Media Foundation source");
            var select = Method<SetStreamSelection>(reader, 4);
            Check(select(reader, AllStreams, 0), "Disable unneeded streams");
            Check(select(reader, FirstVideo, 1), "Select first video stream");

            Check(MFCreateMediaType(out mediaType), "MFCreateMediaType");
            var setGuid = Method<SetGuid>(mediaType, 24);
            Check(setGuid(mediaType, in MajorType, in Video), "Set video major type");
            Check(setGuid(mediaType, in Subtype, in Rgb32), "Set RGB32 subtype");
            Check(Method<SetCurrentMediaType>(reader, 7)(reader, FirstVideo, 0, mediaType),
                "Negotiate RGB32 decoder output");

            var owner = new WindowsVideoFrameReader(reader);
            reader = 0;
            ownershipTransferred = true; // The owner will balance MFStartup and CoInitializeEx.
            return owner;
        }
        finally
        {
            Release(mediaType);
            Release(reader);
            Release(attributes);
            if (!ownershipTransferred)
            {
                try { if (started) _ = MFShutdown(); }
                finally { CoUninitialize(); }
            }
        }
    }

    /// <summary>Reads the next decoded video frame, or null at end of stream.</summary>
    public DecodedVideoFrame? ReadFrame(CancellationToken cancellationToken = default)
    {
        EnsureUsable();
        if (_ended)
            return null;

        var readSample = Method<ReadSample>(_reader, 9);
        while (true)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var hr = readSample(_reader, FirstVideo, 0, out _, out var flags, out var pts, out var sample);
            try
            {
                Check(hr, "Read decoded video sample");
                if ((flags & Error) != 0)
                    throw new InvalidOperationException("Media Foundation reported a decoder error.");
                if ((flags & CurrentMediaTypeChanged) != 0)
                    LoadFormat();
                _ended = (flags & EndOfStream) != 0;
                if (sample != 0)
                    return DecodeSample(sample, TimeSpan.FromTicks(pts));
                if (_ended)
                    return null;
            }
            finally
            {
                Release(sample);
            }
        }
    }

    /// <summary>Seeks the decoder. The first following sample timestamp may precede the requested time.</summary>
    public void Seek(TimeSpan position)
    {
        EnsureUsable();
        ArgumentOutOfRangeException.ThrowIfLessThan(position, TimeSpan.Zero);
        var format = Guid.Empty;
        var target = new PropVariant { VariantType = VariantI8, Value = position.Ticks };
        Check(Method<SetCurrentPosition>(_reader, 8)(_reader, in format, in target), "Seek video source");
        _ended = false;
    }

    public void Dispose()
    {
        if (_reader == 0)
            return;
        EnsureUsable();
        var reader = _reader;
        _reader = 0;
        try
        {
            Release(reader);
        }
        finally
        {
            try { _ = MFShutdown(); }
            finally { CoUninitialize(); }
        }
    }

    private TimeSpan? ReadDuration()
    {
        var duration = default(PropVariant);
        try
        {
            var hr = Method<GetPresentationAttribute>(_reader, 12)(
                _reader, MediaSource, in PresentationDuration, ref duration);
            // MF_PD_DURATION is a UINT64 in 100 ns units. Negative values also reject
            // unsigned values that cannot be represented by TimeSpan.
            return hr >= 0 && duration.VariantType is (VariantI8 or VariantUI8) && duration.Value >= 0
                ? TimeSpan.FromTicks(duration.Value) : null;
        }
        finally
        {
            if (duration.VariantType != 0)
                _ = PropVariantClear(ref duration);
        }
    }

    private void LoadFormat()
    {
        nint current = 0;
        try
        {
            Check(Method<GetCurrentMediaType>(_reader, 6)(_reader, FirstVideo, out current), "Read RGB32 format");
            Check(Method<GetGuid>(current, 10)(current, in Subtype, out var subtype), "Read decoded pixel format");
            if (subtype != Rgb32)
                throw new NotSupportedException("The decoder changed to a format other than RGB32.");
            Check(Method<GetUInt64>(current, 8)(current, in FrameSize, out var size), "Read decoded frame dimensions");
            var width = checked((int)(size >> 32));
            var height = checked((int)(size & uint.MaxValue));
            if (width <= 0 || height <= 0 || (long)width * height > MaxFrameBytes / 4)
                throw new NotSupportedException("The video frame is empty or exceeds the 64 MiB CPU-frame limit.");

            var hr = Method<GetUInt32>(current, 7)(current, in DefaultStride, out var rawStride);
            var stride = unchecked((int)rawStride);
            if (hr < 0)
                Check(MFGetStrideForBitmapInfoHeader(Rgb32Format, (uint)width, out stride), "Read RGB32 stride");
            if (Math.Abs((long)stride) < width * 4L)
                throw new InvalidOperationException("The decoder reported an invalid RGB32 stride.");

            _width = width;
            _height = height;
            _stride = stride;
        }
        finally
        {
            Release(current);
        }
    }

    private DecodedVideoFrame DecodeSample(nint sample, TimeSpan timestamp)
    {
        nint buffer = 0, buffer2D = 0;
        try
        {
            Check(Method<ConvertToContiguousBuffer>(sample, 41)(sample, out buffer), "Get decoded video buffer");
            var iid = Buffer2D;
            var queryResult = Marshal.QueryInterface(buffer, in iid, out buffer2D);
            var rowBytes = _width * 4;
            var pixels = new byte[rowBytes * _height];
            if (queryResult >= 0 && buffer2D != 0)
            {
                var lockResult = Method<Lock2D>(buffer2D, 3)(buffer2D, out var firstRow, out var signedPitch);
                if (lockResult >= 0)
                {
                    try { CopyRows(firstRow, signedPitch, pixels, rowBytes); }
                    finally { _ = Method<Unlock>(buffer2D, 4)(buffer2D); }
                    return new DecodedVideoFrame(_width, _height, timestamp, pixels);
                }
            }

            Check(Method<LockBuffer>(buffer, 3)(buffer, out var lowestAddress, out _, out var length), "Lock RGB32 buffer");
            try
            {
                var lastRowOffset = (_height - 1L) * Math.Abs((long)_stride);
                if (lastRowOffset + rowBytes > length || lastRowOffset > int.MaxValue)
                    throw new InvalidOperationException("The decoded RGB32 buffer is smaller than its format requires.");
                var firstRow = _stride < 0 ? lowestAddress + (int)lastRowOffset : lowestAddress;
                CopyRows(firstRow, _stride, pixels, rowBytes);
            }
            finally
            {
                _ = Method<Unlock>(buffer, 4)(buffer);
            }
            return new DecodedVideoFrame(_width, _height, timestamp, pixels);
        }
        finally
        {
            Release(buffer2D);
            Release(buffer);
        }
    }

    private void CopyRows(nint scan0, int signedPitch, byte[] pixels, int rowBytes)
    {
        if (scan0 == 0 || Math.Abs((long)signedPitch) < rowBytes ||
            (_height - 1L) * Math.Abs((long)signedPitch) > int.MaxValue)
            throw new InvalidOperationException("The decoder returned an invalid RGB32 scanline.");
        for (var row = 0; row < _height; row++)
            Marshal.Copy(scan0 + (row * signedPitch), pixels, row * rowBytes, rowBytes);
        // RGB32 is BGRX; the unused byte must be normalized for composited BGRA.
        for (var i = 3; i < pixels.Length; i += 4)
            pixels[i] = 255;
    }

    private void EnsureUsable()
    {
        ObjectDisposedException.ThrowIf(_reader == 0, this);
        if (_owner != Environment.CurrentManagedThreadId)
            throw new InvalidOperationException("Use the video decoder on its original MTA thread.");
    }

    private static void Check(int hr, string operation)
    {
        if (hr < 0)
            throw new COMException($"{operation} failed (0x{hr:X8}).", hr);
    }

    private static void Release(nint value)
    {
        if (value != 0)
            _ = Marshal.Release(value);
    }

    private static T Method<T>(nint instance, int slot) where T : Delegate =>
        Marshal.GetDelegateForFunctionPointer<T>(Marshal.ReadIntPtr(Marshal.ReadIntPtr(instance), slot * IntPtr.Size));

    [StructLayout(LayoutKind.Explicit, Size = 24)]
    private struct PropVariant
    {
        [FieldOffset(0)] public ushort VariantType;
        [FieldOffset(8)] public long Value;
    }

    [UnmanagedFunctionPointer(CallingConvention.StdCall)] private delegate int SetUInt32(nint self, in Guid key, uint value);
    [UnmanagedFunctionPointer(CallingConvention.StdCall)] private delegate int SetGuid(nint self, in Guid key, in Guid value);
    [UnmanagedFunctionPointer(CallingConvention.StdCall)] private delegate int GetUInt32(nint self, in Guid key, out uint value);
    [UnmanagedFunctionPointer(CallingConvention.StdCall)] private delegate int GetUInt64(nint self, in Guid key, out ulong value);
    [UnmanagedFunctionPointer(CallingConvention.StdCall)] private delegate int GetGuid(nint self, in Guid key, out Guid value);
    [UnmanagedFunctionPointer(CallingConvention.StdCall)] private delegate int SetStreamSelection(nint self, uint stream, int selected);
    [UnmanagedFunctionPointer(CallingConvention.StdCall)] private delegate int GetCurrentMediaType(nint self, uint stream, out nint type);
    [UnmanagedFunctionPointer(CallingConvention.StdCall)] private delegate int SetCurrentMediaType(nint self, uint stream, nint reserved, nint type);
    [UnmanagedFunctionPointer(CallingConvention.StdCall)] private delegate int SetCurrentPosition(nint self, in Guid format, in PropVariant position);
    [UnmanagedFunctionPointer(CallingConvention.StdCall)] private delegate int ReadSample(nint self, uint stream, uint controlFlags,
        out uint actualStream, out uint flags, out long pts, out nint sample);
    [UnmanagedFunctionPointer(CallingConvention.StdCall)] private delegate int GetPresentationAttribute(
        nint self, uint stream, in Guid key, ref PropVariant value);
    [UnmanagedFunctionPointer(CallingConvention.StdCall)] private delegate int ConvertToContiguousBuffer(nint self, out nint buffer);
    [UnmanagedFunctionPointer(CallingConvention.StdCall)] private delegate int LockBuffer(nint self, out nint data, out uint capacity, out uint length);
    [UnmanagedFunctionPointer(CallingConvention.StdCall)] private delegate int Lock2D(nint self, out nint firstRow, out int signedPitch);
    [UnmanagedFunctionPointer(CallingConvention.StdCall)] private delegate int Unlock(nint self);

    [DllImport("ole32.dll", ExactSpelling = true)] private static extern int CoInitializeEx(nint reserved, uint flags);
    [DllImport("ole32.dll", ExactSpelling = true)] private static extern void CoUninitialize();
    [DllImport("ole32.dll", ExactSpelling = true)] private static extern int PropVariantClear(ref PropVariant value);
    [DllImport("mfplat.dll", ExactSpelling = true)] private static extern int MFStartup(uint version, uint flags);
    [DllImport("mfplat.dll", ExactSpelling = true)] private static extern int MFShutdown();
    [DllImport("mfplat.dll", ExactSpelling = true)] private static extern int MFCreateAttributes(out nint attributes, uint capacity);
    [DllImport("mfplat.dll", ExactSpelling = true)] private static extern int MFCreateMediaType(out nint mediaType);
    [DllImport("mfplat.dll", ExactSpelling = true)] private static extern int MFGetStrideForBitmapInfoHeader(uint format, uint width, out int stride);
    [DllImport("mfreadwrite.dll", ExactSpelling = true, CharSet = CharSet.Unicode)]
    private static extern int MFCreateSourceReaderFromURL(string url, nint attributes, out nint reader);
}
