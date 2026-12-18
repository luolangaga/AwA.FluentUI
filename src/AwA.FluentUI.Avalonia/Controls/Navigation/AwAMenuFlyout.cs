using System;
using System.Runtime.InteropServices;
using Avalonia.VisualTree;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Media;
using Avalonia.Layout;
using Avalonia.Data;
using Avalonia.Data.Converters;
using Avalonia.Styling;
using NativeMenuFlyout = global::Avalonia.Controls.MenuFlyout;
using NativeMenuItem = global::Avalonia.Controls.MenuItem;

namespace AwA.FluentUI.Avalonia;

/// <summary>A native MenuFlyout with the port's scoped compact rows and menu-specific palette.</summary>
public sealed class AwAMenuFlyout : NativeMenuFlyout
{
    public static readonly StyledProperty<bool> ReduceMotionProperty =
        AvaloniaProperty.Register<AwAMenuFlyout, bool>(nameof(ReduceMotion));
    private RevealSession? _reveal;

    static AwAMenuFlyout()
    {
        PlacementProperty.OverrideDefaultValue<AwAMenuFlyout>(PlacementMode.BottomEdgeAlignedLeft);
        VerticalOffsetProperty.OverrideDefaultValue<AwAMenuFlyout>(4);
    }

    public AwAMenuFlyout()
    {
        Opened += (_, _) =>
        {
            if (!ReduceMotion && !SystemDisablesMotion()) BeginReveal();
        };
        Closed += (_, _) => StopReveal();
    }

    public AwAMenuFlyout(params Control[] items) : this() => MenuSurfaces.AddItems(Items, items);

    /// <summary>Disables opening motion in addition to honoring Windows animation settings.</summary>
    public bool ReduceMotion { get => GetValue(ReduceMotionProperty); set => SetValue(ReduceMotionProperty, value); }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == ReduceMotionProperty && ReduceMotion) StopReveal();
    }

    private void BeginReveal()
    {
        StopReveal();
        if (!IsOpen || ReduceMotion || Popup.Child is not MenuFlyoutPresenter { Clip: null } presenter ||
            Popup.PlacementTarget is not { } target || !IsVerticalPlacement(Popup.Placement) ||
            TopLevel.GetTopLevel(target) is not { } root)
            return;
        var session = new RevealSession(Popup, presenter, target, root);
        _reveal = session;
        if (!session.Start()) _reveal = null;
    }

    private void StopReveal()
    {
        _reveal?.Dispose();
        _reveal = null;
    }

    private static bool IsVerticalPlacement(PlacementMode placement) =>
        placement is PlacementMode.Bottom or PlacementMode.Top or PlacementMode.BottomEdgeAlignedLeft or
            PlacementMode.BottomEdgeAlignedRight or PlacementMode.TopEdgeAlignedLeft or PlacementMode.TopEdgeAlignedRight;

    private static bool SystemDisablesMotion() => OperatingSystem.IsWindows() &&
        SystemParametersInfo(0x1042, 0, out bool clientAreaAnimation, 0) && !clientAreaAnimation;

    [DllImport("user32.dll", EntryPoint = "SystemParametersInfoW", ExactSpelling = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool SystemParametersInfo(uint action, uint value, [MarshalAs(UnmanagedType.Bool)] out bool result, uint flags);

    protected override Control CreatePresenter()
    {
        // Keep Avalonia's presenter, popup routing, selection model and item containers.
        var presenter = (MenuFlyoutPresenter)base.CreatePresenter();
        presenter.Classes.Add("aw-fluent-menu-flyout");
        presenter.Resources.ThemeDictionaries[ThemeVariant.Light] = Palette(dark: false);
        presenter.Resources.ThemeDictionaries[ThemeVariant.Dark] = Palette(dark: true);
        presenter.Resources["FlyoutBorderThemePadding"] = new Thickness(4, 2);
        presenter.Resources["MenuFlyoutPresenterThemePadding"] = new Thickness(4);
        presenter.Resources["MenuFlyoutScrollerMargin"] = default(Thickness);
        presenter.Resources["MenuFlyoutPresenterBorderThemeThickness"] = new Thickness(1);
        presenter.Resources["MenuFlyoutItemThemePaddingNarrow"] = new Thickness(11, 3.5, 11, 4.5);
        presenter.Resources["OverlayCornerRadius"] = new CornerRadius(8);
        presenter.MinWidth = 98;

        // 28 DIP rows with two DIP on each side yield the original 32 DIP
        // pitch. These styles are only in the owned popup, not the application.
        presenter.Styles.Add(new Style(x => x.Is<NativeMenuItem>())
        {
            Setters =
            {
                new Setter(Layoutable.MinHeightProperty, 28d),
                new Setter(Layoutable.MarginProperty, new Thickness(0, 2)),
                new Setter(TemplatedControl.FontSizeProperty, 14d),
                new Setter(TemplatedControl.CornerRadiusProperty, new CornerRadius(4)),
            },
        });
        // An empty native accelerator TextBlock still reserves its 24 DIP
        // margin. Remove only that empty cell, not a displayed shortcut.
        presenter.Styles.Add(new Style(x => x.Is<NativeMenuItem>()
            .Template().OfType<TextBlock>().Name("PART_InputGestureText"))
        {
            Setters =
            {
                new Setter(Visual.IsVisibleProperty, new Binding(nameof(TextBlock.Text))
                {
                    RelativeSource = new RelativeSource(RelativeSourceMode.Self),
                    Converter = StringConverters.IsNotNullOrEmpty,
                }),
            },
        });
        return presenter;
    }

    // Input/ComboBox.css fw-flat-menu-reveal, interpolated linearly between the
    // measured AwA keyframes. The native popup anchor, input geometry and tint stay put.
    private sealed class RevealSession(Popup popup, MenuFlyoutPresenter surface, Control target, TopLevel root) : IDisposable
    {
        private static readonly (double Time, double Inset)[] Curve =
        [
            (0, .50), (.10, .28), (.17, .22), (.25, .175), (.35, .12), (.45, .08),
            (.57, .045), (.70, .02), (.83, .01), (1, 0),
        ];

        private readonly PopupRevealClipSource _source = new();
        private IDisposable? _lease;
        private bool _active, _waitingForLayout;
        private TimeSpan? _start;
        private RevealEdge _edge;

        internal bool Start()
        {
            // Both windowed and overlay hosts can be measured before their
            // final native coordinates arrive. Don't paint either edge yet.
            _edge = RevealEdge.Pending;
            _active = true;
            _source.SetRectangle(default);
            _lease = surface.Bind(Visual.ClipProperty, _source, BindingPriority.Animation);
            surface.DetachedFromVisualTree += OnDetached;
            root.RequestAnimationFrame(Advance);
            return true;
        }

        private void Advance(TimeSpan frameTime)
        {
            if (!_active) return;
            if (!popup.IsOpen || !IsVerticalPlacement(popup.Placement))
            {
                Dispose();
                return;
            }
            var actual = ResolveEdge();
            if (actual == RevealEdge.Pending && _edge == RevealEdge.Pending && !_waitingForLayout)
            {
                _waitingForLayout = true;
                root.RequestAnimationFrame(Advance);
                return;
            }
            if (actual is RevealEdge.Unknown or RevealEdge.Pending ||
                (_edge != RevealEdge.Pending && _edge != actual))
            {
                Dispose();
                return;
            }
            _edge = actual;
            _start ??= frameTime;
            double progress = Math.Clamp((frameTime - _start.Value).TotalMilliseconds / 225, 0, 1);
            if (progress >= 1)
            {
                Dispose();
                return;
            }
            Paint(progress);
            root.RequestAnimationFrame(Advance);
        }

        private RevealEdge ResolveEdge()
        {
            if (surface.Bounds.Width <= 0 || surface.Bounds.Height <= 0 || TopLevel.GetTopLevel(surface) is null)
                return RevealEdge.Pending;
            if (surface.FindAncestorOfType<OverlayPopupHost>() is { } overlay)
            {
                double left = Canvas.GetLeft(overlay), top = Canvas.GetTop(overlay);
                if (!double.IsFinite(left) || !double.IsFinite(top) ||
                    Math.Abs(overlay.Bounds.X - left) > 1 || Math.Abs(overlay.Bounds.Y - top) > 1)
                    return RevealEdge.Pending;
            }
            if (TopLevel.GetTopLevel(target) is null) return RevealEdge.Unknown;
            var rectangle = popup.PlacementRect ?? new Rect(target.Bounds.Size);
            var anchor1 = target.PointToScreen(rectangle.TopLeft);
            var anchor2 = target.PointToScreen(rectangle.BottomRight);
            var surface1 = surface.PointToScreen(default);
            var surface2 = surface.PointToScreen(new Point(surface.Bounds.Width, surface.Bounds.Height));
            int popupTop = Math.Min(surface1.Y, surface2.Y), popupBottom = Math.Max(surface1.Y, surface2.Y);
            int anchorTop = Math.Min(anchor1.Y, anchor2.Y), anchorBottom = Math.Max(anchor1.Y, anchor2.Y);
            if (popupTop >= anchorBottom) return RevealEdge.Top;
            if (popupBottom <= anchorTop) return RevealEdge.Bottom;
            // Avalonia flips anchor/gravity but leaves the Y offset unchanged.
            // Allow that small overlap when the panel still clearly extends to one side.
            double allowance = Math.Min(Math.Ceiling(Math.Abs(popup.VerticalOffset) * root.RenderScaling),
                (popupBottom - popupTop) / 4d);
            if (popupTop >= anchorBottom - allowance && popupTop > anchorTop && popupBottom > anchorBottom)
                return RevealEdge.Top;
            if (popupBottom <= anchorTop + allowance && popupBottom < anchorBottom && popupTop < anchorTop)
                return RevealEdge.Bottom;
            return RevealEdge.Unknown;
        }

        private void Paint(double progress)
        {
            double amount = SampleInset(progress) * surface.Bounds.Height;
            _source.SetRectangle(new Rect(0, _edge == RevealEdge.Bottom ? amount : 0, surface.Bounds.Width,
                Math.Max(0, surface.Bounds.Height - amount)));
        }

        private static double SampleInset(double progress)
        {
            for (int i = 1; i < Curve.Length; i++)
            {
                var (t, inset) = Curve[i];
                if (progress > t) continue;
                var (previousT, previousInset) = Curve[i - 1];
                return previousInset + (inset - previousInset) * ((progress - previousT) / (t - previousT));
            }
            return 0;
        }

        private void OnDetached(object? sender, VisualTreeAttachmentEventArgs e) => Dispose();

        public void Dispose()
        {
            if (!_active) return;
            _active = false;
            surface.DetachedFromVisualTree -= OnDetached;
            _lease?.Dispose();
            _lease = null;
        }

        private enum RevealEdge { Pending, Unknown, Top, Bottom }
    }

    private sealed class PopupRevealClipSource : IObservable<Geometry?>
    {
        private RectangleGeometry? _geometry;
        private event Action<Geometry?>? Changed;

        internal void SetRectangle(Rect rect)
        {
            if (_geometry?.Rect == rect) return;
            // Mutating Rect on the same Geometry does not propagate to the compositor.
            _geometry = new RectangleGeometry(rect);
            Changed?.Invoke(_geometry);
        }

        public IDisposable Subscribe(IObserver<Geometry?> observer)
        {
            Changed += observer.OnNext;
            observer.OnNext(_geometry);
            return new Token(this, observer.OnNext);
        }

        private sealed class Token(PopupRevealClipSource source, Action<Geometry?> callback) : IDisposable
        {
            public void Dispose() => source.Changed -= callback;
        }
    }

    private static ResourceDictionary Palette(bool dark)
    {
        // The source uses acrylic. The rendered-color fallback matches the
        // settled flat tray without promising cross-window live backdrop blur.
        var text = Brush.Parse(dark ? "#FFFFFF" : "#E4000000");
        var disabled = Brush.Parse(dark ? "#5DFFFFFF" : "#5C000000");
        var transparent = Brushes.Transparent;
        return new ResourceDictionary
        {
            ["MenuFlyoutPresenterBackground"] = Brush.Parse(dark ? "#2F2F2F" : "#FAFAFA"),
            ["MenuFlyoutPresenterBorderBrush"] = Brush.Parse(dark ? "#66000000" : "#0F000000"),
            ["MenuFlyoutItemBackground"] = transparent,
            ["MenuFlyoutItemBackgroundDisabled"] = transparent,
            ["MenuFlyoutItemBackgroundPointerOver"] = Brush.Parse(dark ? "#0FFFFFFF" : "#09000000"),
            ["MenuFlyoutItemBackgroundPressed"] = Brush.Parse(dark ? "#0AFFFFFF" : "#06000000"),
            ["MenuFlyoutItemForeground"] = text,
            ["MenuFlyoutItemForegroundPointerOver"] = text,
            ["MenuFlyoutItemForegroundPressed"] = text,
            ["MenuFlyoutItemForegroundDisabled"] = disabled,
            ["MenuFlyoutItemKeyboardAcceleratorTextForeground"] = text,
            ["MenuFlyoutItemKeyboardAcceleratorTextForegroundPointerOver"] = text,
            ["MenuFlyoutItemKeyboardAcceleratorTextForegroundPressed"] = text,
            ["MenuFlyoutItemKeyboardAcceleratorTextForegroundDisabled"] = disabled,
        };
    }
}
