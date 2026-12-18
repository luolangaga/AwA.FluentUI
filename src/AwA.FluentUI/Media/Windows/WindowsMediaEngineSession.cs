using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Runtime.InteropServices.Marshalling;
using System.Runtime.Versioning;

#if AWA_ORIGINAL_MEDIA
namespace AwA.FluentUI.WindowsMedia;
#else
namespace AwA.FluentUI.Avalonia;
#endif

[SupportedOSPlatform("windows")]
internal sealed class WindowsMediaEngineSession : IDisposable
{
    // Windows SDK 10.0.26100: mfmediaengine.h, mfobjects.h, wincodec.h.
    private static readonly Guid EngineFactory = new("b44392da-499b-446b-a4cb-005fead0e6d5");
    private static readonly Guid EngineFactoryInterface = new("4d645ace-26aa-4688-9be1-df3516990b93");
    private static readonly Guid CallbackAttribute = new("c60381b8-83a4-41f8-a3d0-de05076849a9");
    private static readonly Guid VideoOutputFormat = new("5066893c-8cf9-42bc-8b8a-472212e52726");
    private static readonly Guid MediaEngineEx = new("83015ead-b1e6-40d0-a98a-37145ffe1ad1");
    private static readonly Guid WicFactory = new("cacaf262-9370-4615-a13b-9f5539da4c0a");
    private static readonly Guid WicFactoryInterface = new("ec5ec8a9-c395-4314-9c77-54d7a935ff70");
    private static readonly Guid WicBgra = new("6fddc324-4e03-4bfe-b185-3d77768dc90f");

    private static readonly StrategyBasedComWrappers CallbackWrappers = new();
    internal const string NotifyInterfaceId = "fee7c112-e776-42b5-9bbf-0048524e2bd5";
    private static readonly Guid NotifyInterface = new(NotifyInterfaceId);
    private readonly AwAMediaEngineNotify _events = new();
    private nint _engine, _url, _bitmap, _sourceStream, _byteStream;
    private bool _com, _mf;
    private int _width, _height;
    private long? _seekFrameTimestamp;

    private WindowsMediaEngineSession() { }

    public static WindowsMediaEngineSession OpenFile(string path)
    {
        if (!File.Exists(path))
            throw new FileNotFoundException("The media file does not exist.", path);
        var session = new WindowsMediaEngineSession();
        try { session.Open(path); return session; }
        catch { session.Dispose(); throw; }
    }

    public int ReadyState => Method<GetUInt16>(_engine, 14)(_engine);
    public bool HasAudio => Method<GetBool>(_engine, 39)(_engine) != 0;
    public bool HasVideo => Method<GetBool>(_engine, 38)(_engine) != 0;
    public bool HasEnded => Method<GetBool>(_engine, 27)(_engine) != 0;
    public bool IsSeeking => Method<GetBool>(_engine, 15)(_engine) != 0;
    public long SeekCompletions => _events.SeekCompletions;
    public TimeSpan? Duration => ConvertTime(Method<GetDouble>(_engine, 19)(_engine));
    public TimeSpan? Position => ConvertTime(Method<GetDouble>(_engine, 16)(_engine));

    public void Play() => Check(Method<Call>(_engine, 32)(_engine), "Play");
    public void Pause() => Check(Method<Call>(_engine, 33)(_engine), "Pause");
    internal void SetPlaybackRate(double rate) => Check(Method<SetDouble>(_engine, 24)(_engine, rate), "SetPlaybackRate");
    internal void SetLooping(bool loop) => Check(Method<SetBool>(_engine, 31)(_engine, loop ? 1 : 0), "SetLoop");
    public void Seek(TimeSpan position)
    {
        _seekFrameTimestamp = null;
        Check(Method<SetDouble>(_engine, 17)(_engine, position.TotalSeconds), "SetCurrentTime");
    }
    public void CheckEvents() => _events.CheckError();

    private static TimeSpan? ConvertTime(double seconds)
    {
        if (!double.IsFinite(seconds) || seconds < 0 || seconds >= TimeSpan.MaxValue.TotalSeconds)
            return null;
        return TimeSpan.FromSeconds(seconds);
    }

    public void SetMix(bool muted, double volume)
    {
        if (muted)
        {
            Check(Method<SetBool>(_engine, 35)(_engine, 1), "SetMuted(true)");
            Check(Method<SetDouble>(_engine, 37)(_engine, 0), "SetVolume(0)");
            if (Method<GetBool>(_engine, 34)(_engine) == 0 || Method<GetDouble>(_engine, 36)(_engine) != 0)
                throw new InvalidOperationException("Media Engine failed to confirm mute and zero volume.");
        }
        else
        {
            // Unmuting is an explicit caller request. Audio and video remain on the same engine.
            Check(Method<SetDouble>(_engine, 37)(_engine, volume), "Set media volume");
            Check(Method<SetBool>(_engine, 35)(_engine, 0), "Unmute media");
        }
    }

    private void Open(string path)
    {
        Check(CoInitializeEx(0, 0), "CoInitializeEx (MTA)");
        _com = true;
        Check(MFStartup(0x00020070, 0), "MFStartup");
        _mf = true;
        nint attributes = 0, factory = 0, unknown = 0, callback = 0;
        try
        {
            // The generated COM callable wrapper has a static vtable, so
            // this callback works in trimmed Native AOT as well as JIT mode.
            unknown = CallbackWrappers.GetOrCreateComInterfaceForObject(_events, CreateComInterfaceFlags.None);
            Check(Method<QueryInterface>(unknown, 0)(unknown, in NotifyInterface, out callback), "Query IMFMediaEngineNotify");
            Check(MFCreateAttributes(out attributes, 2), "MFCreateAttributes");
            Check(Method<SetUnknown>(attributes, 27)(attributes, in CallbackAttribute, callback), "Set engine notify");
            Check(Method<SetUInt32>(attributes, 21)(attributes, in VideoOutputFormat, 87), "Set DXGI_FORMAT_B8G8R8A8_UNORM");
            Check(CoCreateInstance(in EngineFactory, 0, 1, in EngineFactoryInterface, out factory), "Create IMFMediaEngineClassFactory");
            // No HWND/visual: this is frame-server mode. Engine handles audio and the media clock.
            Check(Method<CreateEngine>(factory, 3)(factory, 0, attributes, out _engine), "Create frame-server engine");
            SetMix(muted: true, volume: 0);
            OpenSource(path);
            SetMix(muted: true, volume: 0);
        }
        finally
        {
            Release(factory);
            Release(attributes);
            Release(callback);
            Release(unknown);
        }
    }

    private void OpenSource(string path)
    {
        var fileUri = new Uri(path);
        if (!path.Contains('#') && !path.Contains('%'))
        {
            // Keep the native URI path used for tested English and Unicode filenames.
            _url = Marshal.StringToBSTR(fileUri.GetComponents(UriComponents.AbsoluteUri, UriFormat.SafeUnescaped));
            Check(Method<SetSource>(_engine, 6)(_engine, _url), "SetSource");
            Check(Method<Call>(_engine, 12)(_engine), "Load");
            return;
        }

        // These characters are literal filesystem data, not URL fragments/escape sequences.
        // Open the actual UTF-16 filename first. The BSTR is now only the stream's URL hint.
        Check(SHCreateStreamOnFileEx(path, 0x40, 0, 0, 0, out _sourceStream), "Open literal media filename");
        Check(MFCreateMFByteStreamOnStream(_sourceStream, out _byteStream), "Wrap local media stream");
        _url = Marshal.StringToBSTR(fileUri.AbsoluteUri);
        nint engineEx = 0;
        try
        {
            var iid = MediaEngineEx;
            Check(Marshal.QueryInterface(_engine, in iid, out engineEx), "Query IMFMediaEngineEx");
            Check(Method<SetSourceFromStream>(engineEx, 45)(engineEx, _byteStream, _url), "SetSourceFromByteStream");
        }
        finally { Release(engineEx); }
    }

    public void PumpSeekVideo()
    {
        if (Method<VideoTick>(_engine, 44)(_engine, out long timestamp) == 0 && !IsSeeking)
            _seekFrameTimestamp = timestamp;
    }

    public DecodedVideoFrame? TryGetFrame()
    {
        // The engine can require frame ticks to finalize a seek; poll through the
        // transition but never publish a pending or stale pre-seek sample.
        if (IsSeeking || ReadyState < 2)
            return null;
        int tick;
        long timestamp;
        if (_seekFrameTimestamp is { } seekFrameTimestamp)
        {
            _seekFrameTimestamp = null;
            timestamp = seekFrameTimestamp;
            tick = 0;
        }
        else
            tick = Method<VideoTick>(_engine, 44)(_engine, out timestamp);
        if (IsSeeking || ReadyState < 2)
            return null;
        Check(tick, "OnVideoStreamTick");
        if (tick != 0)
            return null;

        EnsureBitmap();
        var source = new NormalizedRect(0, 0, 1, 1);
        var destination = new PixelRect(0, 0, _width, _height);
        var border = new Argb(0, 0, 0, 255);
        var transfer = Method<TransferFrame>(_engine, 43)(_engine, _bitmap, in source, in destination, in border);
        Check(transfer, "TransferVideoFrame to WIC");
        if (transfer != 0)
            return null;
        var bytes = new byte[_width * _height * 4];
        var pin = GCHandle.Alloc(bytes, GCHandleType.Pinned);
        try
        {
            var copy = Method<CopyPixels>(_bitmap, 7)(_bitmap, 0, (uint)(_width * 4), (uint)bytes.Length, pin.AddrOfPinnedObject());
            Check(copy, "CopyPixels from WIC");
            if (copy != 0)
                return null;
        }
        finally { pin.Free(); }
        for (int i = 3; i < bytes.Length; i += 4)
            bytes[i] = 255;
        return new DecodedVideoFrame(_width, _height, TimeSpan.FromTicks(timestamp), bytes);
    }

    private void EnsureBitmap()
    {
        Check(Method<GetVideoSize>(_engine, 40)(_engine, out uint nativeWidth, out uint nativeHeight), "GetNativeVideoSize");
        if (nativeWidth == 0 || nativeHeight == 0)
            throw new InvalidOperationException("Media Engine reported an empty video frame.");
        // Preserve native resolution for typical video; cap unusually large CPU frames at 64 MiB.
        double scale = Math.Min(1, Math.Min(8192d / Math.Max(nativeWidth, nativeHeight),
            Math.Sqrt(16777216d / ((double)nativeWidth * nativeHeight))));
        int width = Math.Max(1, (int)(nativeWidth * scale));
        int height = Math.Max(1, (int)(nativeHeight * scale));
        if (_bitmap != 0 && width == _width && height == _height)
            return;
        Check(CoCreateInstance(in WicFactory, 0, 1, in WicFactoryInterface, out nint factory), "Create IWICImagingFactory");
        nint bitmap = 0;
        try
        {
            Check(Method<CreateBitmap>(factory, 17)(factory, (uint)width, (uint)height, in WicBgra, 2, out bitmap), "Create WIC bitmap");
            Release(_bitmap);
            _bitmap = bitmap;
            bitmap = 0;
            _width = width;
            _height = height;
        }
        finally { Release(bitmap); Release(factory); }
    }

    public void Dispose()
    {
        try
        {
            if (_engine != 0)
            {
                _ = Method<Call>(_engine, 42)(_engine); // Shutdown
                Release(_engine);
                _engine = 0;
            }
        }
        finally
        {
            Release(_bitmap);
            _bitmap = 0;
            Release(_byteStream);
            _byteStream = 0;
            Release(_sourceStream);
            _sourceStream = 0;
            if (_url != 0)
            {
                Marshal.FreeBSTR(_url);
                _url = 0;
            }
            GC.KeepAlive(_events);
            if (_mf) { _ = MFShutdown(); _mf = false; }
            if (_com) { CoUninitialize(); _com = false; }
        }
    }

    private static void Release(nint pointer)
    {
        if (pointer != 0) _ = Method<ReleaseReference>(pointer, 2)(pointer);
    }

    [UnmanagedFunctionPointer(CallingConvention.StdCall)]
    private delegate int QueryInterface(nint instance, in Guid iid, out nint result);
    [UnmanagedFunctionPointer(CallingConvention.StdCall)]
    private delegate uint ReleaseReference(nint instance);

    private static T Method<T>(nint instance, int slot) where T : Delegate =>
        Marshal.GetDelegateForFunctionPointer<T>(Marshal.ReadIntPtr(Marshal.ReadIntPtr(instance), slot * IntPtr.Size));

    private static void Check(int hr, string operation)
    {
        if (hr < 0)
            throw new COMException($"{operation} failed (HRESULT 0x{hr:X8}).", hr);
    }

    [StructLayout(LayoutKind.Sequential)]
    private readonly struct NormalizedRect(float left, float top, float right, float bottom)
    { public readonly float Left = left, Top = top, Right = right, Bottom = bottom; }
    [StructLayout(LayoutKind.Sequential)]
    private readonly struct PixelRect(int left, int top, int right, int bottom)
    { public readonly int Left = left, Top = top, Right = right, Bottom = bottom; }
    [StructLayout(LayoutKind.Sequential)]
    private readonly struct Argb(byte blue, byte green, byte red, byte alpha)
    { public readonly byte Blue = blue, Green = green, Red = red, Alpha = alpha; }

    [UnmanagedFunctionPointer(CallingConvention.StdCall)] private delegate int Call(nint self);
    [UnmanagedFunctionPointer(CallingConvention.StdCall)] private delegate int GetBool(nint self);
    [UnmanagedFunctionPointer(CallingConvention.StdCall)] private delegate ushort GetUInt16(nint self);
    [UnmanagedFunctionPointer(CallingConvention.StdCall)] private delegate double GetDouble(nint self);
    [UnmanagedFunctionPointer(CallingConvention.StdCall)] private delegate int SetBool(nint self, int value);
    [UnmanagedFunctionPointer(CallingConvention.StdCall)] private delegate int SetDouble(nint self, double value);
    [UnmanagedFunctionPointer(CallingConvention.StdCall)] private delegate int SetSource(nint self, nint url);
    [UnmanagedFunctionPointer(CallingConvention.StdCall)] private delegate int SetSourceFromStream(nint self, nint stream, nint url);
    [UnmanagedFunctionPointer(CallingConvention.StdCall)] private delegate int GetVideoSize(nint self, out uint width, out uint height);
    [UnmanagedFunctionPointer(CallingConvention.StdCall)] private delegate int VideoTick(nint self, out long pts);
    [UnmanagedFunctionPointer(CallingConvention.StdCall)] private delegate int TransferFrame(
        nint self, nint bitmap, in NormalizedRect source, in PixelRect destination, in Argb border);
    [UnmanagedFunctionPointer(CallingConvention.StdCall)] private delegate int CreateEngine(nint self, uint flags, nint attributes, out nint engine);
    [UnmanagedFunctionPointer(CallingConvention.StdCall)] private delegate int SetUnknown(nint self, in Guid key, nint value);
    [UnmanagedFunctionPointer(CallingConvention.StdCall)] private delegate int SetUInt32(nint self, in Guid key, uint value);
    [UnmanagedFunctionPointer(CallingConvention.StdCall)] private delegate int CreateBitmap(
        nint self, uint width, uint height, in Guid format, int cacheOption, out nint bitmap);
    [UnmanagedFunctionPointer(CallingConvention.StdCall)] private delegate int CopyPixels(
        nint self, nint rect, uint stride, uint length, nint buffer);

    [DllImport("ole32.dll", ExactSpelling = true)] private static extern int CoInitializeEx(nint reserved, uint flags);
    [DllImport("ole32.dll", ExactSpelling = true)] private static extern void CoUninitialize();
    [DllImport("ole32.dll", ExactSpelling = true)] private static extern int CoCreateInstance(
        in Guid classId, nint outer, uint context, in Guid iid, out nint instance);
    [DllImport("mfplat.dll", ExactSpelling = true)] private static extern int MFStartup(uint version, uint flags);
    [DllImport("mfplat.dll", ExactSpelling = true)] private static extern int MFShutdown();
    [DllImport("mfplat.dll", ExactSpelling = true)] private static extern int MFCreateAttributes(out nint attributes, uint capacity);
    [DllImport("mfplat.dll", ExactSpelling = true)] private static extern int MFCreateMFByteStreamOnStream(nint stream, out nint byteStream);
    [DllImport("shlwapi.dll", ExactSpelling = true, CharSet = CharSet.Unicode)]
    private static extern int SHCreateStreamOnFileEx(string path, uint mode, uint attributes, int create, nint template, out nint stream);
}

/// <summary>ABI contract for the system's COM callback, not a managed playback extension point.</summary>
[EditorBrowsable(EditorBrowsableState.Never)]
[GeneratedComInterface, Guid(WindowsMediaEngineSession.NotifyInterfaceId)]
public partial interface IAwAMediaEngineNotify
{
    [PreserveSig] int EventNotify(uint mediaEvent, nuint param1, uint param2);
}

[EditorBrowsable(EditorBrowsableState.Never)]
[GeneratedComClass]
public sealed partial class AwAMediaEngineNotify : IAwAMediaEngineNotify
{
    internal AwAMediaEngineNotify() { }

    private int _failed, _error, _hr;
    private long _seekCompletions;
    internal long SeekCompletions => Interlocked.Read(ref _seekCompletions);

    int IAwAMediaEngineNotify.EventNotify(uint mediaEvent, nuint param1, uint param2)
    {
        if (mediaEvent == 5) // MF_MEDIA_ENGINE_EVENT_ERROR
        {
            _error = unchecked((int)param1);
            _hr = unchecked((int)param2);
            Volatile.Write(ref _failed, 1);
        }
        else if (mediaEvent == 17) // MF_MEDIA_ENGINE_EVENT_SEEKED
            Interlocked.Increment(ref _seekCompletions);
        return 0;
    }

    internal void CheckError()
    {
        if (Volatile.Read(ref _failed) != 0)
            throw new COMException($"Media Engine error {_error} (HRESULT 0x{_hr:X8}).", _hr);
    }
}
