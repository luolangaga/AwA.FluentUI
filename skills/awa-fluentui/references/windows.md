# 任务：实现窗口或标题栏行为

AwA.FluentUI is cross-platform through AwAUI hosts. The same `AwA.FluentUI` controls and theme work across Windows, macOS, Linux, and browser/WASM; identify the project's target framework and host packages in [SKILL.md](../SKILL.md) before choosing window APIs. Windows-only DWM materials, Snap Layouts, and custom caption operations only apply on a real Windows desktop window; the helpers below no-op or return `false` elsewhere and must not be presented as browser or cross-platform behavior. Window bootstrapping and chrome helpers below are C# entry-point code; a `.awaui` component can be assigned to `Window.Content` (or nested inside another `.awaui` component) as shown in [first-window.md](first-window.md).

## Identify the host

| Target | Host packages / entry point |
| --- | --- |
| Windows desktop (`net10.0`) | `AwAUI.Desktop` + `AwAUI.Desktop.Windows` `0.2.22` with `AwAppBuilder...UsePlatformDetect()...Run<TApp>(args)`. The complete example is in [first-window.md](first-window.md). |
| macOS desktop (`net10.0`) | `AwAUI.Desktop` + `AwAUI.Desktop.macOS` `0.2.22`; same `AwAppBuilder` and `UseFluentUI()` registration. |
| Linux desktop (`net10.0`) | `AwAUI.Desktop` + `AwAUI.Desktop.Linux` `0.2.22`; same `AwAppBuilder` and `UseFluentUI()` registration. |
| Browser / WebAssembly (`net10.0-browser`) | `AwAUI.Browser` (+ a renderer backend such as `AwAUI.Rhi.WebGL`); create `BrowserPlatform`, a canvas/window and `UIHost`, then call `host.UseFluentUI()` and `host.Mount(view)`. Use `samples/AwA.FluentUI.Gallery.Browser/Program.cs` in a source checkout as the verified bootstrap. |

Host types (`AwAUI.UI.Window`, `AwAUI.Platform.WindowOptions`, `AwAUI.UI.UIHost`) are listed in the upstream appendix of [api-catalog.md](api-catalog.md). Do not mix `AwAUI.Platform.WindowBackdrop` with `AwA.FluentUI.WindowBackdrop`; qualify them when both namespaces are imported.

## Choose a frame strategy

| Need | API and ownership |
| --- | --- |
| System title bar and border | Create an `AwAUI.UI.Window` with ordinary decorations and set `Content`. Do not add a second drawn caption. This is the default used by [first-window.md](first-window.md). |
| Draw the Fluent title bar, caption controls, and resize grips | Use `Decorations = WindowDecorations.None` and set `Content` to a `FluentWindowShell`. Supply `Title`, optional `Icon`, `TitleBarContent`, `Content`, and `Backdrop`. Keep one shell/title bar per window. |
| Title bar only, in an app-owned composition | Set `WindowDecorations.None` and compose `FluentTitleBar` yourself. Its `WindowActions` defaults to the hosting window; `PaneToggleInvoked`, `BackButtonInvoked`, `TitleBarContent`/`Content`, `RightHeader`, `ShowCaptionButtons`, and `Background` are declared on the type. Also add `WindowResizeGrips` or a `FluentWindowShell` if the borderless window must be resizable. |
| Apply native Windows DWM material or caption palette | `FluentWindowChrome.TryApply(window, options)` after an HWND exists (for example on `Opened`), or `window.UseFluentChrome()` to follow Windows appearance on open/activate. `FluentWindowChrome.Apply(hwnd, options)` requires the real HWND; `TryApply` returns whether anything was accepted. A `true` return does not prove every effect was honored by Windows or visible through an opaque surface. |
| Window actions for controls or alternate hosts | `window.AsWindowActions()` returns `IWindowActions` (activation state, drag move, resize edge, maximize/restore, minimize, close). Provide an implementation only when the host owns those actions; `NullWindowActions.Instance` is safe for non-window/test composition and is not a native window substitute. |
| Browser/WASM | Use `BrowserPlatform` + canvas + `UIHost`; mount shared content with `host.UseFluentUI(); host.Mount(view);`. A WebAssembly canvas cannot request DWM Mica, own a Win32 dialog, or participate in Windows Snap. |

`WindowBackdrop` includes `Auto`, `None`, `Mica`, `Acrylic`, and `Tabbed`, subject to the Windows compositor and OS settings. These are **system backdrop modes**, not arbitrary preview colors or background blur promised on every host. Verify Snap, minimize/restore, theme/material changes, DPI, and fallback on an actual target window. Code that resolves a maximize hit target is not by itself proof that the system Snap popup opens and completes placement.

## Complete custom-chrome window

This `Program.cs` compiles against `Luolan.AwA.FluentUI` `0.1.0-preview.3` + `AwAUI.Desktop` / `AwAUI.Desktop.Windows` `0.2.22` on `net10.0`. The entry point registers `host.UseFluentUI()`; the window removes system decorations and supplies its own `FluentWindowShell`.

```csharp
using AwA.FluentUI;
using AwAUI;
using AwAUI.Desktop;
using AwAUI.Platform;
using AwAUI.UI;

return AwAppBuilder.Create()
    .UsePlatformDetect()
    .UseDefaultTextEngine()
    .ConfigureHost(host => host.UseFluentUI())
    .Run<ChromeApp>(args);

public sealed class ChromeApp : Application
{
    public override void OnFrameworkInitializationCompleted()
    {
        if (Lifetime is not DesktopApplicationLifetime desktop) return;

        desktop.MainWindow = new Window(new WindowOptions
        {
            Title = "Fluent workspace",
            Size = new(900, 600),
            MinWidth = 480,
            MinHeight = 360,
            Decorations = WindowDecorations.None,
        })
        {
            Content = new FluentWindowShell
            {
                Title = "Fluent workspace",
                Backdrop = AwA.FluentUI.WindowBackdrop.Mica,
                TitleBarContent = new AwA.FluentUI.TextBox { PlaceholderText = "搜索" },
                PaneToggleInvoked = () => { },
                Content = new AwA.FluentUI.StackPanel
                {
                    Spacing = 12,
                    Padding = 24,
                    Children =
                    [
                        new AwA.FluentUI.TextBlock { Text = "Fluent workspace" },
                        new AwA.FluentUI.Button { Content = "保存", IsAccent = true },
                        new ToggleSwitch { Header = "自动保存", DefaultIsOn = true },
                    ],
                },
            },
        };
    }
}
```

For the simpler system frame, keep the window from [first-window.md](first-window.md): omit `Decorations = WindowDecorations.None` and make the panel itself the window's `Content`.

## Compose `FluentTitleBar` directly

Use this when the app owns the root layout instead of a `FluentWindowShell`. On a `WindowDecorations.None` window the bar drags the window, double-click toggles maximize, and draws minimize/maximize/close unless `ShowCaptionButtons = false`. Add `WindowResizeGrips` when the window must resize from its edges.

```csharp
using AwA.FluentUI;
using AwAUI.Platform;
using AwAUI.UI;

Window BuildTitleBarWindow()
{
    var window = new Window(new WindowOptions
    {
        Title = "Fluent workspace",
        Size = new(900, 600),
        Decorations = WindowDecorations.None,
    })
    {
        Content = new Div
        {
            Style = "width:100%;height:100%;display:flex;flex-direction:column;",
            Children =
            [
                new FluentTitleBar
                {
                    Title = "Fluent workspace",
                    IsPaneToggleVisible = true,
                    PaneToggleInvoked = () => { },
                    RightHeader = new AwA.FluentUI.TextBlock("就绪"),
                },
                new Div
                {
                    Style = "flex:1;min-height:0;",
                    Children =
                    [
                        new AwA.FluentUI.TextBlock("正文"),
                    ],
                },
                new WindowResizeGrips(),
            ],
        },
    };
    return window;
}
```

`FluentTitleBar` defaults `WindowActions` to the hosting window. Set `WindowActions` explicitly only for a custom host or when the title bar lives outside the window tree (for example a preview or a test). Pass `IsActive` from the window's activation state if you build the bar outside the shell; `FluentWindowShell` already does this.

## Apply DWM chrome to an existing window

Call after a real HWND exists. On non-Windows hosts these calls return `false` and change nothing, so keep UI logic independent of the return value.

```csharp
using AwA.FluentUI;
using AwAUI.Platform;
using AwAUI.UI;

Window BuildChromeWindow()
{
    var window = new Window(new WindowOptions
    {
        Title = "Fluent workspace",
        Size = new(900, 600),
    }).UseFluentChrome();
    return window;
}

void ApplyExplicitChrome(Window window)
{
    window.Opened += _ => FluentWindowChrome.TryApply(window, new FluentWindowOptions
    {
        Backdrop = AwA.FluentUI.WindowBackdrop.Mica,
        DarkMode = false,
        RoundedCorners = true,
    });
}
```

`UseFluentChrome()` wires open/activate handlers that call `FluentWindowChrome.TryApply` with `FluentWindowOptions.FromAppearance(SystemAppearance.Current())`. For explicit options, construct `FluentWindowOptions` in an object initializer as above; `FluentWindowOptions` uses init-only properties. If a caption color changes later, `FluentWindowChrome.Refresh(hwnd)` asks Windows to repaint the non-client frame.

## Window actions and lifetime

- Main window: assign `desktop.MainWindow` during desktop initialization.
- Secondary/modeless window: create the window on the UI dispatcher and call `child.Show(owner)` when it belongs to a parent, or `child.Show()` when independent.
- Native owned dialog: `await child.ShowDialogAsync<TResult>(owner)` and signal a result with `child.Close(result)`. Use an in-app `ContentDialog` instead when the experience is an overlay rather than an OS window; keep this distinction explicit in browser-capable code.
- `window.Minimize()`, `window.ToggleMaximize()`, `window.Close()`, and `window.Resize(size)` belong to the window; `BeginDragMove()` and `BeginDragResize(edge)` belong in actual pointer handlers. Read `WindowState`, `Capabilities`, and lifecycle events (`Opened`, `Activated`, `Deactivated`, `StateChanged`, `Closing`, `Closed`) rather than assuming every host supports every operation.

```csharp
using AwA.FluentUI;
using AwAUI.Platform;
using AwAUI.UI;

void WireDragHandle(Window window, Div dragHandle)
{
    IWindowActions actions = window.AsWindowActions();
    dragHandle.OnPointerDown = e =>
    {
        if (e.Button != PointerButtons.Left) return;
        e.PreventDefault();
        actions.BeginDragMove();
    };
}
```

```csharp
using AwAUI.Platform;
using AwAUI.UI;

async Task<bool> ConfirmAsync(Window owner)
{
    var dialog = new Window(new WindowOptions
    {
        Title = "保存更改？",
        Size = new(420, 220),
        IsModal = true,
    });
    dialog.Content = new AwA.FluentUI.StackPanel(
        new AwA.FluentUI.TextBlock("是否保存当前设置？"),
        new AwA.FluentUI.Button("保存", _ => dialog.Close(true)))
    { Spacing = 12, Padding = 24 };
    return await dialog.ShowDialogAsync<bool>(owner);
}
```

## Browser entry point

The browser host mounts shared AwA.FluentUI content on its existing `AwAUI.UI.UIHost`; do not construct `AwAUI.UI.Window` or call Win32-only operations there. In the repository, start from `samples/AwA.FluentUI.Gallery.Browser/Program.cs` and its host page: it establishes `BrowserPlatform`, the canvas and renderer, and the font collection before mounting.

```csharp
using AwA.FluentUI;
using AwAUI.UI;

void MountBrowserView(UIHost host, Node view)
{
    host.UseFluentUI();
    host.Mount(view);
}
```

Per-host theme/style registration, fonts, and bundled assets matter for browser examples. Run the browser build through a local static server, not by opening the WASM host HTML through `file://`. Use the real browser view for visual verification and do not infer browser frame rates or native DWM behavior from a software-rendered headless test.

## Verify on the actual host

- Build the real project (`dotnet build`), including its target framework; `net10.0-browser` cannot be validated by a desktop build.
- On Windows, verify drag, double-click maximize, caption buttons, resize grips, Snap menu, backdrop, and light/dark changes on a real window. On macOS/Linux, verify only the host behaviors that exist there; do not claim DWM results.
- In browser/WASM, verify mounting, theme, fonts, and pointer/keyboard interaction in a real browser. Report which interactions were actually exercised and on which host.