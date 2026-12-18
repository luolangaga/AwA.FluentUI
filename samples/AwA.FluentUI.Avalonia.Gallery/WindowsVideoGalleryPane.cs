using System.Runtime.Versioning;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Platform.Storage;
using Avalonia.Threading;
using Avalonia.VisualTree;
using AwA.FluentUI.Avalonia;
using NativeButton = Avalonia.Controls.Button;

namespace AwA.FluentUI.Avalonia.Gallery;

[SupportedOSPlatform("windows")]
internal sealed class WindowsVideoGalleryPane : ContentControl
{
    private readonly VideoFramePresenter _presenter = new();
    private readonly TextBlock _status = new() { Text = "Local video starts muted", TextWrapping = global::Avalonia.Media.TextWrapping.Wrap };
    private readonly NativeButton _open = new() { Content = "Open local video" };
    private readonly NativeButton _play = new() { Content = "Play", IsEnabled = false };
    private readonly NativeButton _pause = new() { Content = "Pause", IsEnabled = false };
    private readonly NativeButton _rewind = new() { Content = "Back to start", IsEnabled = false };
    private readonly NativeButton _skipToFour = new() { Content = "Skip to 4 seconds", IsEnabled = false };
    private readonly TextBlock _pickerStatus = new() { TextWrapping = global::Avalonia.Media.TextWrapping.Wrap };
    private readonly TextBlock _pickerSelection = new() { TextWrapping = global::Avalonia.Media.TextWrapping.Wrap };
    private int _pickerGeneration;
    private bool _pickerInProgress;
    private readonly MutedPlayerAcceptance? _acceptance;
    private readonly Slider _seek = new() { Minimum = 0, Maximum = 1, IsEnabled = false };
    private readonly DispatcherTimer _seekDelay = new() { Interval = TimeSpan.FromMilliseconds(130) };
    private bool _updatingSlider;
    private Transport? _playback;
    private readonly MediaPlaybackController? _libraryController;
    private readonly DispatcherTimer? _libraryClock;
    private MutedGalleryPlaybackAdapter? _libraryAdapter;
    private readonly global::Avalonia.Controls.CheckBox _useAv = new() { Content = "Use Windows A/V engine on open", IsChecked = true };
    private readonly global::Avalonia.Controls.CheckBox _enableAudio = new() { Content = "Enable this video's sound", IsChecked = false, IsEnabled = false };
    private bool _detached, _acceptanceOpened;

    public WindowsVideoGalleryPane(MutedPlayerAcceptance? acceptance = null)
    {
        _acceptance = acceptance;
        if (acceptance?.UseLibraryTransport == true)
        {
            _libraryController = new MediaPlaybackController();
            _libraryClock = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(100) };
        }
        HorizontalContentAlignment = HorizontalAlignment.Stretch;
        VerticalContentAlignment = VerticalAlignment.Stretch;
        var toolbar = new WrapPanel { Orientation = Orientation.Horizontal, ItemSpacing = 6, LineSpacing = 4 };
        if (acceptance is null)
        {
            toolbar.Children.Add(_open);
            _open.Click += async (_, _) => await OpenFileAsync();
            _enableAudio.IsCheckedChanged += (_, _) => RunTransport(session => session.SetMuted?.Invoke(_enableAudio.IsChecked != true));
        }
        else
        {
            _status.Text = "Opening the approved fixture. Audio is permanently muted in this window.";
            NameForAutomation(_presenter, "Player Surface", "AcceptancePlayerSurface");
            NameForAutomation(_play, "Play", "AcceptancePlayerPlay");
            NameForAutomation(_pause, "Pause", "AcceptancePlayerPause");
            NameForAutomation(_skipToFour, "Skip to 4 seconds", "AcceptancePlayerSkipToFour");
            _skipToFour.Click += (_, _) => { _seekDelay.Stop(); SeekCurrent(TimeSpan.FromSeconds(4)); };
            global::Avalonia.Automation.AutomationProperties.SetAutomationId(_status, "AcceptancePlayerStatus");
            if (acceptance.ExercisePicker)
            {
                _open.Content = "Open approved video";
                _open.IsEnabled = false;
                NameForAutomation(_open, "Open approved video", "AcceptancePickerOpen");
                _open.Click += async (_, _) => await OpenApprovedPickerAsync();
                toolbar.Children.Add(_open);
                _pickerStatus.Text = "Preparing the initial muted fixture.";
                _pickerSelection.Text = "Selection 0: none";
                global::Avalonia.Automation.AutomationProperties.SetAutomationId(_pickerStatus, "AcceptancePickerStatus");
                global::Avalonia.Automation.AutomationProperties.SetAutomationId(_pickerSelection, "AcceptancePickerSelection");
            }
        }
        toolbar.Children.Add(_play);
        toolbar.Children.Add(_pause);
        toolbar.Children.Add(_rewind);
        if (acceptance is not null)
            toolbar.Children.Add(_skipToFour);
        _play.Click += (_, _) => RunTransport(session => session.Play());
        _pause.Click += (_, _) => RunTransport(session => session.Pause());
        _rewind.Click += (_, _) => { _seekDelay.Stop(); SeekCurrent(TimeSpan.Zero); };

        global::Avalonia.Automation.AutomationProperties.SetName(_seek, "Video position");
        _seek.ValueChanged += (_, _) =>
        {
            if (_updatingSlider || !_seek.IsEnabled || _playback is null) return;
            _seekDelay.Stop();
            _seekDelay.Start();
        };
        _seekDelay.Tick += (_, _) =>
        {
            _seekDelay.Stop();
            if (_playback?.GetDuration() is not { } duration || _detached) return;
            SeekCurrent(TimeSpan.FromSeconds(Math.Clamp(_seek.Value, 0, duration.TotalSeconds)));
        };
        var controls = new StackPanel { Spacing = 5, Children = { toolbar } };
        if (acceptance is null)
        {
            controls.Children.Add(_useAv);
            controls.Children.Add(_enableAudio);
        }
        if (acceptance?.ExercisePicker == true)
        {
            controls.Children.Add(_pickerSelection);
            controls.Children.Add(_pickerStatus);
        }
        controls.Children.Add(_seek);
        if (_libraryController is null)
            controls.Children.Add(_status);
        Content = _libraryController is not null ? CreateLibraryAcceptanceContent() : new MediaPlayerElement(_presenter)
        {
            PreferredHeight = acceptance?.Narrow == true ? 156 : (acceptance is null ? 340 : 523),
            AreTransportControlsEnabled = true,
            TransportControls = controls,
        };
        AttachedToVisualTree += async (_, _) =>
        {
            _detached = false;
            if (_acceptance is { } fixture && !_acceptanceOpened)
            {
                _acceptanceOpened = true;
                var opened = await OpenLocalPathAsync(fixture.FilePath);
                if (fixture.ExercisePicker && !_detached)
                {
                    _pickerStatus.Text = opened ? "Initial fixture ready. Audio is muted." : "Initial fixture could not be opened.";
                    _open.IsEnabled = true;
                }
            }
            else if (_acceptance is null)
                _open.IsEnabled = true;
        };
        DetachedFromVisualTree += (_, _) =>
        {
            _detached = true;
            _seekDelay.Stop();
            _libraryClock?.Stop();
            _libraryController?.SetBackend(null);
            _libraryAdapter = null;
            var old = _playback;
            _playback = null;
            SetTransport(false);
            if (old is not null) _ = DisposePlaybackAsync(old);
        };
    }

    private Control CreateLibraryAcceptanceContent()
    {
        var player = new MediaPlayerElement(_presenter)
        {
            PreferredHeight = 420, Controller = _libraryController, UseDefaultTransportControls = true,
            AreTransportControlsEnabled = true,
        };
        NameForAutomation(_presenter, "Player Surface", "AcceptanceLibrarySurface");
        NameForAutomation(_status, "Opening | 0.00s | A/V engine, muted", "AcceptanceLibraryStatus");
        _status.Text = "Opening | 0.00s | A/V engine, muted";
        var seekFour = new NativeButton { Content = "Seek to 4 seconds", IsEnabled = false };
        NameForAutomation(seekFour, "Seek to 4 seconds", "AcceptanceLibrarySeekToFour");
        seekFour.Click += (_, _) => player.Seek(TimeSpan.FromSeconds(4));
        var tools = new StackPanel { Spacing = 4, Margin = new Thickness(12), Children = { seekFour, _status } };
        DockPanel.SetDock(tools, Dock.Bottom);
        var dock = new DockPanel { Children = { tools, player } };

        void NameDefaultButtons()
        {
            if (_detached) return;
            var press = player.GetVisualDescendants().OfType<NativeButton>().FirstOrDefault(p => p.Name == "PART_PlayPause");
            var stop = player.GetVisualDescendants().OfType<NativeButton>().FirstOrDefault(p => p.Name == "PART_Stop");
            var seek = player.GetVisualDescendants().OfType<global::Avalonia.Controls.Slider>().FirstOrDefault(p => p.Name == "PART_Seek");
            if (press is not null)
                NameForAutomation(press, _libraryController!.Snapshot.IsPlaying ? "Pause" : "Play", "AcceptanceLibraryPlayPause");
            if (stop is not null)
                NameForAutomation(stop, "Stop", "AcceptanceLibraryStop");
            if (seek is not null)
                NameForAutomation(seek, "Playback position", "AcceptanceLibrarySeek");
        }
        player.LayoutUpdated += (_, _) => NameDefaultButtons();
        _libraryController!.PlaybackChanged += (_, args) =>
        {
            if (_detached) return;
            var snapshot = args.Current;
            var status = FormattableString.Invariant($"{snapshot.State} | {snapshot.Position.TotalSeconds:F2}s | A/V engine, muted");
            _status.Text = status;
            global::Avalonia.Automation.AutomationProperties.SetName(_status, status);
            seekFour.IsEnabled = snapshot.Duration >= TimeSpan.FromSeconds(4) &&
                snapshot.State is MediaPlaybackState.Ready or MediaPlaybackState.Playing or MediaPlaybackState.Paused or MediaPlaybackState.Stopped;
            // Run after the default transport updates its own state-dependent localized name.
            Dispatcher.UIThread.Post(NameDefaultButtons);
        };

        _libraryClock!.Tick += (_, _) => _libraryAdapter?.Poll();
        return dock;
    }

    private void ConnectLibraryTransport(Transport transport)
    {
        if (_libraryController is null || transport.GetIsPlaying is null || transport.GetHasEnded is null)
            return;
        _libraryAdapter = new MutedGalleryPlaybackAdapter(transport.GetDuration, transport.GetIsPlaying,
            transport.GetHasEnded, transport.Play, transport.Pause, transport.Seek);
        _libraryController.SetBackend(_libraryAdapter, ownsBackend: true);
        _libraryClock!.Start();
    }

    private static void NameForAutomation(Control control, string name, string id)
    {
        global::Avalonia.Automation.AutomationProperties.SetName(control, name);
        global::Avalonia.Automation.AutomationProperties.SetAutomationId(control, id);
    }

    private async Task OpenFileAsync()
    {
        if (_acceptance is not null || TopLevel.GetTopLevel(this) is not { } owner || _detached) return;
        _open.IsEnabled = false;
        try
        {
            var types = new FilePickerFileType("Local video") { Patterns = ["*.mp4", "*.m4v", "*.wmv", "*.avi"] };
            using var choice = await FluentFilePicker.OpenFileAsync(owner, "Choose a local video", [types]);
            if (choice is null || _detached) return;
            if (!choice.Path.IsFile)
            {
                _status.Text = "A local video file is required.";
                return;
            }

            await OpenLocalPathAsync(choice.Path.LocalPath);
        }
        catch (Exception e)
        {
            if (!_detached) _status.Text = $"Could not open the file picker ({e.GetType().Name}).";
        }
        finally
        {
            if (!_detached) _open.IsEnabled = true;
        }
    }

    private async Task OpenApprovedPickerAsync()
    {
        if (_acceptance is not { ExercisePicker: true } fixture ||
            _detached || _pickerInProgress || TopLevel.GetTopLevel(this) is not { } owner)
            return;

        _pickerInProgress = true;
        _open.IsEnabled = false;
        IReadOnlyList<IStorageFile>? files = null;
        try
        {
            // Suggest only the approved baseline's parent; the result is validated separately.
            using var folder = await owner.StorageProvider.TryGetFolderFromPathAsync(Path.GetDirectoryName(fixture.FilePath)!);
            if (_detached)
                return;

            files = await FluentFilePicker.OpenFilesAsync(owner, new FilePickerOpenOptions
            {
                Title = MutedPlayerAcceptance.PickerDialogTitle,
                AllowMultiple = false,
                SuggestedStartLocation = folder,
                FileTypeFilter = [new FilePickerFileType("Approved WMV fixture") { Patterns = ["*.wmv"] }],
            });

            if (_detached)
                return;
            if (files.Count == 0)
            {
                _pickerStatus.Text = "Picker canceled. Selected video kept.";
                return;
            }
            if (files.Count != 1 || !files[0].Path.IsFile)
            {
                _pickerStatus.Text = "Picker refused the selection. Selected video kept.";
                return;
            }

            // Open() validates the canonical project path, link attributes and approved
            // SHA-256 before any selection reaches the actual media decoder.
            var selected = MutedPlayerAcceptance.Open(files[0].Path.LocalPath);
            var opened = await OpenLocalPathAsync(selected.FilePath, selected);
            if (!_detached)
                _pickerStatus.Text = opened ? "Approved video opened. Audio is muted." : "Approved video could not be opened. Selected video kept.";
        }
        catch (Exception e) when (e is ArgumentException or IOException or UnauthorizedAccessException)
        {
            if (!_detached)
                _pickerStatus.Text = "Picker refused the selection. Selected video kept.";
        }
        catch (Exception)
        {
            if (!_detached)
                _pickerStatus.Text = "Native picker failed. Selected video kept.";
        }
        finally
        {
            if (files is not null)
                foreach (var file in files) file.Dispose();
            _pickerInProgress = false;
            if (!_detached)
                _open.IsEnabled = true;
        }
    }

    private async Task<bool> OpenLocalPathAsync(string path, MutedPlayerAcceptance? sourceLease = null)
    {
        Transport? replacement = null;
        var unownedLease = sourceLease;
        try
        {
            Transport? candidate = null;
            async ValueTask Present(DecodedVideoFrame frame, CancellationToken cancellation)
            {
                await Dispatcher.UIThread.InvokeAsync(() =>
                {
                    cancellation.ThrowIfCancellationRequested();
                    if (_detached || !ReferenceEquals(_playback, candidate)) return;
                    _presenter.Present(frame);
                    if (_libraryAdapter is { } adapter)
                    {
                        adapter.Presented(frame.Timestamp);
                        return;
                    }
                    if (!_seekDelay.IsEnabled) UpdateSlider(frame.Timestamp, candidate?.GetDuration());
                    var mode = candidate?.HasAudio() == true
                        ? (_enableAudio.IsChecked == true ? "A/V engine" : "A/V engine, muted")
                        : "video only";
                    _status.Text = $"{frame.Timestamp.TotalSeconds:F2}s  {frame.Width} x {frame.Height}  {mode}";
                });
            }

            var acceptance = _acceptance is not null;
            var useAv = acceptance || _useAv.IsChecked == true;
            try
            {
                candidate = OpenTransport(path, Present, useAv, allowAudioControl: !acceptance, sourceLease: unownedLease);
                unownedLease = null;
                replacement = candidate;
                await candidate.Ready;
            }
            catch (Exception) when (!acceptance && useAv && !_detached)
            {
                if (replacement is not null) await DisposePlaybackAsync(replacement);
                candidate = OpenTransport(path, Present, false);
                replacement = candidate;
                await candidate.Ready;
            }

            if (_detached) return false;
            var previous = _playback;
            _playback = candidate;
            replacement = null;
            _presenter.Clear();
            _enableAudio.IsChecked = false;
            _enableAudio.IsEnabled = !acceptance && candidate.HasAudio();
            _status.Text = candidate.IsEngine ? "Ready. Press Play to preview the muted video." : "Preparing video-only preview...";
            if (_acceptance?.ExercisePicker == true)
                _pickerSelection.Text = $"Selection {++_pickerGeneration}: {Path.GetFileName(path)}";
            SetTransport(true);
            ConnectLibraryTransport(candidate);
            _seekDelay.Stop();
            UpdateSlider(TimeSpan.Zero, candidate.GetDuration());
            // The reader fallback can preview while paused; wait for Play on the A/V engine.
            if (!candidate.IsEngine) candidate.Seek(TimeSpan.Zero);
            _ = ObserveAsync(candidate);
            if (previous is not null) await DisposePlaybackAsync(previous);
            return true;
        }
        catch (Exception e)
        {
            if (!_detached && sourceLease is null)
            {
                if (_libraryController is not null)
                {
                    _status.Text = "Error | 0.00s | A/V engine, muted";
                    global::Avalonia.Automation.AutomationProperties.SetName(_status, _status.Text);
                }
                else
                    _status.Text = $"Could not open the selected video ({e.GetType().Name}).";
            }
            return false;
        }
        finally
        {
            unownedLease?.Dispose();
            if (replacement is not null) await DisposePlaybackAsync(replacement);
        }
    }

    private async Task ObserveAsync(Transport current)
    {
        try { await current.Completion; }
        catch (Exception e)
        {
            if (!_detached && ReferenceEquals(_playback, current))
            {
                if (_libraryAdapter is { } adapter)
                {
                    _libraryClock?.Stop();
                    adapter.Fail(e);
                }
                else
                    _status.Text = $"Video decoder stopped ({e.GetType().Name}).";
                _playback = null;
                SetTransport(false);
                await DisposePlaybackAsync(current);
            }
        }
    }

    private static async Task DisposePlaybackAsync(Transport playback)
    {
        try { await playback.DisposeAsync(); }
        catch { /* A decoding error is reported by the caller or observed separately. */ }
        finally { playback.SourceLease?.Dispose(); }
    }

    private void SeekCurrent(TimeSpan value)
    {
        if (_playback is not { } playback) return;
        try
        {
            playback.Seek(value);
            _status.Text = $"Seeking to {value.TotalSeconds:F2}s";
            UpdateSlider(value, playback.GetDuration());
        }
        catch (ObjectDisposedException) { }
    }

    private void UpdateSlider(TimeSpan value, TimeSpan? duration)
    {
        _updatingSlider = true;
        try
        {
            _seek.IsEnabled = duration is { } d && d > TimeSpan.Zero && _playback is not null;
            _seek.Maximum = _seek.IsEnabled ? duration!.Value.TotalSeconds : 1;
            _seek.Value = _seek.IsEnabled ? Math.Clamp(value.TotalSeconds, 0, _seek.Maximum) : 0;
        }
        finally { _updatingSlider = false; }
    }

    private void SetTransport(bool enabled)
    {
        _play.IsEnabled = _pause.IsEnabled = _rewind.IsEnabled = enabled;
        _skipToFour.IsEnabled = enabled && _playback?.GetDuration() is { } duration && duration >= TimeSpan.FromSeconds(4);
        if (!enabled) { _enableAudio.IsEnabled = false; UpdateSlider(TimeSpan.Zero, null); }
    }

    private void RunTransport(Action<Transport> operation)
    {
        if (_playback is not { } current) return;
        try { operation(current); }
        catch (ObjectDisposedException) { }
    }

    private static Transport OpenTransport(string source, Func<DecodedVideoFrame, CancellationToken, ValueTask> present,
        bool useAv, bool allowAudioControl = true, MutedPlayerAcceptance? sourceLease = null)
    {
        if (useAv)
        {
            var engine = new WindowsMediaEnginePlayback(source, present);
            if (!allowAudioControl && !engine.IsMuted)
                engine.SetMuted(true);
            return new(true, engine.Ready, engine.Completion, () => engine.Duration, () => engine.HasAudio,
                engine.Play, engine.Pause, engine.Seek, allowAudioControl ? engine.SetMuted : null, engine.DisposeAsync, sourceLease,
                () => engine.IsPlaying, () => engine.HasEnded);
        }

        var video = new WindowsVideoPlayback(source, present);
        return new(false, video.Ready, video.Completion, () => video.Duration, () => false,
            video.Play, video.Pause, video.Seek, null, video.DisposeAsync);
    }

    private sealed record Transport(
        bool IsEngine, Task Ready, Task Completion,
        Func<TimeSpan?> GetDuration, Func<bool> HasAudio,
        Action Play, Action Pause, Action<TimeSpan> Seek, Action<bool>? SetMuted, Func<ValueTask> DisposeAsync,
        MutedPlayerAcceptance? SourceLease = null,
        Func<bool>? GetIsPlaying = null, Func<bool>? GetHasEnded = null);
}
