using AwAUI.Platform;
using AwAUI.UI;
using WindowHost = AwAUI.UI.Window;

namespace AwA.FluentUI;

/// <summary>
/// Window operations the title bar and resize grips need. The default implementation forwards to the
/// hosting <see cref="Window"/>; custom hosts (kiosk shells, embedded frames, tests) can supply their own.
/// </summary>
public interface IWindowActions
{
    bool IsMaximized { get; }
    bool IsActive { get; }
    bool BeginDragMove();
    bool BeginDragResize(WindowResizeEdge edge);
    bool ToggleMaximize();
    bool Minimize();
    void Close();
}

/// <summary>Forwards <see cref="IWindowActions"/> to an AwAUI window.</summary>
public sealed class WindowActions(WindowHost window) : IWindowActions
{
    public WindowHost Window { get; } = window;
    public bool IsMaximized => Window.IsMaximized;
    public bool IsActive => Window.Host?.Window.IsActive ?? true;
    public bool BeginDragMove() => Window.BeginDragMove();
    public bool BeginDragResize(WindowResizeEdge edge) => Window.BeginDragResize(edge);
    public bool ToggleMaximize() => Window.ToggleMaximize();
    public bool Minimize() => Window.Minimize();
    public void Close() => Window.Close();
}

/// <summary>A no-op target, used when the shell is hosted outside a desktop window.</summary>
public sealed class NullWindowActions : IWindowActions
{
    public static NullWindowActions Instance { get; } = new();
    public bool IsMaximized => false;
    public bool IsActive => true;
    public bool BeginDragMove() => false;
    public bool BeginDragResize(WindowResizeEdge edge) => false;
    public bool ToggleMaximize() => false;
    public bool Minimize() => false;
    public void Close() { }
}

public static class WindowActionExtensions
{
    public static IWindowActions AsWindowActions(this WindowHost? window)
        => window is null ? NullWindowActions.Instance : new WindowActions(window);
}
