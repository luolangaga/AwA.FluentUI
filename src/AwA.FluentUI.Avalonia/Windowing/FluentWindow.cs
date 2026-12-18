using global::Avalonia.Controls;
using global::Avalonia.Styling;
using global::Avalonia.Threading;

namespace AwA.FluentUI.Avalonia;

/// <summary>
/// A FluentUI window foundation that leaves the title bar, caption buttons, resize borders,
/// and window placement with the platform. The content is Avalonia's inherited <c>Content</c>.
/// </summary>
/// <remarks>
/// Platform-drawn decorations are the default. Windows 11 applications that want the AwA title
/// bar can opt in with <see cref="TryEnableAwAChrome"/> before showing the window.
/// </remarks>
public class FluentWindow : Window
{
    private ControlTheme? _awaChromeTheme;
    private bool _opened;

    public FluentWindow()
    {
        WindowDecorations = global::Avalonia.Controls.WindowDecorations.Full;
        ExtendClientAreaToDecorationsHint = false;
        Opened += (_, _) => _opened = true;
    }

    /// <summary>Opts into the AwA-drawn title bar on a native Windows 11 window before first show.</summary>
    /// <param name="createTitleBarContent">
    /// Optional factory for an interactive title bar slot. Return a fresh, unparented control each
    /// time it is called; the rest of the title bar remains a system drag region.
    /// </param>
    /// <returns>
    /// True if configured. False leaves the current settings untouched on unsupported platforms,
    /// after first show, or if the window is already using another decoration mode or theme.
    /// </returns>
    /// <remarks>
    /// The title bar does not wrap or replace <see cref="Content"/>. Bind the content root's margin
    /// to <see cref="Window.WindowDecorationMargin"/> once if placing content below the title bar.
    /// Window placement and Snap Layouts are owned by Windows and remain subject to system
    /// settings, supported window actions, and the application's minimum size.
    /// </remarks>
    public bool TryEnableAwAChrome(Func<Control?>? createTitleBarContent = null)
    {
        Dispatcher.UIThread.VerifyAccess();
        if (_awaChromeTheme is not null)
            return !_opened && !IsVisible && ReferenceEquals(WindowDecorationsTheme, _awaChromeTheme)
                && ExtendClientAreaToDecorationsHint;
        if (_opened || IsVisible || !OperatingSystem.IsWindowsVersionAtLeast(10, 0, 22000)
            || TryGetPlatformHandle() is not { HandleDescriptor: "HWND", Handle: var handle }
            || handle == IntPtr.Zero || WindowDecorations != global::Avalonia.Controls.WindowDecorations.Full
            || ExtendClientAreaToDecorationsHint || WindowDecorationsTheme is not null)
            return false;

        _awaChromeTheme = AwAWindowChrome.CreateTheme(this, createTitleBarContent);
        SetCurrentValue(WindowDecorationsThemeProperty, _awaChromeTheme);
        SetCurrentValue(ExtendClientAreaTitleBarHeightHintProperty, AwAWindowChrome.CaptionHeight);
        SetCurrentValue(ExtendClientAreaToDecorationsHintProperty, true);
        return true;
    }

    /// <summary>Requests that the platform minimize the window, if allowed.</summary>
    public void Minimize()
    {
        Dispatcher.UIThread.VerifyAccess();
        if (CanMinimize && WindowState != global::Avalonia.Controls.WindowState.Minimized)
            WindowState = global::Avalonia.Controls.WindowState.Minimized;
    }

    /// <summary>Requests that the platform maximize the window, if allowed.</summary>
    public void Maximize()
    {
        Dispatcher.UIThread.VerifyAccess();
        if (CanMaximize && WindowState != global::Avalonia.Controls.WindowState.Maximized)
            WindowState = global::Avalonia.Controls.WindowState.Maximized;
    }

    /// <summary>Returns the window to its normal (not maximized or minimized) state.</summary>
    public void Restore()
    {
        Dispatcher.UIThread.VerifyAccess();
        if (WindowState != global::Avalonia.Controls.WindowState.Normal)
            WindowState = global::Avalonia.Controls.WindowState.Normal;
    }

    /// <summary>Restores a maximized window; otherwise requests maximization if allowed.</summary>
    public void ToggleMaximize()
    {
        Dispatcher.UIThread.VerifyAccess();
        if (WindowState == global::Avalonia.Controls.WindowState.Maximized)
            Restore();
        else
            Maximize();
    }
}
