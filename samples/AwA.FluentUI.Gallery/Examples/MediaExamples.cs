using AwAUI.Graphics;
using AwAUI.Imaging;
using AwAUI.Media;
using AwAUI.Platform;
using AwAUI.UI;
#if DESKTOP
using FlashCap;
#endif
using NativeButton = AwAUI.Controls.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.FluentUI.Gallery;

internal static partial class MediaExamples
{
    const string Media = "媒体";
    const string Charts = "图表";
    public static IEnumerable<GalleryEntry> All()
    {
        yield return new GalleryEntry(Media, "MediaPlayerElement", "打开本地音视频。聚焦播放器后，空格键播放或暂停，方向键跳转。", () => new PlayerDemo(),
            "new MediaPlayerElement { Source = MediaSource.FromFile(path), AutoPlay = true, AreTransportControlsEnabled = true }");
        yield return new GalleryEntry(Media, "MediaTransportControls", "在常规和紧凑布局之间切换，试用跳转、音量、倍速与循环。", () => new PlayerDemo { Compact = true },
            "new MediaPlayerElement { AreTransportControlsEnabled = true, TransportControls = new MediaTransportControls { IsCompact = true, IsRepeatButtonVisible = true, IsRepeatEnabled = true } }");
        yield return new GalleryEntry(Media, "CaptureElement", "点击启动后预览默认摄像头。停止预览或离开页面会释放设备。", () => new CameraDemo(),
            "new CaptureElement { Source = CameraSource, Stretch = VideoStretch.Uniform, PreviewFailed = ex => Console.WriteLine(ex.Message) }");
        yield return new GalleryEntry(Media, "InkCanvas", "用鼠标、触摸或笔书写。保存笔迹后可清空画布再恢复。", () => new InkDemo(),
            "var ink = new InkCanvas { InputDeviceTypes = InkInputDeviceTypes.All, InkColor = \"#0067C0\" };\nstring saved = ink.Save();\nink.Load(saved);");
        yield return new GalleryEntry(Media, "InkToolbar", "选择工具后再点击一次，调整笔尖大小和颜色，或擦除全部墨迹。", () => new InkDemo { Toolbar = true },
            "var ink = new InkCanvas { InputDeviceTypes = InkInputDeviceTypes.All };\nvar toolbar = new InkToolbar { TargetInkCanvas = ink };");
        yield return new GalleryEntry(Media, "InkToolbarToolButton", "自定义一组书写工具，在钢笔、荧光笔和橡皮擦之间切换。", () => new InkDemo { Toolbar = true, Custom = true },
            "new InkToolbar { TargetInkCanvas = ink, InitialControls = false, ActiveTool = InkToolbarTool.FountainPen, Children = [new InkToolbarToolButton { ToolKind = InkToolbarTool.FountainPen }, new InkToolbarHighlighterButton(), new InkToolbarEraserButton()] }");
        foreach (var (tool, name) in new (InkToolbarTool, string)[]
        {
            (InkToolbarTool.BallpointPen, "圆珠笔"), (InkToolbarTool.FountainPen, "钢笔"), (InkToolbarTool.Pencil, "铅笔"),
            (InkToolbarTool.Highlighter, "荧光笔"), (InkToolbarTool.Eraser, "橡皮擦")
        })
        {
            var control = $"InkToolbar{tool}Button";
            yield return new GalleryEntry(Media, control, $"使用{name}，再次点击选中的工具打开选项。", () => new InkDemo { Toolbar = true, Initial = tool },
                $"new InkToolbar {{ TargetInkCanvas = ink, InitialControls = false, ActiveTool = InkToolbarTool.{tool}, Children = [new {control}()] }}");
        }
        yield return new GalleryEntry(Charts, "Chart", "在分类、折线和面积图之间切换。点击图例隐藏或恢复系列。", () => new ChartDemo(),
            "new Chart { XAxis = new CategoryAxis(), ShowLegend = true, Series = [new BarSeries { Title = \"订单\", XValues = [\"一月\", \"二月\"], YValues = [32, 54] }] }");
        yield return new GalleryEntry(Charts, "Samples", "用名称引用分类和数值，切换图例比较两组数据。", () => new ChartDemo(),
            "new Chart { Data = new Dictionary<string, Samples> { [\"orders\"] = new Samples(34, 57, 48) }, Series = [new LineSeries { YValuesKey = \"orders\" }] }");
        yield return new GalleryEntry(Charts, "CategoryAxis", "按系列合计排序，或切换为横向并排条形图。", () => new ChartDemo { Sort = true },
            "new CategoryAxis { SortKey = ChartSortKey.Value, SortOrder = ChartSortOrder.Descending }");
        yield return new GalleryEntry(Charts, "LinearAxis", "查看等距数值刻度，切换数据标签和网格。", () => new ChartDemo { Mode = 1 },
            "new LinearAxis { Minimum = 0, Maximum = 100, Interval = 20, GridLines = ChartGridLines.Major }");
        yield return new GalleryEntry(Charts, "DateTimeAxis", "按月显示日期刻度，切换图例查看各系列。", () => new ChartDemo { Mode = 2 },
            "new DateTimeAxis { IntervalType = ChartIntervalType.Month, LabelFormat = \"M月\" }");
        yield return new GalleryEntry(Charts, "LineSeries", "对比实线和虚线，使用不同形状标记数据点。", () => new ChartDemo { Mode = 1 },
            "new LineSeries { YValues = [32, 54, 46, 67], ShowDataMarkers = true, MarkerShape = ChartMarker.Diamond }");
        yield return new GalleryEntry(Charts, "AreaSeries", "切换两个半透明面积系列并显示数值标签。", () => new ChartDemo { Mode = 2 },
            "new AreaSeries { YValues = [35, 44, 32, 51], ShowDataLabels = true }");
        yield return new GalleryEntry(Charts, "BarSeries", "切换分类条形图的方向和排序。", () => new ChartDemo { Horizontal = true },
            "new BarSeries { Orientation = ChartOrientation.Horizontal, XAxis = new CategoryAxis(), XValues = [\"一月\", \"二月\"], YValues = [32, 54] }");
    }

    static Node Command(string title, Action run, bool enabled = true) => new NativeButton { Children = [title], IsEnabled = enabled, OnClick = _ => run() };
    static Div Row(params Node[] children) => new() { Style = "display:flex;flex-direction:row;align-items:center;gap:8px;flex-wrap:wrap;", Children = [.. children] };
    static Div Stack(params Node[] children) => new() { Style = "display:flex;flex-direction:column;gap:12px;width:100%;min-width:0;", Children = [.. children] };

    internal sealed partial class PlayerDemo : Component
    {
        public bool Compact { get; set; }
        public bool MuteAcceptance { get; set; }
        private AwAUI.Media.MediaController? _testMuted;
        readonly State<bool> _swap = new(false);
        readonly State<string> _message = new("尚未选择文件");
        readonly State<MediaSource?> _source = new((MediaSource?)null);
        readonly State<bool> _picking = new(false);
        int _pickGeneration;

        protected override void OnUnmount()
        {
            _pickGeneration++;
            _picking.Value = false;
            _testMuted?.Dispose();
            _testMuted = null;
            ReleaseSource(_source.Peek());
            _source.Value = null;
        }
        protected override Node Build()
        {
            bool compact = Compact ^ _swap.Value;
            return Stack(new MediaPlayerElement
            {
                Source = _source.Value, AreTransportControlsEnabled = true, AutoPlay = true,
                Controller = MuteAcceptance ? (_testMuted ??= new AwAUI.Media.MediaController { IsMuted = true, Volume = 0 }) : null,
                TransportControls = new MediaTransportControls
                {
                    IsCompact = compact, IsRepeatButtonVisible = true, IsRepeatEnabled = true, IsStopButtonVisible = !compact, IsStopEnabled = true,
                    IsSkipForwardButtonVisible = !compact, IsSkipForwardEnabled = true, IsSkipBackwardButtonVisible = !compact, IsSkipBackwardEnabled = true,
                    IsPlaybackRateButtonVisible = true, IsPlaybackRateEnabled = true, ShowAndHideAutomatically = !Compact
                }
            }, Row(Command("打开文件", () => _ = PickMediaAsync(), !_picking.Value),
                Command(compact ? "常规布局" : "紧凑布局", () => _swap.Value = !_swap.Peek())), new UIText(_message.Value));
        }

        internal async Task PickMediaAsync()
        {
            var root = Root;
            if (root == null || _picking.Peek()) return;
            #if !BROWSER
            var picker = root.Platform.Files;
            if (picker == null)
            {
                _message.Value = "当前平台没有可用的文件选择器";
                return;
            }

            #endif

            var dispatcher = root.Host?.Dispatcher;
            int generation = ++_pickGeneration;
            _picking.Value = true;
            MediaSource? source = null;
            string? name = null;
            try
            {
                #if BROWSER
                var payload = await PickBrowserMedia();
                if (payload.Length != 0)
                {
                    using var picked = System.Text.Json.JsonDocument.Parse(payload);
                    name = picked.RootElement[0].GetString();
                    if (picked.RootElement[1].GetString() is { } url && Uri.TryCreate(url, UriKind.Absolute, out var uri) && uri.Scheme == "blob")
                        source = MediaSource.FromUri(uri);
                }
                #else
                var types = new FilePickerFileType("媒体文件");
                foreach (var (extension, mime) in MediaTypes)
                {
                    types.Patterns.Add("*" + extension);
                    if (!types.MimeTypes.Contains(mime)) types.MimeTypes.Add(mime);
                }
                var options = new FilePickerOptions { Title = "选择媒体文件", AllowMultiple = false };
                options.FileTypes.Add(types);
                var selected = await picker.OpenFileAsync(options).ConfigureAwait(false);
                if (selected != null)
                {
                    source = await OpenSourceAsync(selected).ConfigureAwait(false);
                    name = selected.Name;
                }
                #endif
            }
            catch (OperationCanceledException) { }
            catch (Exception ex) when (ex is not OutOfMemoryException)
            {
                name = "无法打开所选媒体文件";
            }

            void Complete()
            {
                if (generation != _pickGeneration || !ReferenceEquals(root, Root))
                {
                    ReleaseSource(source);
                    return;
                }
                _picking.Value = false;
                if (source != null)
                {
                    var previous = _source.Peek();
                    _source.Value = source;
                    if (previous is not null)
                        root.RequestAfterLayout(() => ReleaseSource(previous));
                }
                if (name != null) _message.Value = name;
            }
            if (dispatcher == null || dispatcher.CheckAccess()) Complete();
            else dispatcher.Post(Complete);
        }

        static void ReleaseSource(MediaSource? source)
        {
            source?.Stream?.Dispose();
            #if BROWSER
            if (source?.Uri is { Scheme: "blob" } uri) ReleaseBrowserMedia(uri.AbsoluteUri);
            #endif
        }

        #if BROWSER
        [System.Runtime.InteropServices.JavaScript.JSImport("globalThis.__awaPickMedia")]
        [return: System.Runtime.InteropServices.JavaScript.JSMarshalAs<System.Runtime.InteropServices.JavaScript.JSType.Promise<System.Runtime.InteropServices.JavaScript.JSType.String>>]
        private static partial Task<string> PickBrowserMedia();

        [System.Runtime.InteropServices.JavaScript.JSImport("globalThis.__awaReleaseMedia")]
        private static partial void ReleaseBrowserMedia(string url);
        #else
        static readonly (string Extension, string Mime)[] MediaTypes =
        [
            (".mp4", "video/mp4"), (".m4v", "video/mp4"), (".wmv", "video/x-ms-wmv"),
            (".avi", "video/x-msvideo"), (".mp3", "audio/mpeg"), (".m4a", "audio/mp4"),
            (".wav", "audio/wav"), (".wma", "audio/x-ms-wma"),
        ];

        static async Task<MediaSource> OpenSourceAsync(StorageFile file)
        {
            // Browser selections are streams; retain the Media Foundation workaround for
            // paths whose non-ASCII characters would otherwise be URI-encoded.
            string path = file.Path;
            if (!OperatingSystem.IsBrowser() && !string.IsNullOrEmpty(path) &&
                (!OperatingSystem.IsWindows() || path.All(char.IsAscii)))
                return MediaSource.FromFile(path);

            string extension = System.IO.Path.GetExtension(file.Name);
            string mime = Array.Find(MediaTypes, type => string.Equals(type.Extension, extension, StringComparison.OrdinalIgnoreCase)).Mime
                ?? "application/octet-stream";
            var stream = await file.OpenReadAsync().ConfigureAwait(false);
            try { return MediaSource.FromStream(stream, mime, file.Name); }
            catch { stream.Dispose(); throw; }
        }
        #endif
    }

    sealed partial class CameraDemo : Component
    {
        readonly State<bool> _running = new(false);
        readonly State<bool> _fill = new(false);
        readonly State<string> _message = new("相机已关闭");
        protected override Node Build() => Stack(new CaptureElement
        {
            Source = _running.Value ? CameraSource : null, Stretch = _fill.Value ? VideoStretch.UniformToFill : VideoStretch.Uniform,
            PreviewStarted = () => _message.Value = "正在预览", PreviewFailed = ex => { _running.Value = false; _message.Value = ex.Message; }
        }, Row(Command(_running.Value ? "停止预览" : "启动相机", () =>
        {
            _running.Value = !_running.Peek(); _message.Value = _running.Peek() ? "正在打开相机…" : "相机已关闭";
        }), Command(_fill.Value ? "适应" : "填充", () => _fill.Value = !_fill.Peek()), new UIText(_message.Value)));
    }

#if DESKTOP
    [System.Diagnostics.CodeAnalysis.UnconditionalSuppressMessage("Trimming", "IL2026",
        Justification = "Camera capture is a desktop-only demo; FlashCap is not reachable from the WebAssembly build.")]
    static async Task CameraSource(Action<Bitmap> publish, CancellationToken token)
    {
        var devices = await new CaptureDevices().GetDescriptorsAsync(token).ConfigureAwait(false);
        var choice = devices.SelectMany(d => d.Characteristics.Where(c => c.PixelFormat != PixelFormats.Unknown)
            .Select(c => (Device: d, Format: c))).OrderBy(pair => Math.Abs(pair.Format.Width - 640) + Math.Abs(pair.Format.Height - 480)).FirstOrDefault();
        if (choice.Device == null) throw new InvalidOperationException("没有可用的摄像头。请检查设备和相机权限。");
        var completion = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        void Frame(PixelBufferScope scope)
        {
            try
            {
                if (token.IsCancellationRequested || completion.Task.IsCompleted) return;
                var bytes = scope.Buffer.ExtractImage();
                publish(ImageDecoder.Decode(bytes));
            }
            catch (Exception ex) { completion.TrySetException(ex); }
            finally { scope.ReleaseNow(); }
        }
        var camera = await choice.Device.OpenAsync(choice.Format, Frame, token).ConfigureAwait(false);
        try
        {
            await camera.StartAsync(token).ConfigureAwait(false);
            try { await completion.Task.WaitAsync(token).ConfigureAwait(false); }
            finally { await camera.StopAsync(CancellationToken.None).ConfigureAwait(false); }
        }
        finally { await camera.DisposeAsync().ConfigureAwait(false); }
    }
#else
    // The browser host has no camera capture backend yet.
    static Task CameraSource(Action<Bitmap> publish, CancellationToken token) =>
        Task.FromException(new NotSupportedException("当前平台不支持摄像头预览。"));
#endif

    sealed partial class InkDemo : Component
    {
        public bool Toolbar { get; set; }
        public bool Custom { get; set; }
        public InkToolbarTool Initial { get; set; }
        readonly State<string?> _saved = new((string?)null);
        readonly State<int> _count = new(0);
        readonly InkCanvas _ink = new() { InputDeviceTypes = InkInputDeviceTypes.All, Background = "#ffffff", InkColor = "#0067c0" };
        InkToolbar? _tools;
        protected override Node Build()
        {
            _ink.StrokesChanged = count => _count.Value = count;
            var stack = Stack();
            if (Toolbar)
            {
                _tools ??= new InkToolbar
                {
                    TargetInkCanvas = _ink, InitialControls = !Custom, ActiveTool = Custom ? InkToolbarTool.FountainPen : Initial,
                    Children = Custom ? [new InkToolbarToolButton { ToolKind = InkToolbarTool.FountainPen }, new InkToolbarHighlighterButton(), new InkToolbarEraserButton()] : [new InkToolbarFountainPenButton()]
                };
                stack.Children.Add(_tools);
            }
            stack.Children.Add(new Div { Style = "border:1px solid var(--aw-border);border-radius:4px;overflow:hidden;", Children = [_ink] });
            stack.Children.Add(Row(Command("撤销", _ink.Undo, _count.Value > 0), Command("清空", _ink.Clear), Command("保存笔迹", () => _saved.Value = _ink.Save()),
                Command("恢复笔迹", () => _ink.Load(_saved.Peek()!), _saved.Value != null), new UIText($"{_count.Value} 笔")));
            return stack;
        }
    }

    sealed partial class ChartDemo : Component
    {
        public int Mode { get; set; }
        public bool Sort { get; set; }
        public bool Horizontal { get; set; }
        readonly State<int?> _mode = new((int?)null);
        readonly State<bool> _labels = new(false), _sorted = new(false), _horizontal = new(false), _minor = new(false);
        protected override Node Build()
        {
            int mode = _mode.Value ?? Mode;
            bool sorted = Sort ^ _sorted.Value, horizontal = Horizontal ^ _horizontal.Value;
            var controls = Row(Command("条形图", () => _mode.Value = 0), Command("折线图", () => _mode.Value = 1), Command("面积图", () => _mode.Value = 2),
                Command(_labels.Value ? "隐藏标签" : "显示标签", () => _labels.Value = !_labels.Peek()), Command("切换网格", () => _minor.Value = !_minor.Peek()));
            if (mode == 0)
            {
                controls.Children.Add(Command(horizontal ? "纵向" : "横向", () => _horizontal.Value = !_horizontal.Peek()));
                controls.Children.Add(Command(sorted ? "原始顺序" : "按总量排序", () => _sorted.Value = !_sorted.Peek()));
            }
            ChartSeries Create(string name, bool second)
            {
                ChartSeries series = mode switch
                {
                    1 => new LineSeries { ShowDataMarkers = true, MarkerShape = second ? ChartMarker.Diamond : ChartMarker.Circle, StrokeDashStyle = second ? ChartDash.Dash : ChartDash.Solid },
                    2 => new AreaSeries(),
                    _ => new BarSeries { Orientation = horizontal ? ChartOrientation.Horizontal : ChartOrientation.Vertical }
                };
                series.Title = name; series.YValuesKey = name; series.XValuesKey = "months"; series.ShowDataLabels = _labels.Value;
                return series;
            }
            var chart = new Chart
            {
                ShowLegend = true, LegendTitle = "订单来源", AccessibleName = "上半年订单量", Height = 276,
                Data = new Dictionary<string, Samples>
                {
                    ["months"] = mode switch { 2 => new Samples("2025-01-01", "2025-02-01", "2025-03-01", "2025-04-01", "2025-05-01", "2025-06-01"), 1 => new Samples(1, 2, 3, 4, 5, 6), _ => new Samples("一月", "二月", "三月", "四月", "五月", "六月") },
                    ["线上"] = new Samples(33, 72, 49, 66, 54, 87), ["门店"] = new Samples(18, 30, 43, 26, 34, 52)
                },
                XAxis = mode switch
                {
                    1 => new LinearAxis { Label = "月份", Interval = 1 }, 2 => new DateTimeAxis { IntervalType = ChartIntervalType.Month, LabelFormat = "M月" },
                    _ => new CategoryAxis { SortKey = sorted ? ChartSortKey.Value : ChartSortKey.Index, SortOrder = sorted ? ChartSortOrder.Descending : ChartSortOrder.Ascending }
                },
                YAxis = new LinearAxis { Label = "订单量", Minimum = 0, Maximum = 100, Interval = 20, GridLines = _minor.Value ? ChartGridLines.Minor : ChartGridLines.Major },
                Series = [Create("线上", false), Create("门店", true)]
            };
            return Stack(chart, controls);
        }
    }
}
