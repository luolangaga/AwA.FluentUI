using System;
using System.Collections.Generic;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Xunit;
using global::Avalonia;
using global::Avalonia.Controls;
using global::Avalonia.Animation;
using global::Avalonia.Input;
using global::Avalonia.Layout;
using global::Avalonia.Media;
using global::Avalonia.Platform;
using global::Avalonia.Threading;
using global::Avalonia.VisualTree;

namespace AwA.FluentUI.Avalonia.Tests;

public sealed class FlipViewReleaseMotionTests(ITestOutputHelper output)
{
    [AvaloniaTheory]
    [InlineData(true, 60, false)]
    [InlineData(true, 25, false)]
    [InlineData(true, 60, true)]
    [InlineData(false, 60, false)]
    [InlineData(false, 25, false)]
    [InlineData(false, 60, true)]
    public void TheFirstRenderedReleaseFrameRetainsTheActualHeldBoundary(bool vertical, int drag, bool cancel)
    {
        var clock = new Frames();
        var (window, flip) = Show(vertical, clock);
        try
        {
            var changes = new List<int>();
            flip.SelectedIndexChanged += (_, e) => changes.Add(e.SelectedIndex);
            var start = flip.TranslatePoint(new Point(120, 110), window)!.Value;
            var end = start + (vertical ? new Vector(0, -drag) : new Vector(-drag, 0));
            using var touch = window.TouchBegin(start, RawInputModifiers.None);
            window.TouchMove(touch, end, RawInputModifiers.None);
            Flush(window);
            int held = Green(window, flip, vertical);
            Assert.Equal(drag, held);

            if (cancel) touch.Dispose();
            else window.TouchEnd(touch, end, RawInputModifiers.None);
            Flush(window);
            Assert.True(clock.Step(1000));
            int first = Green(window, flip, vertical);
            output.WriteLine($"Held green {held} DIP, first release-frame green {first} DIP");
            Assert.Equal(held, first);
            bool commit = !cancel && drag >= 40;
            Assert.Equal(commit ? new[] { 1 } : Array.Empty<int>(), changes);
            Assert.Equal(commit ? 1 : 0, flip.SelectedIndex);

            Assert.True(clock.Step(1024));
            int early = Green(window, flip, vertical);
            Assert.InRange(early, commit ? 126 : drag == 60 ? 30 : 12,
                commit ? 129 : drag == 60 ? 33 : 14);
            Assert.True(clock.Step(1080));
            int middle = Green(window, flip, vertical);
            Assert.InRange(middle, commit ? 176 : drag == 60 ? 8 : 3,
                commit ? 179 : drag == 60 ? 11 : 5);
            Assert.False(clock.Step(1333));
            int settled = Green(window, flip, vertical);
            Assert.Equal(commit ? 200 : 0, settled);
            Assert.Equal(commit ? new[] { 1 } : Array.Empty<int>(), changes);
            output.WriteLine($"Green pixels at t0/24/80/333ms: {first}/{early}/{middle}/{settled}.");
        }
        finally { window.Close(); }
    }

    [AvaloniaTheory]
    [InlineData(true, false)]
    [InlineData(false, true)]
    public void ReducedMotionOrPlatformPreferenceTakesTheFinalStateWithoutScheduling(bool reduceMotion, bool platformDisables)
    {
        var clock = new Frames();
        var (window, flip) = Show(true, clock, reduceMotion, !platformDisables);
        try
        {
            var start = flip.TranslatePoint(new Point(120, 110), window)!.Value;
            var end = start + new Vector(0, -60);
            using var touch = window.TouchBegin(start, RawInputModifiers.None);
            window.TouchMove(touch, end, RawInputModifiers.None);
            Flush(window);
            Assert.Equal(60, Green(window, flip, true));
            window.TouchEnd(touch, end, RawInputModifiers.None);
            Flush(window);
            Assert.Equal(1, flip.SelectedIndex);
            Assert.False(clock.IsQueued);
            Assert.Equal(200, Green(window, flip, true));
        }
        finally { window.Close(); }
    }

    [AvaloniaFact]
    public void LateShortReleaseUsesItsOwnThresholdAndReducedMotionCanFlushTheActiveAnimation()
    {
        var clock = new Frames();
        var (window, flip) = Show(true, clock);
        try
        {
            var changes = new List<int>();
            flip.SelectedIndexChanged += (_, e) => changes.Add(e.SelectedIndex);
            var start = flip.TranslatePoint(new Point(120, 110), window)!.Value;
            var end = start + new Vector(0, -60);
            using var touch = window.TouchBegin(start, RawInputModifiers.None);
            window.TouchMove(touch, end, RawInputModifiers.None);
            Flush(window);
            Assert.Equal(60, Green(window, flip, true));
            window.TouchEnd(touch, start + new Vector(0, -25), RawInputModifiers.None);
            Flush(window);
            Assert.Equal(0, flip.SelectedIndex);
            Assert.Empty(changes);
            Assert.True(clock.Step(100));
            Assert.Equal(60, Green(window, flip, true));
            Assert.True(clock.Step(124));
            Assert.InRange(Green(window, flip, true), 30, 33);
            flip.ReduceMotion = true;
            Flush(window);
            Assert.Equal(0, Green(window, flip, true));
            Assert.False(clock.Step(180)); // A queued frame becomes inert.
            Assert.Empty(changes);
        }
        finally { window.Close(); }
    }

    [AvaloniaFact]
    public void CallerTransitionKeepsOwnershipOfGestureAndProgrammaticPageChanges()
    {
        var clock = new Frames();
        var custom = new RecordingTransition();
        var (window, flip) = Show(true, clock);
        try
        {
            flip.PageTransition = custom;
            Flush(window);
            var start = flip.TranslatePoint(new Point(120, 110), window)!.Value;
            var end = start + new Vector(0, -60);
            using var touch = window.TouchBegin(start, RawInputModifiers.None);
            window.TouchMove(touch, end, RawInputModifiers.None);
            Flush(window);
            window.TouchEnd(touch, end, RawInputModifiers.None);
            Flush(window);
            Assert.Equal(1, flip.SelectedIndex);
            Assert.Equal(new[] { true }, custom.Directions);
            Assert.False(clock.IsQueued);
            flip.Previous();
            Flush(window);
            Assert.Equal(0, flip.SelectedIndex);
            Assert.Equal(new[] { true, false }, custom.Directions);
            Assert.False(clock.IsQueued);
        }
        finally { window.Close(); }
    }

    private sealed class RecordingTransition : IPageTransition
    {
        public List<bool> Directions { get; } = [];
        public Task Start(Visual? from, Visual? to, bool forward, CancellationToken cancellationToken)
        {
            Assert.NotNull(from);
            Assert.NotNull(to);
            Directions.Add(forward);
            return Task.CompletedTask;
        }
    }

    private static (Window, FlipView) Show(bool vertical, Frames clock, bool reduced = false, bool allowPlatform = true)
    {
        AwATheme.Install(Application.Current!);
        var constructor = typeof(FlipView).GetConstructor(BindingFlags.Instance | BindingFlags.NonPublic, null,
            [typeof(Action<TopLevel, Action<TimeSpan>>), typeof(Func<bool>)], null);
        Assert.NotNull(constructor);
        var flip = (FlipView)constructor.Invoke([(Action<TopLevel, Action<TimeSpan>>)clock.Request, (Func<bool>)(() => allowPlatform)]);
        flip.ItemsSource = new Control[]
        {
            new Border { Background = Brushes.Red },
            new Border { Background = Brushes.Lime },
        };
        flip.Orientation = vertical ? Orientation.Vertical : Orientation.Horizontal;
        flip.Width = flip.Height = 200;
        flip.ShowNavigation = false;
        flip.ReduceMotion = reduced;
        var window = new Window { Width = 420, Height = 320, Content = flip };
        window.Show();
        Flush(window);
        return (window, flip);
    }

    private static int Green(Window window, FlipView flip, bool vertical)
    {
        var at = flip.TranslatePoint(default, window)!.Value;
        using var frame = window.CaptureRenderedFrame();
        Assert.NotNull(frame);
        using var pixels = frame.Lock();
        var sample = new byte[4];
        int count = 0;
        for (var i = 0; i < 200; i++)
        {
            var x = (int)at.X + (vertical ? 110 : i);
            var y = (int)at.Y + (vertical ? i : 110);
            Marshal.Copy(IntPtr.Add(pixels.Address, y * pixels.RowBytes + x * 4), sample, 0, 4);
            if (sample[1] == 255 && sample[0] == 0 && sample[2] == 0) count++;
        }
        return count;
    }

    private static void Flush(Window window)
    {
        window.UpdateLayout();
        Dispatcher.UIThread.RunJobs();
        window.UpdateLayout();
        Dispatcher.UIThread.RunJobs();
    }

    private sealed class Frames
    {
        private Action<TimeSpan>? _frame;
        public bool IsQueued => _frame is not null;
        public void Request(TopLevel root, Action<TimeSpan> frame)
        {
            Assert.Null(_frame);
            _frame = frame;
        }
        public bool Step(double milliseconds)
        {
            var frame = _frame;
            _frame = null;
            frame?.Invoke(TimeSpan.FromMilliseconds(milliseconds));
            return _frame is not null;
        }
    }
}
