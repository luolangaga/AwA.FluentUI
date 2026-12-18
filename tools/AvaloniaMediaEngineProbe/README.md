# Windows Media Engine frame-server probe

Independent Windows-only console probe. It is not referenced by the Avalonia library and
does not provide a player UI. It initializes one system Media Engine, asserts mute and
zero volume before loading the file, inspects stream flags and actual duration, and
samples the same engine's playback clock and decoded video frames.

After building this tool on a Windows machine with media features installed, run it
against a known local video containing audio, preferably a color-bar fixture:

```powershell
dotnet run --project tools/AvaloniaMediaEngineProbe -- "D:\fixtures\audio-video.mp4" 2
```

The tool displays no windows and does not write decoded video files. It reports native
events, position, frame counts, and a SHA-256 of the first captured bitmap. Code 0 means
the actual clock advanced and, when video was reported, at least one WIC capture worked.
Code 3 means the clock did not advance; code 4 means the clock worked but WIC capture did
not. Other nonzero codes indicate bad input, initialization/engine errors, or no media.
A successful muted probe is not evidence of audible output, A/V latency, or usable
Avalonia rendering. If WIC capture fails, a separate DXGI surface probe is the next
diagnostic; no fallback video is synthesized.

The COM slot layout is from Windows SDK 10.0.26100
(`mfmediaengine.h`, `mfobjects.h`, `wincodec.h`). See the official
[frame-server setup](https://learn.microsoft.com/en-us/windows/win32/api/mfmediaengine/nf-mfmediaengine-imfmediaengineclassfactory-createinstance)
and [frame transfer](https://learn.microsoft.com/en-us/windows/win32/api/mfmediaengine/nf-mfmediaengine-imfmediaengine-transfervideoframe)
documentation.
