using System.Collections.Concurrent;
using System.Diagnostics;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using System.Security.Cryptography;

namespace AvaloniaMediaEngineProbe;

internal static class Program
{
    private static readonly Guid EngineFactoryClass = new("b44392da-499b-446b-a4cb-005fead0e6d5");
    private static readonly Guid EngineFactoryInterface = new("4d645ace-26aa-4688-9be1-df3516990b93");
    private static readonly Guid EngineCallback = new("c60381b8-83a4-41f8-a3d0-de05076849a9");
    private static readonly Guid EngineVideoOutputFormat = new("5066893c-8cf9-42bc-8b8a-472212e52726");
    private static readonly Guid WicFactoryClass = new("cacaf262-9370-4615-a13b-9f5539da4c0a");
    private static readonly Guid WicFactoryInterface = new("ec5ec8a9-c395-4314-9c77-54d7a935ff70");
    private static readonly Guid WicBgra32 = new("6fddc324-4e03-4bfe-b185-3d77768dc90f");

    [MTAThread]
    private static int Main(string[] args)
    {
        if (!OperatingSystem.IsWindows())
        {
            Console.Error.WriteLine("The probe requires Windows Media Foundation.");
            return 1;
        }
        double duration = 2;
        if (args.Length is < 1 or > 2 || (args.Length == 2 &&
            (!double.TryParse(args[1], NumberStyles.Float, CultureInfo.InvariantCulture, out duration) ||
                !double.IsFinite(duration) || duration < 0.1 || duration > 10)))
        {
            Console.Error.WriteLine("Usage: AvaloniaMediaEngineProbe <local-media-file> [probe-seconds (0.1–10)]");
            return 1;
        }

        try
        {
            string file = Path.GetFullPath(args[0]);
            if (!File.Exists(file))
                throw new FileNotFoundException("Local source not found.", file);
            return Run(file, TimeSpan.FromSeconds(duration));
        }
        catch (Exception error)
        {
            Console.Error.WriteLine($"{error.GetType().Name}: {error.Message}");
            return 2;
        }
    }

    [SupportedOSPlatform("windows")]
    private static int Run(string file, TimeSpan probeDuration)
    {
        Hr(CoInitializeEx(0, 0), "CoInitializeEx(MTA)");
        bool startup = false;
        nint attributes = 0, factory = 0, callbackPointer = 0, engine = 0, url = 0;
        var events = new ProbeEvents();
        try
        {
            Hr(MFStartup(0x00020070, 0), "MFStartup");
            startup = true;
            callbackPointer = Marshal.GetComInterfaceForObject(events, typeof(IMediaEngineNotify));
            Hr(MFCreateAttributes(out attributes, 2), "MFCreateAttributes");
            // SDK mfobjects.h: IMFAttributes::SetUnknown = 27, SetUINT32 = 21.
            Hr(Method<SetUnknown>(attributes, 27)(attributes, in EngineCallback, callbackPointer), "Set engine callback");
            Hr(Method<SetUInt32>(attributes, 21)(attributes, in EngineVideoOutputFormat, 87), "Set DXGI_FORMAT_B8G8R8A8_UNORM");
            Hr(CoCreateInstance(in EngineFactoryClass, 0, 1, in EngineFactoryInterface, out factory), "Activate IMFMediaEngineClassFactory");
            // SDK mfmediaengine.h: CreateInstance = 3. No playback HWND/visual is supplied:
            // the engine plays audio on its own timeline and returns data for video frames.
            Hr(Method<CreateEngine>(factory, 3)(factory, 0, attributes, out engine), "Create frame-server engine");
            Hr(Method<SetBool>(engine, 35)(engine, 1), "SetMuted(true)");
            Hr(Method<SetDouble>(engine, 37)(engine, 0), "SetVolume(0)");
            if (Method<GetBool>(engine, 34)(engine) == 0 || Method<GetDouble>(engine, 36)(engine) != 0)
                throw new InvalidOperationException("Engine did not confirm mute and zero volume. Refusing to open or play.");
            url = Marshal.StringToBSTR(new Uri(file).AbsoluteUri);
            Hr(Method<SetSource>(engine, 6)(engine, url), "SetSource");
            Hr(Method<Call>(engine, 12)(engine), "Load");
            var readyState = Method<GetUInt16>(engine, 14);
            var load = Stopwatch.StartNew();
            while (readyState(engine) < 1 && load.Elapsed < TimeSpan.FromSeconds(8))
            {
                events.Print();
                events.ThrowIfFailed();
                Thread.Sleep(15);
            }
            events.Print();
            events.ThrowIfFailed();
            if (readyState(engine) < 1)
                throw new TimeoutException("Engine did not reach HAVE_METADATA within eight seconds.");

            bool audio = Method<GetBool>(engine, 39)(engine) != 0;
            bool video = Method<GetBool>(engine, 38)(engine) != 0;
            double duration = Method<GetDouble>(engine, 19)(engine);
            Console.WriteLine(FormattableString.Invariant(
                $"metadata: muted=true hasAudio={audio} hasVideo={video} durationSeconds={duration:R}"));

            using var capture = video ? TryCreateWicCapture(engine) : null;
            if (Method<GetBool>(engine, 34)(engine) == 0 || Method<GetDouble>(engine, 36)(engine) != 0)
                throw new InvalidOperationException("Mute did not remain enabled after loading. Refusing to play.");
            var time = Method<GetDouble>(engine, 16);
            var ended = Method<GetBool>(engine, 27);
            var tick = Method<VideoTick>(engine, 44);
            double startPosition = time(engine);
            Hr(Method<Call>(engine, 32)(engine), "Play (muted)");
            var probe = Stopwatch.StartNew();
            int tickCount = 0;
            while (probe.Elapsed < probeDuration && ended(engine) == 0)
            {
                events.Print();
                events.ThrowIfFailed();
                if (video)
                {
                    var hr = tick(engine, out long pts);
                    if (hr == 0)
                    {
                        tickCount++;
                        capture?.Transfer(engine, pts);
                    }
                    else if (hr < 0 && tickCount == 0)
                    {
                        // Startup may briefly lack a frame; report the last failed tick without
                        // claiming frame success. A real engine error remains terminal.
                        capture?.RecordTickError(hr);
                    }
                }
                Thread.Sleep(15);
            }

            double endPosition = time(engine);
            Hr(Method<Call>(engine, 33)(engine), "Pause");
            events.Print();
            events.ThrowIfFailed();
            bool advanced = double.IsFinite(startPosition) && double.IsFinite(endPosition) && endPosition > startPosition;
            Console.WriteLine(FormattableString.Invariant(
                $"clock: startSeconds={startPosition:R} endSeconds={endPosition:R} advanced={advanced}"));
            Console.WriteLine($"video: newTicks={tickCount} transferred={capture?.Frames ?? 0} distinctImages={capture?.Distinct ?? 0}");
            capture?.PrintDiagnostics();
            if (!advanced)
                return 3;
            if (video && (capture?.Frames ?? 0) == 0)
                return 4;
            if (double.IsFinite(duration) && duration > 5 && video && capture is not null)
            {
                Thread.Sleep(60);
                double pause0 = time(engine);
                Thread.Sleep(170);
                double pause1 = time(engine);
                if (Math.Abs(pause1 - pause0) > 0.040)
                    throw new InvalidOperationException("The native media clock did not stop while paused.");

                const double target = 4;
                // IMFMediaEngine::IsSeeking = 15, SetCurrentTime = 17 (SDK mfmediaengine.h).
                Hr(Method<SetDouble>(engine, 17)(engine, target), "SetCurrentTime (muted seek)");
                if (Method<GetBool>(engine, 34)(engine) == 0 || Method<GetDouble>(engine, 36)(engine) != 0)
                    throw new InvalidOperationException("Lost mute before seek replay. Refusing to play.");
                // This diagnostic verifies seek including native resume. Some Media Engine
                // sources do not finalize the asynchronous seek until resumed.
                Hr(Method<Call>(engine, 32)(engine), "Play after seek (muted)");
                var isSeeking = Method<GetBool>(engine, 15);
                var seekTime = Stopwatch.StartNew();
                while ((isSeeking(engine) != 0 || time(engine) < target - 0.15) &&
                       seekTime.Elapsed < TimeSpan.FromSeconds(4))
                {
                    events.Print();
                    events.ThrowIfFailed();
                    if (tick(engine, out var ignored) == 0 && ignored >= (target - 0.080) * 10_000_000)
                        capture.Transfer(engine, ignored);
                    Thread.Sleep(15);
                }
                if (isSeeking(engine) != 0 || time(engine) < target - 0.15)
                    throw new TimeoutException(FormattableString.Invariant($"Native engine did not settle the seek: clock={time(engine):F3}s, seeking={isSeeking(engine)}."));
                long? replayPts = null;
                var seekFrame = Stopwatch.StartNew();
                while (seekFrame.Elapsed < TimeSpan.FromSeconds(2) && replayPts is null)
                {
                    if (tick(engine, out var pts) == 0 && pts >= (target - 0.080) * 10_000_000)
                    {
                        var count = capture.Frames;
                        capture.Transfer(engine, pts);
                        if (capture.Frames > count) replayPts = pts;
                    }
                    Thread.Sleep(15);
                }
                Hr(Method<Call>(engine, 33)(engine), "Pause after seek");
                events.Print();
                events.ThrowIfFailed();
                if (replayPts is null) throw new TimeoutException("No transferred video after native engine seek.");
                Console.WriteLine(FormattableString.Invariant(
                    $"native transport: pausedDeltaMs={Math.Abs(pause1 - pause0) * 1000:F3} seekSeconds={target:F2} resumedPts100ns={replayPts} muted=true"));
            }
            return audio || video ? 0 : 5;
        }
        finally
        {
            if (engine != 0)
            {
                _ = Method<Call>(engine, 42)(engine); // Shutdown
                Release(engine);
            }
            if (url != 0)
                Marshal.FreeBSTR(url);
            Release(factory);
            Release(attributes);
            Release(callbackPointer);
            GC.KeepAlive(events);
            if (startup)
                _ = MFShutdown();
            CoUninitialize();
        }
    }

    private static WicCapture? TryCreateWicCapture(nint engine)
    {
        try
        {
            Hr(Method<GetVideoSize>(engine, 40)(engine, out uint width, out uint height), "GetNativeVideoSize");
            if (width == 0 || height == 0)
                throw new InvalidOperationException("The engine reported an empty video surface.");
            return new WicCapture(engine, width, height);
        }
        catch (Exception error) when (error is COMException or InvalidOperationException)
        {
            Console.Error.WriteLine($"No WIC capture target: {error.Message}");
            return null;
        }
    }

    private sealed class WicCapture : IDisposable
    {
        private readonly int _width, _height;
        private readonly byte[] _pixels;
        private readonly HashSet<string> _hashes = new(StringComparer.Ordinal);
        private readonly TransferFrame _transfer;
        private readonly CopyPixels _copy;
        private nint _bitmap;
        private int? _transferError, _lastTickError;
        public int Frames { get; private set; }
        public int Distinct => _hashes.Count;

        public WicCapture(nint engine, uint nativeWidth, uint nativeHeight)
        {
            double scale = Math.Min(1, 320d / Math.Max(nativeWidth, nativeHeight));
            _width = Math.Max(1, (int)(nativeWidth * scale));
            _height = Math.Max(1, (int)(nativeHeight * scale));
            _pixels = new byte[_width * _height * 4];
            _transfer = Method<TransferFrame>(engine, 43); // IMFMediaEngine::TransferVideoFrame
            Hr(CoCreateInstance(in WicFactoryClass, 0, 1, in WicFactoryInterface, out var factory), "Activate IWICImagingFactory");
            try
            {
                // SDK wincodec.h: IWICImagingFactory::CreateBitmap = 17, CacheOnLoad = 2.
                Hr(Method<CreateBitmap>(factory, 17)(factory, (uint)_width, (uint)_height, in WicBgra32, 2, out _bitmap),
                    "Create BGRA IWICBitmap");
                _copy = Method<CopyPixels>(_bitmap, 7); // IWICBitmapSource::CopyPixels
            }
            catch
            {
                Release(_bitmap);
                throw;
            }
            finally
            {
                Release(factory);
            }
        }

        public void Transfer(nint engine, long pts)
        {
            var source = new NormalizedRect { Right = 1, Bottom = 1 };
            var destination = new PixelRect { Right = _width, Bottom = _height };
            var border = new Argb { Alpha = 255 };
            int hr = _transfer(engine, _bitmap, in source, in destination, in border);
            if (hr != 0)
            {
                _transferError ??= hr;
                return;
            }

            var pinned = GCHandle.Alloc(_pixels, GCHandleType.Pinned);
            try
            {
                hr = _copy(_bitmap, 0, (uint)(_width * 4), (uint)_pixels.Length, pinned.AddrOfPinnedObject());
                if (hr != 0)
                {
                    _transferError ??= hr;
                    return;
                }
            }
            finally
            {
                pinned.Free();
            }

            var hash = Convert.ToHexString(SHA256.HashData(_pixels));
            if (Frames == 0)
                Console.WriteLine($"firstFrame: pts100ns={pts} pixels={_width}x{_height} bgraSha256={hash}");
            Frames++;
            _hashes.Add(hash);
        }

        public void RecordTickError(int hr) => _lastTickError = hr;

        public void PrintDiagnostics()
        {
            if (_lastTickError is { } tickError)
                Console.Error.WriteLine($"Last pre-frame OnVideoStreamTick failure: 0x{tickError:X8}");
            if (_transferError is { } transferError)
                Console.Error.WriteLine($"First WIC transfer/copy failure: 0x{transferError:X8}");
        }

        public void Dispose()
        {
            Release(_bitmap);
            _bitmap = 0;
        }

    }

    private static T Method<T>(nint instance, int slot) where T : Delegate =>
        Marshal.GetDelegateForFunctionPointer<T>(Marshal.ReadIntPtr(Marshal.ReadIntPtr(instance), slot * IntPtr.Size));

    private static void Release(nint pointer)
    {
        if (pointer != 0)
            _ = Marshal.Release(pointer);
    }

    private static void Hr(int hr, string operation)
    {
        if (hr < 0)
            throw new COMException($"{operation} failed (HRESULT 0x{hr:X8}).", hr);
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct NormalizedRect { public float Left, Top, Right, Bottom; }

    [StructLayout(LayoutKind.Sequential)]
    private struct PixelRect { public int Left, Top, Right, Bottom; }

    [StructLayout(LayoutKind.Sequential)]
    private struct Argb { public byte Blue, Green, Red, Alpha; }

    [UnmanagedFunctionPointer(CallingConvention.StdCall)] private delegate int Call(nint self);
    [UnmanagedFunctionPointer(CallingConvention.StdCall)] private delegate int GetBool(nint self);
    [UnmanagedFunctionPointer(CallingConvention.StdCall)] private delegate ushort GetUInt16(nint self);
    [UnmanagedFunctionPointer(CallingConvention.StdCall)] private delegate double GetDouble(nint self);
    [UnmanagedFunctionPointer(CallingConvention.StdCall)] private delegate int SetBool(nint self, int value);
    [UnmanagedFunctionPointer(CallingConvention.StdCall)] private delegate int SetDouble(nint self, double value);
    [UnmanagedFunctionPointer(CallingConvention.StdCall)] private delegate int SetSource(nint self, nint source);
    [UnmanagedFunctionPointer(CallingConvention.StdCall)] private delegate int GetVideoSize(nint self, out uint width, out uint height);
    [UnmanagedFunctionPointer(CallingConvention.StdCall)] private delegate int VideoTick(nint self, out long pts);
    [UnmanagedFunctionPointer(CallingConvention.StdCall)] private delegate int TransferFrame(
        nint self, nint surface, in NormalizedRect source, in PixelRect destination, in Argb border);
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
        in Guid classId, nint outer, uint context, in Guid interfaceId, out nint instance);
    [DllImport("mfplat.dll", ExactSpelling = true)] private static extern int MFStartup(uint version, uint flags);
    [DllImport("mfplat.dll", ExactSpelling = true)] private static extern int MFShutdown();
    [DllImport("mfplat.dll", ExactSpelling = true)] private static extern int MFCreateAttributes(out nint attributes, uint capacity);
}

// Windows SDK IMFMediaEngineNotify::EventNotify(UINT, DWORD_PTR, DWORD).
[ComVisible(true), Guid("fee7c112-e776-42b5-9bbf-0048524e2bd5"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
public interface IMediaEngineNotify
{
    [PreserveSig] int EventNotify(uint mediaEvent, nuint param1, uint param2);
}

[ComVisible(true), ClassInterface(ClassInterfaceType.None)]
public sealed class ProbeEvents : IMediaEngineNotify
{
    private readonly ConcurrentQueue<(uint Event, nuint Param1, uint Param2)> _events = new();
    private int _errorCode;
    private int _errorHResult;
    private int _failed;

    public int EventNotify(uint mediaEvent, nuint param1, uint param2)
    {
        _events.Enqueue((mediaEvent, param1, param2));
        if (mediaEvent == 5)
        {
            _errorCode = unchecked((int)param1);
            _errorHResult = unchecked((int)param2);
            Volatile.Write(ref _failed, 1);
        }
        return 0;
    }

    internal void ThrowIfFailed()
    {
        if (Volatile.Read(ref _failed) != 0)
            throw new COMException($"Engine event ERROR: code={_errorCode}, HRESULT=0x{_errorHResult:X8}.", _errorHResult);
    }

    internal void Print()
    {
        while (_events.TryDequeue(out var e))
        {
            var name = e.Event switch
            {
                5 => "ERROR", 10 => "LOADEDMETADATA", 13 => "PLAYING",
                14 => "CANPLAY", 19 => "ENDED", _ => e.Event.ToString(CultureInfo.InvariantCulture)
            };
            Console.WriteLine($"event: {name} param1=0x{e.Param1:X} param2=0x{e.Param2:X8}");
        }
    }
}
