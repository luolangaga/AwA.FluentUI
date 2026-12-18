using AwA.FluentUI.Avalonia;
using System.Security.Cryptography;

if (!OperatingSystem.IsWindows())
    throw new PlatformNotSupportedException("Run the Media Foundation smoke test on Windows.");
if (args.Length != 1)
    throw new ArgumentException("Pass the path to a short local test video with at least two varying frames.");
var file = Path.GetFullPath(args[0]);

await Task.Run(() =>
{
    if (!OperatingSystem.IsWindows()) return;
    using var reader = WindowsVideoFrameReader.OpenFile(file);
    var first = reader.ReadFrame() ?? throw new InvalidOperationException("Decoder returned no samples.");
    Validate(first);
    var baseline = SHA256.HashData(first.Pixels);
    DecodedVideoFrame? changed = null;
    for (int i = 0; i < 90 && reader.ReadFrame() is { } frame; i++)
    {
        Validate(frame);
        if (frame.Timestamp > first.Timestamp && !SHA256.HashData(frame.Pixels).SequenceEqual(baseline))
        {
            changed = frame;
            break;
        }
    }
    if (changed is null)
        throw new InvalidOperationException("No time-advanced frame with changed pixels was decoded.");
    reader.Seek(TimeSpan.Zero);
    var again = reader.ReadFrame() ?? throw new InvalidOperationException("Decoder returned no samples after seek.");
    Validate(again);
    if (again.Timestamp >= changed.Timestamp || !SHA256.HashData(again.Pixels).SequenceEqual(baseline))
        throw new InvalidOperationException("Seek did not reproduce the initial decoded frame.");
    Console.WriteLine($"Decoded {first.Width} x {first.Height}, first {first.Timestamp.TotalMilliseconds:F1}ms, changed {changed.Timestamp.TotalMilliseconds:F1}ms; seek reproduced baseline.");
});

if (OperatingSystem.IsWindows())
{
    var timestamps = new System.Collections.Concurrent.ConcurrentQueue<TimeSpan>();
    var pictureHashes = new System.Collections.Concurrent.ConcurrentQueue<string>();
    await using var playback = new WindowsVideoPlayback(file, async (frame, ct) =>
    {
        Validate(frame);
        await Task.Delay(6, ct);
        ct.ThrowIfCancellationRequested();
        pictureHashes.Enqueue(Convert.ToHexString(SHA256.HashData(frame.Pixels)));
        timestamps.Enqueue(frame.Timestamp);
    });
    await playback.Ready.WaitAsync(TimeSpan.FromSeconds(4));
    if (playback.IsPlaying || playback.Position is not null)
        throw new InvalidOperationException("Worker must start paused before delivering media.");
    playback.Seek(TimeSpan.Zero);
    await Until(() => playback.Position == TimeSpan.Zero, "initial frame");
    playback.Play();
    await Until(() => playback.Position >= TimeSpan.FromMilliseconds(160), "advancing playback");
    playback.Pause();
    await Task.Delay(45);
    var pausePoint = playback.Position;
    var pausedCount = timestamps.Count;
    await Task.Delay(170);
    if (playback.IsPlaying || playback.Position != pausePoint || timestamps.Count != pausedCount)
        throw new InvalidOperationException("Frames or progress continued while paused.");
    if (pictureHashes.Distinct().Count() < 3)
        throw new InvalidOperationException("Worker did not deliver distinct real frames.");
    playback.Seek(TimeSpan.Zero);
    await Until(() => playback.Position == TimeSpan.Zero && timestamps.Count > pausedCount, "paused jump to start");
    var duration = playback.Duration ?? throw new InvalidOperationException("Expected known local media duration.");
    if (duration < TimeSpan.FromSeconds(1)) throw new InvalidOperationException("Need fixture longer than one second.");
    var target = TimeSpan.FromMilliseconds(620);
    playback.Seek(target);
    await Until(() => playback.Position >= target, "nonzero seek");
    var afterSeek = playback.Position;
    if (afterSeek > target + TimeSpan.FromMilliseconds(150))
        throw new InvalidOperationException("First decoded frame after seek was too far beyond the target.");
    playback.Seek(duration);
    await Until(() => playback.HasEnded && !playback.IsPlaying, "known EOF");
    if (playback.Position != afterSeek)
        throw new InvalidOperationException("Seek to EOF reported a phantom frame or discarded the last frame.");
    var countBeforeReplay = timestamps.Count;
    playback.Play();
    await Until(() => timestamps.Skip(countBeforeReplay).Contains(TimeSpan.Zero) && playback.Position >= TimeSpan.FromMilliseconds(80), "resume from EOF");
    Console.WriteLine($"Media length {duration.TotalSeconds:F3}s; requested {target.TotalMilliseconds:F0}ms, presented {afterSeek?.TotalMilliseconds:F0}ms; EOF preserved position and replay showed time zero.");
    await playback.DisposeAsync().AsTask().WaitAsync(TimeSpan.FromSeconds(4));
    await playback.Completion.WaitAsync(TimeSpan.FromSeconds(4));
    var finished = timestamps.Count;
    await Task.Delay(75);
    if (timestamps.Count != finished || playback.IsPlaying)
        throw new InvalidOperationException("Worker continued after teardown.");
    Console.WriteLine($"Playback advanced through {finished} actual timestamps; paused at {pausePoint?.TotalMilliseconds:F1}ms; jump, resume and shutdown verified (no audio).");
}

if (OperatingSystem.IsWindows()) await RunSystemEngine(file);

[System.Runtime.Versioning.SupportedOSPlatform("windows")]
static async Task RunSystemEngine(string file)
{
    var frames = new System.Collections.Concurrent.ConcurrentQueue<(TimeSpan Pts, string Sha)>();
    await using var engine = new WindowsMediaEnginePlayback(file, async (frame, token) =>
    {
        await Task.Delay(3, token);
        token.ThrowIfCancellationRequested();
        Validate(frame);
        frames.Enqueue((frame.Timestamp, Convert.ToHexString(SHA256.HashData(frame.Pixels))));
    });
    await engine.Ready.WaitAsync(TimeSpan.FromSeconds(10));
    if (!engine.IsMuted || !engine.HasVideo || !engine.HasAudio || engine.Duration is not { } duration || duration.TotalSeconds < 5)
        throw new InvalidOperationException("Expected the verified dual-stream fixture with an initially muted engine.");
    engine.Play();
    await Until(() => OperatingSystem.IsWindows() && engine.Position >= TimeSpan.FromMilliseconds(230) && frames.Select(x => x.Sha).Distinct().Count() >= 3,
        "system A/V time and changing pictures");
    engine.Pause();
    await Task.Delay(100);
    var pausedAt = engine.Position ?? throw new InvalidOperationException("Engine has not read position.");
    var pausedCount = frames.Count;
    await Task.Delay(180);
    if (engine.IsPlaying || frames.Count != pausedCount || (engine.Position!.Value - pausedAt).Duration().TotalMilliseconds > 40)
        throw new InvalidOperationException("System engine clock or video delivery advanced while paused.");
    var seekTo = TimeSpan.FromSeconds(4);
    engine.Seek(seekTo);
    engine.Play();
    await Until(() => OperatingSystem.IsWindows() && engine.Position >= TimeSpan.FromSeconds(3.85) && frames.Skip(pausedCount).Any(x => x.Pts >= TimeSpan.FromSeconds(3.92)), "system seek and resume frames");
    if (!engine.IsMuted) throw new InvalidOperationException("Engine lost private mute state.");
    var actual = frames.Skip(pausedCount).First(x => x.Pts >= TimeSpan.FromSeconds(3.92)).Pts;
    engine.Pause();
    await Task.Delay(100);
    int beforeRapidSeek = frames.Count;
    engine.Seek(TimeSpan.FromSeconds(7));
    await Task.Delay(28);
    engine.Seek(TimeSpan.FromSeconds(1.5));
    engine.Play();
    await Until(() => frames.Skip(beforeRapidSeek).Any(x => x.Pts >= TimeSpan.FromSeconds(1.46) && x.Pts < TimeSpan.FromSeconds(2)), "rapid last-wins seek");
    if (frames.Skip(beforeRapidSeek).Any(x => x.Pts >= TimeSpan.FromSeconds(6.9)))
        throw new InvalidOperationException("An obsolete seven-second seek delivered a frame.");
    await engine.DisposeAsync().AsTask().WaitAsync(TimeSpan.FromSeconds(4));
    var finished = frames.Count;
    await Task.Delay(90);
    if (engine.IsPlaying || frames.Count != finished) throw new InvalidOperationException("System engine delivered a frame after disposal.");
    Console.WriteLine($"System A/V engine: {duration.TotalSeconds:F3}s; audio + video streams; {finished} frames; pause held {pausedAt.TotalMilliseconds:F1}ms; seek presented {actual.TotalMilliseconds:F1}ms, still muted.");
}

static async Task Until(Func<bool> predicate, string phase)
{
    var t = System.Diagnostics.Stopwatch.StartNew();
    while (!predicate() && t.Elapsed < TimeSpan.FromSeconds(4))
        await Task.Delay(10);
    if (!predicate()) throw new TimeoutException($"Playback did not reach {phase}.");
}

static void Validate(DecodedVideoFrame frame)
{
    if (frame.Width < 1 || frame.Height < 1 || frame.Pixels.Length != frame.Stride * frame.Height)
        throw new InvalidOperationException("Invalid BGRA sample geometry.");
    for (int i = 3; i < frame.Pixels.Length; i += 4)
        if (frame.Pixels[i] != 255)
            throw new InvalidOperationException("Expected opaque BGRA samples.");
}