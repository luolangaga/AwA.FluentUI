using System;
using System.Threading.Tasks;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Xunit;
using global::Avalonia;
using global::Avalonia.Controls;
using global::Avalonia.Controls.Primitives;
using global::Avalonia.Controls.Primitives.PopupPositioning;
using global::Avalonia.Controls.Templates;
using global::Avalonia.Data;
using global::Avalonia.Input;
using global::Avalonia.Input.Raw;
using global::Avalonia.Media;
using global::Avalonia.Reactive;
using global::Avalonia.Threading;
using NativeButton = global::Avalonia.Controls.Button;
using NativeToolTip = global::Avalonia.Controls.ToolTip;

namespace AwA.FluentUI.Avalonia.Tests;

public sealed class ToolTipPlacementTests
{
    [AvaloniaTheory]
    [InlineData(PlacementMode.Top)]
    [InlineData(PlacementMode.BottomEdgeAlignedLeft)]
    [InlineData(PlacementMode.Left)]
    [InlineData(PlacementMode.RightEdgeAlignedBottom)]
    public void NativeTipUsesTheTransformedExternalRectangleAndOnlyTheChosenServiceAxis(PlacementMode mode)
    {
        var (window, owner, target, _) = ShowOwners();
        var tip = MakeTip(owner, mode);
        var local = new Rect(10, 8, 36, 18);
        target.RenderTransform = new RotateTransform(30);
        ToolTipService.SetPlacementTarget(owner, target);
        ToolTipService.SetPlacementRect(owner, local);
        ToolTipService.SetHorizontalOffset(owner, 13);
        ToolTipService.SetVerticalOffset(owner, 17);
        try
        {
            Flush(window);
            Assert.True(ToolTipService.Show(owner));
            Flush(window);
            Assert.Same(tip, NativeToolTip.GetTip(owner));
            Assert.Equal(PlacementMode.Custom, NativeToolTip.GetPlacement(owner));
            Assert.Equal(0, NativeToolTip.GetHorizontalOffset(owner));
            Assert.Equal(0, NativeToolTip.GetVerticalOffset(owner));
            var anchor = Aabb(target, local, window);
            var actual = Aabb(tip, new Rect(tip.Bounds.Size), window);
            switch (mode)
            {
                case PlacementMode.Top:
                    Near(anchor.Top - 17, actual.Bottom);
                    Near(anchor.Center.X, actual.Center.X);
                    break;
                case PlacementMode.BottomEdgeAlignedLeft:
                    Near(anchor.Bottom + 17, actual.Top);
                    Near(anchor.Left, actual.Left);
                    break;
                case PlacementMode.Left:
                    Near(anchor.Left - 13, actual.Right);
                    Near(anchor.Center.Y, actual.Center.Y);
                    break;
                case PlacementMode.RightEdgeAlignedBottom:
                    Near(anchor.Right + 13, actual.Left);
                    Near(anchor.Bottom, actual.Bottom);
                    break;
            }
        }
        finally { window.Close(); }
    }

    [AvaloniaFact]
    public void UnavailableExternalTargetFallsBackToOwnerAndZeroAndSignedOffsetsStayDistinct()
    {
        var (window, owner, target, canvas) = ShowOwners();
        var foreignTarget = new Border { Width = 80, Height = 40 };
        var foreign = new Window { Width = 250, Height = 150, Content = foreignTarget };
        foreign.Show();
        var tip = MakeTip(owner, PlacementMode.Top);
        var subRect = new Rect(8, 6, 26, 14);
        ToolTipService.SetPlacementRect(owner, subRect);
        ToolTipService.SetPlacementTarget(owner, foreignTarget);
        ToolTipService.SetHorizontalOffset(owner, 70);
        try
        {
            Assert.Equal(6, ToolTipService.GetSideOffset(owner));
            AssertOffset(6, subRect);
            ToolTipService.SetVerticalOffset(owner, 0);
            AssertOffset(0, subRect);
            ToolTipService.SetVerticalOffset(owner, -21);
            AssertOffset(-21, subRect);
            ToolTipService.SetPlacementTarget(owner, target);
            target.IsVisible = false;
            ToolTipService.SetVerticalOffset(owner, 4);
            AssertOffset(4, subRect);
            target.IsVisible = true;
            canvas.Children.Remove(target);
            ToolTipService.SetPlacementRect(owner, new Rect(0, 0, -1, 20));
            AssertOffset(4, new Rect(owner.Bounds.Size));
        }
        finally
        {
            foreign.Close();
            window.Close();
        }

        void AssertOffset(double gap, Rect rect)
        {
            Flush(window);
            Assert.True(ToolTipService.Show(owner));
            Flush(window);
            var actual = Aabb(tip, new Rect(tip.Bounds.Size), window);
            var anchor = Aabb(owner, rect, window);
            Near(anchor.Top - gap, actual.Bottom);
            Near(anchor.Center.X, actual.Center.X);
            ToolTipService.Hide(owner);
            Flush(window);
        }
    }

    [AvaloniaFact]
    public void LocalNativeBindingsWinAndRemovingServiceRestoresTheOriginalTooltip()
    {
        var (window, owner, target, _) = ShowOwners();
        var old = new NativeToolTip { Content = "previous" };
        NativeToolTip.SetTip(owner, old);
        var binding = new NativeBindings();
        binding.SetValue(NativeBindings.Placement, PlacementMode.Bottom);
        binding.SetValue(NativeBindings.OffsetX, 7d);
        binding.SetValue(NativeBindings.OffsetY, 11d);
        using var position = owner.Bind(NativeToolTip.PlacementProperty, binding.GetObservable(NativeBindings.Placement), BindingPriority.LocalValue);
        using var offsetX = owner.Bind(NativeToolTip.HorizontalOffsetProperty, binding.GetObservable(NativeBindings.OffsetX), BindingPriority.LocalValue);
        using var offsetY = owner.Bind(NativeToolTip.VerticalOffsetProperty, binding.GetObservable(NativeBindings.OffsetY), BindingPriority.LocalValue);
        var tip = MakeTip(owner, PlacementMode.Top);
        ToolTipService.SetPlacementTarget(owner, target);
        ToolTipService.SetPlacementRect(owner, new Rect(0, 0, 5, 5));
        ToolTipService.SetVerticalOffset(owner, 37);
        try
        {
            Assert.True(ToolTipService.Show(owner));
            Flush(window);
            var actual = Aabb(tip, new Rect(tip.Bounds.Size), window);
            var anchor = Aabb(owner, new Rect(owner.Bounds.Size), window);
            Near(anchor.Center.X + 7, actual.Center.X);
            Near(anchor.Bottom + 11, actual.Top);
            Assert.Equal(PlacementMode.Bottom, NativeToolTip.GetPlacement(owner));
            Assert.Equal(7, NativeToolTip.GetHorizontalOffset(owner));
            Assert.Equal(11, NativeToolTip.GetVerticalOffset(owner));

            int calls = 0;
            CustomPopupPlacementCallback callback = parameters =>
            {
                calls++;
                parameters.Anchor = PopupAnchor.Right;
                parameters.Gravity = PopupGravity.Right;
            };
            ToolTipService.Hide(owner);
            binding.SetValue(NativeBindings.Callback, callback);
            using var customPosition = owner.Bind(NativeToolTip.CustomPopupPlacementCallbackProperty,
                binding.GetObservable(NativeBindings.Callback), BindingPriority.LocalValue);
            binding.SetValue(NativeBindings.Placement, PlacementMode.Custom);
            Assert.True(ToolTipService.Show(owner));
            Flush(window);
            Assert.True(calls > 0);
            Assert.Same(callback, NativeToolTip.GetCustomPopupPlacementCallback(owner));
            actual = Aabb(tip, new Rect(tip.Bounds.Size), window);
            Near(anchor.Right + 7, actual.Left);
            Near(anchor.Center.Y + 11, actual.Center.Y);

            ToolTipService.SetTip(owner, null);
            Flush(window);
            Assert.False(ToolTipService.GetIsOpen(owner));
            Assert.Same(old, NativeToolTip.GetTip(owner));
            Assert.Same(callback, NativeToolTip.GetCustomPopupPlacementCallback(owner));
            Assert.Equal(11, NativeToolTip.GetVerticalOffset(owner));
            binding.SetValue(NativeBindings.OffsetY, 34d);
            Assert.Equal(34, NativeToolTip.GetVerticalOffset(owner));
        }
        finally { window.Close(); }
    }

    private sealed class NativeBindings : AvaloniaObject
    {
        public static readonly StyledProperty<PlacementMode> Placement =
            AvaloniaProperty.Register<NativeBindings, PlacementMode>("Placement");
        public static readonly StyledProperty<double> OffsetX = AvaloniaProperty.Register<NativeBindings, double>("OffsetX");
        public static readonly StyledProperty<double> OffsetY = AvaloniaProperty.Register<NativeBindings, double>("OffsetY");
        public static readonly StyledProperty<CustomPopupPlacementCallback?> Callback =
            AvaloniaProperty.Register<NativeBindings, CustomPopupPlacementCallback?>("Callback");
    }

    [AvaloniaFact]
    public void NativeCollisionFlipKeepsOutwardGapAndKeyboardEscapeClosesWithoutReparentingOwner()
    {
        var (window, owner, _, canvas) = ShowOwners();
        Canvas.SetTop(owner, 4);
        var tip = MakeTip(owner, PlacementMode.Top);
        ToolTipService.SetVerticalOffset(owner, 13);
        try
        {
            Flush(window);
            Assert.True(owner.Focus(NavigationMethod.Tab));
            Flush(window);
            Assert.True(ToolTipService.GetIsOpen(owner));
            var actual = Aabb(tip, new Rect(tip.Bounds.Size), window);
            var anchor = Aabb(owner, new Rect(owner.Bounds.Size), window);
            Near(anchor.Bottom + 13, actual.Top);
            Assert.Same(canvas, owner.Parent);
            Assert.True(owner.IsFocused);
            window.KeyPressQwerty(PhysicalKey.Escape, RawInputModifiers.None);
            window.KeyReleaseQwerty(PhysicalKey.Escape, RawInputModifiers.None);
            Flush(window);
            Assert.False(ToolTipService.GetIsOpen(owner));
            Assert.True(owner.IsFocused);
        }
        finally { window.Close(); }
    }

    [AvaloniaFact]
    public void OpenNativeTipTracksExternalLayoutAndLocalRectThenFallsBackWithoutReopening()
    {
        var (window, owner, target, canvas) = ShowOwners();
        var tip = MakeTip(owner, PlacementMode.Top);
        var local = new Rect(10, 8, 36, 18);
        ToolTipService.SetPlacementTarget(owner, target);
        ToolTipService.SetPlacementRect(owner, local);
        ToolTipService.SetVerticalOffset(owner, 12);
        int openings = 0, openStates = 0;
        NativeToolTip.AddToolTipOpeningHandler(owner, (_, _) => openings++);
        owner.PropertyChanged += (_, e) =>
        {
            if (e.Property == NativeToolTip.IsOpenProperty) openStates++;
        };
        try
        {
            Assert.True(owner.Focus(NavigationMethod.Tab));
            Flush(window);
            var nativePopup = Assert.IsType<Popup>(tip.Parent);
            Check(target, local);

            Canvas.SetLeft(target, 340);
            Canvas.SetTop(target, 240);
            Flush(window);
            Check(target, local);

            local = new Rect(26, 16, 16, 14);
            ToolTipService.SetPlacementRect(owner, local);
            Flush(window);
            Check(target, local);

            target.IsVisible = false;
            Flush(window);
            Check(owner, local);
            target.IsVisible = true;
            Flush(window);
            Check(target, local);

            canvas.Children.Remove(target);
            Flush(window);
            Check(owner, local);

            ToolTipService.Hide(owner);
            Flush(window);
            Assert.False(nativePopup.IsSet(Popup.PlacementRectProperty));
            Canvas.SetLeft(owner, 120);
            Flush(window);
            Assert.False(nativePopup.IsSet(Popup.PlacementRectProperty));

            void Check(Control anchorControl, Rect anchorRect)
            {
                Assert.Same(nativePopup, tip.Parent);
                Assert.Same(owner, nativePopup.PlacementTarget);
                Assert.True(nativePopup.IsOpen);
                Assert.True(owner.IsFocused);
                Assert.Equal(1, openings);
                Assert.Equal(1, openStates);
                var actual = Aabb(tip, new Rect(tip.Bounds.Size), window);
                var anchor = Aabb(anchorControl, anchorRect, window);
                Near(anchor.Center.X, actual.Center.X);
                Near(anchor.Top - 12, actual.Bottom);
            }
        }
        finally { window.Close(); }
    }

    [AvaloniaFact]
    public async Task LayoutRefreshDoesNotRestartTheExistingNativeTooltipTimeout()
    {
        var (window, owner, target, _) = ShowOwners();
        var tip = MakeTip(owner, PlacementMode.Top);
        ToolTipService.SetPlacementTarget(owner, target);
        ToolTipService.SetShowDuration(owner, 1400);
        int opens = 0;
        NativeToolTip.AddToolTipOpeningHandler(owner, (_, _) => opens++);
        var closed = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        owner.PropertyChanged += (_, e) =>
        {
            if (e.Property == NativeToolTip.IsOpenProperty && !ToolTipService.GetIsOpen(owner))
                closed.TrySetResult();
        };
        try
        {
            Assert.True(ToolTipService.Show(owner));
            Flush(window);
            await Task.Delay(800);
            Assert.True(ToolTipService.GetIsOpen(owner));
            var nativePopup = Assert.IsType<Popup>(tip.Parent);
            Canvas.SetLeft(target, 330);
            Flush(window);
            ToolTipService.SetPlacementRect(owner, new Rect(9, 4, 24, 18));
            Flush(window);
            Assert.Same(nativePopup, tip.Parent);
            // Original deadline is now about 600 ms away; a restarted 1400 ms timeout cannot pass.
            await closed.Task.WaitAsync(TimeSpan.FromMilliseconds(1000));
            Assert.Equal(1, opens);
            Assert.False(ToolTipService.GetIsOpen(owner));
            Assert.False(nativePopup.IsSet(Popup.PlacementRectProperty));
        }
        finally { window.Close(); }
    }

    [AvaloniaFact]
    public void ExplicitPopupRectAndHigherPriorityNativePlacementSurviveLayoutAndDisposal()
    {
        var (window, owner, target, _) = ShowOwners();
        var tip = MakeTip(owner, PlacementMode.Bottom);
        ToolTipService.SetPlacementTarget(owner, target);
        try
        {
            Assert.True(ToolTipService.Show(owner));
            Flush(window);
            var popup = Assert.IsType<Popup>(tip.Parent);
            var ownRect = new Rect(4, 5, 10, 12);
            popup.PlacementRect = ownRect;
            Canvas.SetLeft(target, 250);
            Flush(window);
            Assert.Equal(ownRect, popup.PlacementRect);
            NativeToolTip.SetPlacement(owner, PlacementMode.Left);
            Flush(window);
            var anchor = Aabb(owner, ownRect, window);
            var actual = Aabb(tip, new Rect(tip.Bounds.Size), window);
            Near(anchor.Left, actual.Right);
            Near(anchor.Center.Y, actual.Center.Y);
            ToolTipService.SetTip(owner, null);
            Flush(window);
            Assert.Equal(ownRect, popup.PlacementRect);
            Assert.Equal(PlacementMode.Left, NativeToolTip.GetPlacement(owner));
        }
        finally { window.Close(); }
    }

    private static (Window Window, NativeButton Owner, Border Target, Canvas Canvas) ShowOwners()
    {
        AwATheme.Install(Application.Current!);
        var owner = new NativeButton { Width = 72, Height = 40, Content = "Focus owner" };
        var target = new Border { Width = 110, Height = 64, Background = Brushes.Transparent };
        Canvas.SetLeft(owner, 100);
        Canvas.SetTop(owner, 150);
        Canvas.SetLeft(target, 290);
        Canvas.SetTop(target, 200);
        var canvas = new Canvas { Children = { owner, target } };
        var window = new Window { Width = 600, Height = 420, Content = canvas };
        window.Show();
        window.SetRenderScaling(2);
        Flush(window);
        return (window, owner, target, canvas);
    }

    private static NativeToolTip MakeTip(Control owner, PlacementMode mode)
    {
        var tip = new NativeToolTip
        {
            Content = "Native hint", Width = 52, Height = 24, Margin = default,
            Template = new FuncControlTemplate((_, _) => new Border { Background = Brushes.White }),
        };
        ToolTipService.SetToolTip(owner, tip, mode);
        ToolTipService.SetShowDuration(owner, 0);
        NativeToolTip.SetShouldUseOverlayLayer(owner, true);
        return tip;
    }

    private static Rect Aabb(Control source, Rect local, Window window)
    {
        var lt = Assert.IsType<Point>(source.TranslatePoint(local.TopLeft, window));
        var rt = Assert.IsType<Point>(source.TranslatePoint(local.TopRight, window));
        var lb = Assert.IsType<Point>(source.TranslatePoint(local.BottomLeft, window));
        var rb = Assert.IsType<Point>(source.TranslatePoint(local.BottomRight, window));
        return new Rect(new Point(System.Math.Min(System.Math.Min(lt.X, rt.X), System.Math.Min(lb.X, rb.X)),
            System.Math.Min(System.Math.Min(lt.Y, rt.Y), System.Math.Min(lb.Y, rb.Y))),
            new Point(System.Math.Max(System.Math.Max(lt.X, rt.X), System.Math.Max(lb.X, rb.X)),
            System.Math.Max(System.Math.Max(lt.Y, rt.Y), System.Math.Max(lb.Y, rb.Y))));
    }

    private static void Near(double expected, double actual) =>
        Assert.InRange(actual, expected - .75, expected + .75);

    private static void Flush(Window window)
    {
        window.UpdateLayout();
        Dispatcher.UIThread.RunJobs();
        window.UpdateLayout();
        Dispatcher.UIThread.RunJobs();
    }
}

