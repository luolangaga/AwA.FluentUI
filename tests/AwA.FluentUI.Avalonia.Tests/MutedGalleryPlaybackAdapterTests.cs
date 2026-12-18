using System;
using System.Collections.Generic;
using Xunit;
using AwA.FluentUI.Avalonia.Gallery;

namespace AwA.FluentUI.Avalonia.Tests;

public sealed class MutedGalleryPlaybackAdapterTests
{
    [Fact]
    public void NativeCommandMailboxIsNotAFrameAcknowledgement()
    {
        var commands = new List<string>();
        bool playing = false, ended = false;
        using var adapter = new MutedGalleryPlaybackAdapter(() => At(20), () => playing, () => ended,
            () => { commands.Add("play"); playing = true; },
            () => { commands.Add("pause"); playing = false; },
            time => commands.Add("seek:" + time.TotalSeconds));
        var states = new List<MediaPlaybackSnapshot>();
        adapter.PlaybackChanged += (_, _) => states.Add(adapter.Snapshot);
        Assert.Equal(MediaPlaybackState.Ready, adapter.Snapshot.State);
        adapter.Play();
        Assert.Empty(states);
        Assert.Equal(MediaPlaybackState.Ready, adapter.Snapshot.State);
        adapter.Presented(At(2.68));
        Assert.Equal(MediaPlaybackState.Playing, adapter.Snapshot.State);
        adapter.Pause();
        adapter.Seek(At(4));
        Assert.Equal(MediaPlaybackState.Paused, adapter.Snapshot.State);
        Assert.Equal(At(2.68), adapter.Snapshot.Position);
        adapter.Poll();
        Assert.Equal(At(2.68), adapter.Snapshot.Position);
        Assert.False(playing);
        adapter.Presented(At(4.04));
        Assert.Equal(MediaPlaybackState.Paused, adapter.Snapshot.State);
        Assert.Equal(At(4.04), adapter.Snapshot.Position);

        adapter.Stop();
        Assert.Equal(MediaPlaybackState.Paused, adapter.Snapshot.State);
        Assert.Equal(At(4.04), adapter.Snapshot.Position);
        adapter.Presented(At(.02));
        Assert.Equal(MediaPlaybackState.Stopped, adapter.Snapshot.State);
        Assert.Equal(At(.02), adapter.Snapshot.Position);
        Assert.Equal(new[] { "play", "pause", "seek:4", "pause", "seek:0" }, commands);

        ended = true;
        adapter.Poll();
        Assert.Equal(MediaPlaybackState.Ended, adapter.Snapshot.State);
        var count = states.Count;
        adapter.Poll();
        Assert.Equal(count, states.Count);
    }

    [Fact]
    public void FaultAndDisposalIgnoreObsoletePresentation()
    {
        using var adapter = new MutedGalleryPlaybackAdapter(() => At(20), () => false, () => false,
            () => { }, () => { }, _ => { });
        int changes = 0;
        adapter.PlaybackChanged += (_, _) => changes++;
        adapter.Presented(At(1));
        adapter.Fail(new InvalidOperationException("decoder fault"));
        Assert.Equal(MediaPlaybackState.Error, adapter.Snapshot.State);
        Assert.Equal("decoder fault", adapter.Snapshot.ErrorMessage);
        Assert.False(adapter.Snapshot.CanSeek);
        var last = adapter.Snapshot;
        adapter.Dispose();
        adapter.Presented(At(2));
        adapter.Poll();
        Assert.Equal(2, changes);
        Assert.Equal(last, adapter.Snapshot);
        Assert.Throws<ObjectDisposedException>(() => adapter.Seek(At(4)));
    }

    private static TimeSpan At(double seconds) => TimeSpan.FromSeconds(seconds);
}
