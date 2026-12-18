using System;
using System.Reflection;
using System.Runtime.InteropServices;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Xunit;
using global::Avalonia;
using global::Avalonia.Automation;
using global::Avalonia.Automation.Peers;
using global::Avalonia.Automation.Provider;
using global::Avalonia.Controls;
using global::Avalonia.Input;
using global::Avalonia.Input.Raw;
using global::Avalonia.Media;
using global::Avalonia.Platform;
using global::Avalonia.Styling;
using global::Avalonia.Threading;
using global::Avalonia.VisualTree;
using NativeButton = global::Avalonia.Controls.Button;
using NativeTextBox = global::Avalonia.Controls.TextBox;

namespace AwA.FluentUI.Avalonia.Tests;

public sealed class SwipeControlTests
{
    [AvaloniaFact]
    public void FourSidedTrayUsesRealNativeActionsAndDismissesFromKeyboard()
    {
        AwATheme.Install(Application.Current!);
        int keep = 0, close = 0;
        using var fixture = new Fixture("Slide to reveal");
        var swipe = fixture.Swipe;
        var left = new SwipeItems(SwipeMode.Reveal, new("Keep", () => keep++, RemainOpen: true), new("Close", () => close++));
        swipe.LeftItems = left;
        swipe.RightItems = new[] { new SwipeItem("Right", () => { }) };
        swipe.TopItems = new[] { new SwipeItem("Top", () => { }) };
        swipe.BottomItems = new[] { new SwipeItem("Bottom", () => { }) };

        swipe.Open(SwipeSide.Left);
        fixture.Flush();
        Assert.Equal(96, fixture.FaceOffset.X);
        Assert.Equal(0, fixture.FaceOffset.Y);
        Assert.Equal(2, fixture.Tray.Children.Count);
        var button = fixture.Action(0);
        Assert.True(button.IsEffectivelyVisible);
        Assert.Equal(48, button.Bounds.Width);
        Assert.Equal("Keep", ControlAutomationPeer.CreatePeerForElement(button)?.GetName());
        Activate(button);
        fixture.Flush();
        Assert.Equal(1, keep);
        Assert.Equal(SwipeSide.Left, swipe.OpenSide);

        Assert.True(button.Focus(NavigationMethod.Tab));
        Assert.True(Key(button, global::Avalonia.Input.Key.Escape));
        fixture.Flush();
        Assert.True(swipe.IsFocused);
        Assert.Equal(SwipeSide.None, swipe.OpenSide);
        Assert.False(fixture.Tray.IsVisible);

        Assert.True(Key(swipe, global::Avalonia.Input.Key.Left));
        fixture.Flush();
        Assert.Equal(SwipeSide.Right, swipe.OpenSide);
        Assert.Equal(-48, fixture.FaceOffset.X);
        Assert.True(Key(swipe, global::Avalonia.Input.Key.Down));
        fixture.Flush();
        Assert.Equal(SwipeSide.Top, swipe.OpenSide);
        Assert.Equal(48, fixture.FaceOffset.Y);
        Assert.Equal(48, fixture.Action(0).Bounds.Height);
        Assert.True(Key(swipe, global::Avalonia.Input.Key.Up));
        fixture.Flush();
        Assert.Equal(SwipeSide.Bottom, swipe.OpenSide);
        Assert.Equal(-48, fixture.FaceOffset.Y);

        swipe.Open(SwipeSide.Left);
        fixture.Flush();
        Activate(fixture.Action(1));
        fixture.Flush();
        Assert.Equal(1, close);
        Assert.Equal(SwipeSide.None, swipe.OpenSide);
        swipe.Open(SwipeSide.Left);
        left.Clear();
        fixture.Flush();
        Assert.Equal(SwipeSide.None, swipe.OpenSide);
        Assert.False(fixture.Tray.IsVisible);
    }

    [AvaloniaFact]
    public void MouseDragOnlyCapturesAfterSlopAndExecutesOnceUnlessCancelled()
    {
        AwATheme.Install(Application.Current!);
        using var fixture = new Fixture("Swipe face");
        var swipe = fixture.Swipe;
        int executions = 0;
        var execute = new SwipeItems(SwipeMode.Execute, new SwipeItem("Apply", () => executions++, RemainOpen: true));
        Assert.Throws<InvalidOperationException>(() => execute.Add(new SwipeItem("Another", () => { })));
        swipe.RightItems = execute;
        var p = new Point(200, 100);

        fixture.Press(p);
        fixture.Drag(p + new Vector(-4, 0));
        Assert.NotSame(swipe, Pointer(swipe)?.Captured);
        fixture.Release(p + new Vector(-4, 0));
        Assert.Equal(0, executions);
        Assert.Equal(SwipeSide.None, swipe.OpenSide);

        fixture.Press(p);
        fixture.Drag(p + new Vector(-10, 0));
        var pointer = Assert.IsAssignableFrom<IPointer>(Pointer(swipe));
        Assert.Same(swipe, pointer.Captured);
        Assert.Equal(-10, fixture.FaceOffset.X);
        fixture.Drag(p + new Vector(-46, 0));
        fixture.Release(p + new Vector(-46, 0));
        Assert.Equal(1, executions);
        Assert.Equal(SwipeSide.Right, swipe.OpenSide);
        Assert.Equal(-48, fixture.FaceOffset.X);

        fixture.Press(p);
        fixture.Drag(p + new Vector(-46, 0));
        fixture.Release(p + new Vector(-46, 0));
        Assert.Equal(1, executions);
        swipe.Close();

        fixture.Press(p);
        fixture.Drag(p + new Vector(-46, 0));
        pointer = Assert.IsAssignableFrom<IPointer>(Pointer(swipe));
        Assert.Same(swipe, pointer.Captured);
        pointer.Capture(fixture.Outside);
        fixture.Release(p + new Vector(-46, 0));
        Assert.Equal(1, executions);
        Assert.Equal(SwipeSide.None, swipe.OpenSide);
        Assert.Equal(0, fixture.FaceOffset.X);

        // A side-specific Reveal tray still opens at 40% when global Mode
        // is Execute, and never invokes its action during the swipe.
        swipe.Mode = SwipeMode.Execute;
        swipe.LeftItems = new SwipeItems(SwipeMode.Reveal, new SwipeItem("Reveal", () => executions++));
        fixture.Press(p);
        fixture.Drag(p + new Vector(30, 0));
        fixture.Release(p + new Vector(30, 0));
        Assert.Equal(SwipeSide.Left, swipe.OpenSide);
        Assert.Equal(48, fixture.FaceOffset.X);
        Assert.Equal(1, executions);
    }

    [AvaloniaFact]
    public void InteractiveContentDoesNotArmOrLoseItsOwnInput()
    {
        AwATheme.Install(Application.Current!);
        var tap = new NativeButton { Width = 92, Height = 30, Content = "Tap" };
        var editor = new NativeTextBox { Width = 106, Height = 30, Text = "abc" };
        int clicks = 0;
        tap.Click += (_, _) => clicks++;
        Canvas.SetLeft(tap, 24);
        Canvas.SetTop(tap, 24);
        Canvas.SetLeft(editor, 145);
        Canvas.SetTop(editor, 24);
        using var fixture = new Fixture(new Canvas { Children = { tap, editor } });

        fixture.Swipe.RightItems = new[] { new SwipeItem("Action", () => throw new InvalidOperationException()) };
        var center = tap.TranslatePoint(new Point(45, 15), fixture.Window)!.Value;
        fixture.Press(center);
        Assert.Null(Pointer(fixture.Swipe));
        fixture.Release(center);
        Assert.Equal(1, clicks);

        Assert.True(editor.Focus(NavigationMethod.Tab));
        editor.SelectionStart = editor.SelectionEnd = editor.CaretIndex = 2;
        Key(editor, global::Avalonia.Input.Key.Left);
        Assert.Equal(1, editor.CaretIndex);
        Assert.Equal(SwipeSide.None, fixture.Swipe.OpenSide);
    }

    [AvaloniaFact]
    public void FaceUsesTheActualAwABaseColorsAndHonorsLocalResourcesAndExplicitBrush()
    {
        AwATheme.Install(Application.Current!);
        using var fixture = new Fixture("Message");
        Assert.Equal(Color.FromRgb(32, 32, 32), ReadFace());
        fixture.Window.RequestedThemeVariant = ThemeVariant.Light;
        fixture.Flush();
        Assert.Equal(Color.FromRgb(243, 243, 243), ReadFace());

        var resource = Color.FromRgb(19, 37, 59);
        fixture.Window.Resources["SolidBackgroundFillColorBaseBrush"] = resource;
        fixture.Flush();
        Assert.Equal(resource, ReadFace());
        fixture.Swipe.Background = Brushes.Orange;
        fixture.Flush();
        Assert.Equal(Colors.Orange, ReadFace());

        Color ReadFace() =>
            Assert.IsAssignableFrom<ISolidColorBrush>(fixture.Face.Background).Color;
    }

    [AvaloniaFact]
    public void OptionalIconsAreDecorativeAndMaterializedPerNativeButtonWithoutChangingItsName()
    {
        AwATheme.Install(Application.Current!);
        using var fixture = new Fixture("Message");
        int invoked = 0;
        var path = Geometry.Parse("M2,2 L14,2 14,14 2,14 Z");
        var archive = new SwipeItem("Archive", () => invoked++, RemainOpen: true) { IconSource = path };
        fixture.Swipe.LeftItems = new[] { archive, archive };
        fixture.Swipe.RightItems = new[] { archive };
        fixture.Swipe.Open(SwipeSide.Left);
        fixture.Flush();
        var first = fixture.Action(0);
        var glyph = Assert.IsType<PathIcon>(Icon(first));
        Assert.Same(path, glyph.Data);
        Assert.NotSame(glyph, Icon(fixture.Action(1)));
        Assert.Equal(16, glyph.Bounds.Width);
        Assert.False(glyph.IsHitTestVisible);
        Assert.False(glyph.Focusable);
        Assert.Equal(AccessibilityView.Raw, AutomationProperties.GetAccessibilityView(glyph));
        Assert.Equal("Archive", ControlAutomationPeer.CreatePeerForElement(first)?.GetName());
        Activate(first);
        fixture.Flush();
        Assert.Equal(1, invoked);
        Assert.Equal(SwipeSide.Left, fixture.Swipe.OpenSide);

        fixture.Swipe.Open(SwipeSide.Right);
        fixture.Flush();
        Assert.NotSame(glyph, Icon(fixture.Action(0)));
        Assert.Equal("Archive", ControlAutomationPeer.CreatePeerForElement(fixture.Action(0))?.GetName());

        var fixedIcon = new PathIcon { Data = path };
        var guarded = archive with { IconSource = (Func<Control?>)(() => fixedIcon) };
        fixture.Swipe.TopItems = new[] { guarded, guarded };
        fixture.Swipe.Open(SwipeSide.Top);
        fixture.Flush();
        Assert.Same(fixedIcon, Icon(fixture.Action(0)));
        Assert.Null(Icon(fixture.Action(1))); // A misbehaving factory cannot steal the first icon.
        Assert.Equal("Archive", ControlAutomationPeer.CreatePeerForElement(fixture.Action(1))?.GetName());

        var factory = archive with { IconSource = (Func<Control?>)(() => new PathIcon { Data = path }) };
        fixture.Swipe.BottomItems = new[] { factory, factory };
        fixture.Swipe.Open(SwipeSide.Bottom);
        fixture.Flush();
        var fresh = Assert.IsAssignableFrom<Control>(Icon(fixture.Action(0)));
        Assert.NotSame(fresh, Assert.IsAssignableFrom<Control>(Icon(fixture.Action(1))));

        static Control? Icon(Control button) =>
            button.GetVisualDescendants().OfType<Control>().SingleOrDefault(x => x.Name == "PART_SwipeActionIcon");
    }

    [AvaloniaFact]
    public void NamedSwipeRegionIsARealAutomationGroupWithOnlyVisibleNativeActions()
    {
        AwATheme.Install(Application.Current!);
        var content = new NativeButton { Content = "Message details" };
        using var fixture = new Fixture(content);
        var swipe = fixture.Swipe;
        AutomationProperties.SetName(swipe, "Swipe face parity");
        swipe.LeftItems = new[] { new SwipeItem("Archive", () => { }) };

        var group = Assert.IsAssignableFrom<ControlAutomationPeer>(ControlAutomationPeer.CreatePeerForElement(swipe));
        Assert.Equal(AutomationControlType.Group, group.GetAutomationControlType());
        Assert.Equal(nameof(SwipeControl), group.GetClassName());
        Assert.True(group.IsControlElement());
        Assert.Equal("Swipe face parity", group.GetName());
        Assert.IsNotAssignableFrom<IToggleProvider>(group);
        Assert.IsNotAssignableFrom<IExpandCollapseProvider>(group);
        Assert.IsNotAssignableFrom<IInvokeProvider>(group);

        var windowPeer = Assert.IsAssignableFrom<AutomationPeer>(ControlAutomationPeer.CreatePeerForElement(fixture.Window));
        Assert.Same(group, Assert.Single(Descendants(windowPeer), p => p.IsControlElement() && p.GetName() == "Swipe face parity"));
        var message = Assert.Single(Descendants(group), p => p.IsControlElement() && p.GetName() == "Message details");
        Assert.Same(ControlAutomationPeer.CreatePeerForElement(content), message);
        Assert.DoesNotContain(Descendants(group), p => p.IsControlElement() && p.GetName() == "Archive");

        swipe.Open(SwipeSide.Left);
        fixture.Flush();
        var archive = Assert.Single(Descendants(group), p => p.IsControlElement() && p.GetName() == "Archive");
        Assert.Same(ControlAutomationPeer.CreatePeerForElement(fixture.Action(0)), archive);
        Assert.IsAssignableFrom<IInvokeProvider>(archive);
        Assert.Same(message, Assert.Single(Descendants(group), p => p.IsControlElement() && p.GetName() == "Message details"));

        swipe.Close();
        fixture.Flush();
        Assert.DoesNotContain(Descendants(group), p => p.IsControlElement() && p.GetName() == "Archive");
        Assert.Same(message, Assert.Single(Descendants(group), p => p.IsControlElement() && p.GetName() == "Message details"));

        static System.Collections.Generic.IEnumerable<AutomationPeer> Descendants(AutomationPeer parent)
        {
            foreach (var child in parent.GetChildren() ?? Array.Empty<AutomationPeer>())
            {
                yield return child;
                foreach (var descendant in Descendants(child)) yield return descendant;
            }
        }
    }

    [AvaloniaFact]
    public void OutsidePressClosesRevealBeforeSiblingClickButTheExposedTrayIsInside()
    {
        AwATheme.Install(Application.Current!);
        using var fixture = new Fixture("Message");
        var swipe = fixture.Swipe;
        int actions = 0, siblingClicks = 0, closes = 0;
        swipe.LeftItems = new SwipeItems(SwipeMode.Reveal, new SwipeItem("Keep", () => actions++, RemainOpen: true));
        swipe.OpenSideChanged += (_, e) => { if (e.OpenSide == SwipeSide.None) closes++; };
        fixture.Outside.Click += (_, _) => siblingClicks++;

        swipe.Open(SwipeSide.Left);
        fixture.Flush();
        var action = fixture.Action(0);
        var withinTray = action.TranslatePoint(action.Bounds.Center - action.Bounds.Position, fixture.Window)!.Value;
        Assert.True(action.Focus(NavigationMethod.Tab));
        fixture.Press(withinTray);
        Assert.Equal(SwipeSide.Left, swipe.OpenSide);
        fixture.Release(withinTray);
        Assert.Equal(1, actions);
        Assert.Equal(SwipeSide.Left, swipe.OpenSide);

        var outside = new Point(16, 12);
        fixture.Press(outside);
        Assert.Equal(SwipeSide.None, swipe.OpenSide);
        Assert.False(fixture.Tray.IsVisible);
        Assert.Equal(0, siblingClicks);
        fixture.Release(outside);
        Assert.Equal(1, siblingClicks);
        Assert.True(fixture.Outside.IsFocused);
        Assert.Equal(1, actions);
        Assert.Equal(1, closes);
    }

    [AvaloniaFact]
    public void OnlyTheOpenSidesEffectiveExecuteRemainOpenPolicyIgnoresOutsideTouch()
    {
        AwATheme.Install(Application.Current!);
        using var fixture = new Fixture("Message");
        var swipe = fixture.Swipe;
        int actions = 0;
        swipe.Mode = SwipeMode.Execute;
        swipe.LeftItems = new SwipeItems(SwipeMode.Reveal, new SwipeItem("Reveal", () => actions++, RemainOpen: true));
        swipe.RightItems = new SwipeItems(SwipeMode.Execute, new SwipeItem("Execute", () => actions++, RemainOpen: true));
        swipe.TopItems = new[] { new SwipeItem("Execute by default", () => actions++, RemainOpen: true) };
        swipe.BottomItems = new SwipeItems(SwipeMode.Execute, new SwipeItem("Unpinned", () => actions++));
        var outside = new Point(16, 12);

        Check(SwipeSide.Left, SwipeSide.None);
        Check(SwipeSide.Right, SwipeSide.Right);
        Check(SwipeSide.Top, SwipeSide.Top);
        Check(SwipeSide.Bottom, SwipeSide.None);
        Assert.Equal(0, actions);

        void Check(SwipeSide open, SwipeSide after)
        {
            swipe.Open(open);
            fixture.Flush();
            using var contact = fixture.Window.TouchBegin(outside, RawInputModifiers.None);
            fixture.Flush();
            Assert.Equal(after, swipe.OpenSide);
            fixture.Window.TouchEnd(contact, outside, RawInputModifiers.None);
            fixture.Flush();
        }
    }

    [AvaloniaFact]
    public void OutsideDismissalFollowsTheReattachedOwnerAndNeverListensToAnotherWindow()
    {
        AwATheme.Install(Application.Current!);
        using var initial = new Fixture("Message");
        using var other = new Fixture("Other");
        var swipe = initial.Swipe;
        swipe.LeftItems = new[] { new SwipeItem("Reveal", () => { }) };
        swipe.Open(SwipeSide.Left);
        var outside = new Point(16, 12);
        other.Press(outside);
        other.Release(outside);
        Assert.Equal(SwipeSide.Left, swipe.OpenSide);

        Assert.IsType<Canvas>(initial.Window.Content).Children.Remove(swipe);
        Assert.Equal(SwipeSide.Left, swipe.OpenSide);
        Assert.IsType<Canvas>(other.Window.Content).Children.Add(swipe);
        other.Flush();
        initial.Press(outside);
        initial.Release(outside);
        Assert.Equal(SwipeSide.Left, swipe.OpenSide);
        other.Press(outside);
        Assert.Equal(SwipeSide.None, swipe.OpenSide);
        other.Release(outside);
    }

    [AvaloniaFact]
    public void OutsideTouchCannotCancelTheActiveCapturedSwipe()
    {
        AwATheme.Install(Application.Current!);
        using var fixture = new Fixture("Message");
        var swipe = fixture.Swipe;
        swipe.LeftItems = new[] { new SwipeItem("Reveal", () => { }) };
        swipe.Open(SwipeSide.Left);
        fixture.Flush();

        var origin = new Point(200, 100);
        var partial = origin + new Vector(-15, 0);
        using var drag = fixture.Window.TouchBegin(origin, RawInputModifiers.None);
        fixture.Window.TouchMove(drag, partial, RawInputModifiers.None);
        fixture.Flush();
        Assert.Same(swipe, Pointer(swipe)?.Captured);
        Assert.Equal(33, fixture.FaceOffset.X);

        var outside = new Point(16, 12);
        using (var second = fixture.Window.TouchBegin(outside, RawInputModifiers.None))
        {
            fixture.Flush();
            Assert.Equal(SwipeSide.Left, swipe.OpenSide);
            Assert.Same(swipe, Pointer(swipe)?.Captured);
            Assert.Equal(33, fixture.FaceOffset.X);
            fixture.Window.TouchEnd(second, outside, RawInputModifiers.None);
        }
        fixture.Window.TouchEnd(drag, partial, RawInputModifiers.None);
        fixture.Flush();
        Assert.Equal(SwipeSide.Left, swipe.OpenSide);
        Assert.Equal(48, fixture.FaceOffset.X);
    }

    [AvaloniaFact]
    public void OutsideTouchStillScrollsTheActualSiblingViewer()
    {
        AwATheme.Install(Application.Current!);
        using var fixture = new Fixture("Message");
        var swipe = fixture.Swipe;
        swipe.LeftItems = new[] { new SwipeItem("Reveal", () => { }) };
        var scroll = new ScrollViewer
        {
            Width = 74, Height = 200, IsScrollInertiaEnabled = false,
            Content = new Border { Height = 440, Background = Brushes.DarkGreen },
        };
        Canvas.SetLeft(scroll, 344);
        Canvas.SetTop(scroll, 18);
        Assert.IsType<Canvas>(fixture.Window.Content).Children.Add(scroll);
        swipe.Open(SwipeSide.Left);
        fixture.Flush();

        var at = scroll.TranslatePoint(new Point(25, 160), fixture.Window)!.Value;
        using var contact = fixture.Window.TouchBegin(at, RawInputModifiers.None);
        fixture.Flush();
        Assert.Equal(SwipeSide.None, swipe.OpenSide);
        fixture.Window.TouchMove(contact, at + new Vector(0, -20), RawInputModifiers.None);
        fixture.Window.TouchMove(contact, at + new Vector(0, -80), RawInputModifiers.None);
        fixture.Window.TouchEnd(contact, at + new Vector(0, -80), RawInputModifiers.None);
        fixture.Flush();
        Assert.True(scroll.Offset.Y > 30, $"Native sibling did not scroll: {scroll.Offset}.");
    }

    [AvaloniaFact]
    public void RevealPaintUsesNeutralAwAPixelsInLightDarkAndWhilePressed()
    {
        AwATheme.Install(Application.Current!);
        using var fixture = new Fixture("Message");
        var canvas = Assert.IsType<Canvas>(fixture.Window.Content);
        canvas.Background = new SolidColorBrush(Color.FromRgb(243, 243, 243));
        fixture.Window.RequestedThemeVariant = ThemeVariant.Light;
        fixture.Window.SetRenderScaling(2);
        int invoked = 0;
        fixture.Swipe.LeftItems = new SwipeItems(SwipeMode.Reveal, new SwipeItem("Flag", () => invoked++, RemainOpen: true));
        fixture.Swipe.Open(SwipeSide.Left);
        fixture.Flush();
        var action = fixture.Action(0);
        var at = action.TranslatePoint(new Point(8, 18), fixture.Window)!.Value;
        var fill = ReadActionPixel(fixture.Window, at);
        Assert.True(fill.R == fill.G && fill.G == fill.B && fill.R is >= 244 and <= 246,
            $"Expected original neutral RGB 245 over 243, actual {fill}.");
        fixture.Press(at);
        var pressed = ReadActionPixel(fixture.Window, at);
        Assert.True(pressed.R == pressed.G && pressed.G == pressed.B && pressed.R is >= 219 and <= 221,
            $"Expected pressed neutral RGB 220 over 243, actual {pressed}.");
        fixture.Release(at);
        Assert.Equal(1, invoked);
        Assert.Equal(fill, ReadActionPixel(fixture.Window, at));
        Assert.Equal(SwipeSide.Left, fixture.Swipe.OpenSide);

        fixture.Window.RequestedThemeVariant = ThemeVariant.Dark;
        canvas.Background = new SolidColorBrush(Color.FromRgb(32, 32, 32));
        fixture.Flush();
        Assert.Same(action, fixture.Action(0));
        var dark = ReadActionPixel(fixture.Window, at);
        Assert.True(dark.R == dark.G && dark.G == dark.B && dark.R is >= 38 and <= 40,
            $"Expected dark neutral RGB 39 over 32, actual {dark}.");
        Assert.Equal("Flag", ControlAutomationPeer.CreatePeerForElement(action)?.GetName());
    }

    [AvaloniaFact]
    public void RevealUsesScopedResourcesAndExplicitItemColorsWithoutReplacingTheNativeAction()
    {
        AwATheme.Install(Application.Current!);
        using var fixture = new Fixture("Message");
        var group = new SwipeItems(SwipeMode.Reveal, new SwipeItem("Flag", () => { }, "#FF5733", "#010D16", true));
        fixture.Swipe.LeftItems = group;
        var pressed = new SolidColorBrush(Colors.Teal);
        fixture.Window.Resources["SwipeItemBackground"] = Brushes.Beige;
        fixture.Window.Resources["SwipeItemForeground"] = Brushes.DarkMagenta;
        fixture.Window.Resources["SwipeItemBackgroundPressed"] = pressed;
        fixture.Swipe.Mode = SwipeMode.Execute;
        fixture.Swipe.Open(SwipeSide.Left);
        fixture.Flush();
        var button = Assert.IsType<Button>(fixture.Action(0));
        Assert.False(button.IsAccent); // The side overrides the owner.
        Assert.Equal(Color.FromRgb(255, 87, 51), Assert.IsAssignableFrom<ISolidColorBrush>(button.Background).Color);
        Assert.Equal(Color.FromRgb(1, 13, 22), Assert.IsAssignableFrom<ISolidColorBrush>(button.Foreground).Color);
        var at = button.TranslatePoint(new Point(8, 18), fixture.Window)!.Value;
        fixture.Press(at);
        // Like the original :active CSS, the semantic press color temporarily
        // overrides the explicit resting background, not the item's text color.
        Assert.Same(pressed, button.Background);
        Assert.Equal(Color.FromRgb(1, 13, 22), Assert.IsAssignableFrom<ISolidColorBrush>(button.Foreground).Color);
        fixture.Release(at);
        Assert.Equal(Color.FromRgb(255, 87, 51), Assert.IsAssignableFrom<ISolidColorBrush>(button.Background).Color);
        group.Mode = SwipeMode.Execute;
        fixture.Flush();
        Assert.Same(button, fixture.Action(0));
        Assert.True(button.IsAccent);

        fixture.Swipe.RightItems = new[] { new SwipeItem("Dismiss", () => { }) };
        fixture.Swipe.Open(SwipeSide.Right);
        fixture.Flush();
        button = Assert.IsType<Button>(fixture.Action(0));
        Assert.True(button.IsAccent);
        fixture.Swipe.Mode = SwipeMode.Reveal;
        fixture.Flush();
        Assert.Same(button, fixture.Action(0));
        Assert.False(button.IsAccent);
        Assert.Same(Brushes.Beige, button.Background);
        Assert.Same(Brushes.DarkMagenta, button.Foreground);
        fixture.Window.Resources["SwipeItemBackground"] = Brushes.Gold;
        fixture.Flush();
        Assert.Same(Brushes.Gold, button.Background);
    }

    [AvaloniaFact]
    public void RevealHonorsContrastWindowAndButtonTokensInsteadOfTheNeutralTints()
    {
        AwATheme.Install(Application.Current!);
        using var fixture = new Fixture("Message");
        fixture.Window.RequestedThemeVariant = new ThemeVariant("HighContrast", ThemeVariant.Dark);
        fixture.Window.Resources["SystemColorWindowColor"] = Brushes.Black;
        fixture.Window.Resources["SystemColorWindowTextColor"] = Brushes.Yellow;
        fixture.Window.Resources["SystemColorButtonFaceColor"] = Brushes.DarkBlue;
        fixture.Swipe.LeftItems = new[] { new SwipeItem("Flag", () => { }, RemainOpen: true) };
        fixture.Swipe.Open(SwipeSide.Left);
        fixture.Flush();

        var action = fixture.Action(0);
        Assert.Same(Brushes.Black, action.Background);
        Assert.Same(Brushes.Yellow, action.Foreground);
        var at = action.TranslatePoint(new Point(8, 18), fixture.Window)!.Value;
        fixture.Press(at);
        Assert.Same(Brushes.DarkBlue, action.Background);
        fixture.Release(at);
        Assert.Same(Brushes.Black, action.Background);
    }

    private static Color ReadActionPixel(Window window, Point coordinates)
    {
        using var image = window.CaptureRenderedFrame();
        Assert.NotNull(image);
        using var frame = image.Lock();
        var bytes = new byte[4];
        Marshal.Copy(IntPtr.Add(frame.Address, (int)(coordinates.Y * 2) * frame.RowBytes + (int)(coordinates.X * 2) * 4), bytes, 0, 4);
        return frame.Format == PixelFormat.Bgra8888
            ? Color.FromRgb(bytes[2], bytes[1], bytes[0]) : Color.FromRgb(bytes[0], bytes[1], bytes[2]);
    }

    [AvaloniaTheory]
    [InlineData(SwipeSide.Left, SwipeSide.Right, false)]
    [InlineData(SwipeSide.Right, SwipeSide.Left, false)]
    [InlineData(SwipeSide.Top, SwipeSide.Bottom, true)]
    [InlineData(SwipeSide.Bottom, SwipeSide.Top, true)]
    public void AnOpenTrayClampsAtCenterUntilAnotherGestureOnBothAxes(
        SwipeSide startSide, SwipeSide oppositeSide, bool touch)
    {
        AwATheme.Install(Application.Current!);
        using var fixture = new Fixture("Message");
        var swipe = fixture.Swipe;
        var origin = new Point(190, 125);
        bool vertical = startSide is SwipeSide.Top or SwipeSide.Bottom;
        int sign = startSide is SwipeSide.Top or SwipeSide.Left ? 1 : -1;
        Vector Delta(double distance) => vertical ? new Vector(0, sign * distance) : new Vector(sign * distance, 0);
        double Offset() => vertical ? fixture.FaceOffset.Y : fixture.FaceOffset.X;
        int executes = 0;
        var reveal = new SwipeItems(SwipeMode.Reveal, new SwipeItem("Reveal", () => throw new InvalidOperationException()));
        var execute = new SwipeItems(SwipeMode.Execute, new SwipeItem("Execute", () => executes++, RemainOpen: true));
        if (vertical)
        {
            swipe.TopItems = startSide == SwipeSide.Top ? reveal : execute;
            swipe.BottomItems = startSide == SwipeSide.Bottom ? reveal : execute;
        }
        else
        {
            swipe.LeftItems = startSide == SwipeSide.Left ? reveal : execute;
            swipe.RightItems = startSide == SwipeSide.Right ? reveal : execute;
        }
        swipe.Open(startSide);
        fixture.Flush();

        var contact = Begin();
        Move(contact, -20);
        Assert.Equal(sign * 28, Offset());
        Move(contact, -105);
        Assert.Equal(0, Offset());
        Assert.False(fixture.Tray.IsVisible);
        Assert.Equal(startSide, swipe.OpenSide); // The model remains committed until release.
        Cancel(contact, -105);
        Assert.Equal(sign * 48, Offset());
        Assert.Equal(startSide, swipe.OpenSide);
        Assert.Equal("Reveal", ControlAutomationPeer.CreatePeerForElement(fixture.Action(0))?.GetName());
        Assert.Equal(0, executes);

        contact = Begin();
        Move(contact, -20);
        End(contact, -105); // No final move sample: release itself must also respect the lock.
        Assert.Equal(0, Offset());
        Assert.Equal(SwipeSide.None, swipe.OpenSide);
        Assert.Equal(0, executes);

        // Starting closed still permits either sign during one captured gesture.
        contact = Begin();
        Move(contact, 20);
        Assert.Equal(sign * 20, Offset());
        Move(contact, -47);
        Assert.Equal(sign * -47, Offset());
        End(contact, -47);
        Assert.Equal(oppositeSide, swipe.OpenSide);
        Assert.Equal(sign * -48, Offset());
        Assert.Equal(1, executes);

        // A sticky Execute tray has the same initial-side lock when dragged closed.
        contact = Begin();
        Move(contact, 20);
        Move(contact, 105);
        Assert.Equal(0, Offset());
        End(contact, 105);
        Assert.Equal(SwipeSide.None, swipe.OpenSide);
        Assert.Equal(1, executes);

        IHeadlessTouchPointer? Begin()
        {
            if (touch) return fixture.Window.TouchBegin(origin, RawInputModifiers.None);
            fixture.Press(origin);
            return null;
        }

        void Move(IHeadlessTouchPointer? pointer, double distance)
        {
            var at = origin + Delta(distance);
            if (pointer is null) fixture.Drag(at);
            else
            {
                fixture.Window.TouchMove(pointer, at, RawInputModifiers.None);
                fixture.Flush();
            }
        }

        void End(IHeadlessTouchPointer? pointer, double distance)
        {
            var at = origin + Delta(distance);
            if (pointer is null) fixture.Release(at);
            else
            {
                using (pointer) fixture.Window.TouchEnd(pointer, at, RawInputModifiers.None);
                fixture.Flush();
            }
        }

        void Cancel(IHeadlessTouchPointer? pointer, double distance)
        {
            if (pointer is null)
            {
                Assert.IsAssignableFrom<IPointer>(Pointer(swipe)).Capture(fixture.Outside);
                fixture.Release(origin + Delta(distance));
            }
            else
            {
                pointer.Dispose(); // Headless emits actual raw TouchCancel.
                fixture.Flush();
            }
        }
    }

    private static void Activate(Control item) =>
        Assert.IsAssignableFrom<IInvokeProvider>(ControlAutomationPeer.CreatePeerForElement(item)).Invoke();

    private static IPointer? Pointer(SwipeControl swipe) =>
        (IPointer?)typeof(SwipeControl).GetField("_pointer", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(swipe);

    private static bool Key(InputElement target, Key key)
    {
        var args = new KeyEventArgs { Key = key, RoutedEvent = InputElement.KeyDownEvent };
        target.RaiseEvent(args);
        return args.Handled;
    }

    [AvaloniaFact]
    public void RevealMetricsMatchAwAWithoutChangingExecuteOrRecreatingTheAction()
    {
        AwATheme.Install(Application.Current!);
        var card = new NativeButton { Content = "Retained card" };
        using var f = new Fixture(card);
        int invoked = 0;
        var items = new SwipeItems(SwipeMode.Execute, new SwipeItem("Accept", () => invoked++, RemainOpen: true)
        {
            IconSource = "\uE8FB",
        });
        f.Swipe.ActionSize = 80;
        f.Swipe.LeftItems = items;
        f.Swipe.Open(SwipeSide.Left);
        f.Flush();
        var button = f.Action(0);
        var column = Assert.IsType<StackPanel>(button.Content);
        var glyph = Assert.IsType<TextBlock>(column.Children[0]);
        var label = Assert.IsType<TextBlock>(column.Children[1]);
        double executeFont = label.FontSize;
        Assert.Equal(4d, label.Bounds.Top - glyph.Bounds.Bottom, .01);
        Assert.Equal(new Thickness(6, 0), button.Padding);

        items.Mode = SwipeMode.Reveal;
        f.Flush();
        Assert.Same(button, f.Action(0));
        Assert.Same(card, f.Swipe.Content);
        Assert.Equal(80d, button.Bounds.Width, .01);
        Assert.Equal(16d, glyph.Bounds.Width, .01);
        Assert.Equal(16d, glyph.Bounds.Height, .01);
        Assert.Equal(2d, label.Bounds.Top - glyph.Bounds.Bottom, .01);
        Assert.Equal(12d, label.FontSize, .01);
        Assert.Equal(TextWrapping.Wrap, label.TextWrapping);
        Assert.Equal(TextAlignment.Center, label.TextAlignment);
        Assert.Equal(new Thickness(4, 4, 4, 2), button.Padding);
        var center = column.TranslatePoint(new Point(column.Bounds.Width / 2, column.Bounds.Height / 2), button);
        Assert.NotNull(center);
        Assert.Equal(button.Bounds.Height / 2 + 1, center.Value.Y, 1);
        Assert.Equal("Accept", ControlAutomationPeer.CreatePeerForElement(button)?.GetName());
        Activate(button);
        f.Flush();
        Assert.Equal(1, invoked);
        Assert.Equal(SwipeSide.Left, f.Swipe.OpenSide);

        items.Mode = SwipeMode.Execute;
        f.Flush();
        Assert.Same(button, f.Action(0));
        Assert.Same(glyph, column.Children[0]);
        Assert.Equal(4d, label.Bounds.Top - glyph.Bounds.Bottom, .01);
        Assert.Equal(executeFont, label.FontSize, .01);
        Assert.Equal(new Thickness(6, 0), button.Padding);
    }

    [AvaloniaFact]
    public void RevealPreservesFactoryIconSizeAndWrapsTextOnlyWithoutAnEmptySlot()
    {
        AwATheme.Install(Application.Current!);
        using var f = new Fixture("Card");
        var icon = new Border { Width = 29, Height = 31 };
        int materialized = 0;
        f.Swipe.ActionSize = 76;
        f.Swipe.LeftItems = new[]
        {
            new SwipeItem("Custom", () => { }) { IconSource = (Func<Control?>)(() => { materialized++; return icon; }) },
            new SwipeItem("A long wrapped action", () => { }),
        };
        f.Swipe.Open(SwipeSide.Left);
        f.Flush();
        var custom = Assert.IsType<StackPanel>(f.Action(0).Content);
        var label = Assert.IsType<TextBlock>(custom.Children[1]);
        Assert.Same(icon, custom.Children[0]);
        Assert.Equal(new Size(29, 31), icon.Bounds.Size);
        Assert.Equal(2d, label.Bounds.Top - icon.Bounds.Bottom, .01);
        Assert.Equal(1, materialized);

        var textOnly = f.Action(1);
        var text = Assert.IsType<TextBlock>(textOnly.Content);
        Assert.Equal(new Thickness(4, 4, 4, 2), textOnly.Padding);
        Assert.Equal(12d, text.FontSize, .01);
        Assert.Equal(TextWrapping.Wrap, text.TextWrapping);
        Assert.True(text.Bounds.Height > text.FontSize * 1.5);
        Assert.Equal("A long wrapped action", ControlAutomationPeer.CreatePeerForElement(textOnly)?.GetName());
    }

    private sealed class Fixture : IDisposable
    {
        public Fixture(object content)
        {
            Swipe = new SwipeControl(content) { Width = 300, Height = 150, ActionSize = 48 };
            Canvas.SetLeft(Swipe, 40);
            Canvas.SetTop(Swipe, 50);
            Outside = new NativeButton { Width = 32, Height = 24, Content = "O" };
            Window = new Window
            {
                Width = 420, Height = 270, RequestedThemeVariant = ThemeVariant.Dark,
                Content = new Canvas { Children = { Swipe, Outside } },
            };
            Window.Show();
            Flush();
        }

        public SwipeControl Swipe { get; }
        public Window Window { get; }
        public NativeButton Outside { get; }
        public StackPanel Tray => Part<StackPanel>("PART_SwipeTray");
        public Border Face => Part<Border>("PART_SwipeFace");
        public TranslateTransform FaceOffset => Assert.IsType<TranslateTransform>(Face.RenderTransform);
        public NativeButton Action(int index) => Assert.IsAssignableFrom<NativeButton>(Tray.Children[index]);

        private T Part<T>(string name) where T : Control =>
            Assert.Single(Swipe.GetVisualDescendants().OfType<T>(), child => child.Name == name);

        public void Press(Point point)
        {
            Window.MouseMove(point, RawInputModifiers.None);
            Window.MouseDown(point, MouseButton.Left, RawInputModifiers.None);
            Flush();
        }

        public void Drag(Point point)
        {
            Window.MouseMove(point, RawInputModifiers.LeftMouseButton);
            Flush();
        }

        public void Release(Point point)
        {
            Window.MouseUp(point, MouseButton.Left, RawInputModifiers.None);
            Flush();
        }

        public void Flush()
        {
            Dispatcher.UIThread.RunJobs();
            Window.UpdateLayout();
            Dispatcher.UIThread.RunJobs();
        }

        public void Dispose() => Window.Close();
    }
}
