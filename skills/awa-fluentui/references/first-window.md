# 任务：创建第一个窗口

AwA.FluentUI is cross-platform, but this page uses the Windows desktop host as the concrete first-window example. Use it when creating a desktop application from a new or existing `.NET 10` project. First confirm the project's target framework and package versions as described in [SKILL.md](../SKILL.md): this page targets `net10.0` with `Luolan.AwA.FluentUI` `0.1.0-preview.3` and `AwAUI.Desktop` / `AwAUI.Desktop.Windows` `0.2.22`, all from NuGet.org. If the project already references `AwA.FluentUI` or different versions, keep them and verify the signatures against [api-catalog.md](api-catalog.md) and a build. For macOS, Linux, or browser/WASM hosts, replace the host packages and bootstrap as described in [windows.md](windows.md).

## 1. Create or open the project

Run these commands in PowerShell from an empty directory. If the project already targets `net10.0`, open its directory and skip the `dotnet new`/`cd` lines.

```powershell
dotnet new console -n AwAStarter -f net10.0 --no-restore
cd AwAStarter
```

## 2. Install from NuGet.org

```powershell
dotnet add package Luolan.AwA.FluentUI --version 0.1.0-preview.3 --no-restore
dotnet add package AwAUI.Desktop --version 0.2.22 --no-restore
dotnet add package AwAUI.Desktop.Windows --version 0.2.22 --no-restore
dotnet add package AwAUI.Markup --version 0.2.22 --no-restore
dotnet restore --source https://api.nuget.org/v3/index.json
```

The package ID is `Luolan.AwA.FluentUI`; the assembly and C# namespace remain `AwA.FluentUI`. `Luolan.AwA.FluentUI` brings the AwAUI control libraries; `AwAUI.Desktop` and `AwAUI.Desktop.Windows` provide the Windows host used by the entry point below. `AwAUI.Markup` compiles `.awaui` files at build time and is required only when you choose the `.awaui` variant in section 4; installing it alongside the other packages is harmless for the pure C# variant.

## 3. Add the complete entry point: `Program.cs`

Replace the template `Program.cs` with this file. `ConfigureHost(host => host.UseFluentUI())` registers the Fluent theme and control styles on the real `AwAUI.UI.UIHost`; `DesktopApplicationLifetime` supplies `MainWindow`. Write control properties in object initializers, as in `new Button { Content = "保存", IsAccent = true }`.

```csharp
using AwA.FluentUI;
using AwA.FluentUI.QuickStart;
using AwAUI;
using AwAUI.Desktop;
using AwAUI.Platform;
using AwAUI.UI;

return AwAppBuilder.Create()
    .UsePlatformDetect()
    .UseDefaultTextEngine()
    .ConfigureHost(host => host.UseFluentUI())
    .Run<PreferencesApp>(args);

public sealed class PreferencesApp : Application
{
    public override void OnFrameworkInitializationCompleted()
    {
        if (Lifetime is not DesktopApplicationLifetime desktop) return;
        desktop.MainWindow = new Window(new WindowOptions
        {
            Title = "AwA.FluentUI · 通知偏好",
            Size = new Size(520, 320),
            MinWidth = 340,
            MinHeight = 290,
        })
        {
            Content = new StackPanel
            {
                Padding = 24,
                Spacing = 16,
                Children =
                [
                    new AwA.FluentUI.TextBlock
                    {
                        Text = "通知偏好",
                        Style = "font-size:24px;font-weight:600",
                    },
                    new NotificationPreferences(),
                ],
            },
        };
    }
}
```

## 4. Add the content component: choose one authoring style

Both files below produce the same `AwA.FluentUI.QuickStart.NotificationPreferences` component and work with the same `Program.cs`. Keep exactly one of them in the project.

### Option A: pure C# `Component.Build()` — `NotificationPreferences.cs`

```csharp
using AwA.FluentUI;
using UI = AwAUI.UI;

namespace AwA.FluentUI.QuickStart;

// An editable draft and the applied value are intentionally separate.
internal sealed partial class NotificationPreferences : UI.Component
{
    readonly UI.State<bool> _draft = new(true);
    readonly UI.State<bool> _applied = new(true);
    readonly UI.State<string> _feedback = new("");

    protected override UI.Node Build()
    {
        bool dirty = _draft.Value != _applied.Value;
        string current = _applied.Value ? "开启" : "关闭";
        return new StackPanel
        {
            Spacing = 12,
            Children =
            [
                new SettingsCard
                {
                    Header = "桌面通知",
                    Description = "控制此示例中的通知偏好",
                    Content = new ToggleSwitch
                    {
                        Id = "quickstart-notifications",
                        AriaLabel = "桌面通知",
                        OnContent = "",
                        OffContent = "",
                        IsOn = _draft.Value,
                        IsOnChanged = value =>
                        {
                            _draft.Value = value;
                            _feedback.Value = "";
                        },
                    },
                },
                new UI.Div
                {
                    Style = "display:flex;gap:8px;flex-wrap:wrap",
                    Children =
                    [
                        new Button
                        {
                            Content = "保存",
                            Id = "quickstart-apply",
                            IsAccent = true,
                            IsEnabled = dirty,
                            OnClick = _ =>
                            {
                                _applied.Value = _draft.Value;
                                _feedback.Value = "已保存";
                            },
                        },
                        new Button
                        {
                            Content = "撤销更改",
                            Id = "quickstart-revert",
                            IsEnabled = dirty,
                            OnClick = _ =>
                            {
                                _draft.Value = _applied.Value;
                                _feedback.Value = "已撤销更改";
                            },
                        },
                    ],
                },
                new TextBlock
                {
                    Text = dirty ? $"有未保存的更改。当前生效：{current}。"
                        : _feedback.Value.Length == 0 ? $"当前生效：{current}。"
                        : $"{_feedback.Value}。当前生效：{current}。",
                    Id = "quickstart-status",
                    Attributes = new() { ["aria-live"] = "polite" },
                    Style = "white-space:normal",
                },
            ],
        };
    }
}
```

Reactive rebuilds come from `UI.State<T>` and `UI.Component.Build()`; `IsOn` makes `ToggleSwitch` controlled and `IsOnChanged` is its change callback. The draft and applied values stay separate so 保存 and 撤销更改 are deterministic. See [controls.md](controls.md) for the uncontrolled `DefaultIsOn` pattern and adding controls to an existing panel.

### Option B: `.awaui` single-file component — `NotificationPreferences.awaui`

With `AwAUI.Markup` installed, save this file next to `Program.cs` instead of `NotificationPreferences.cs`. It declares the same namespace and generated class name; markup uses PascalCase component tags, `@(...)` expressions for object-typed properties such as `Header` and `Content`, `@onclick` for click handlers, and `@code` for state and methods.

```razor
@using AwA.FluentUI
@namespace AwA.FluentUI.QuickStart

<StackPanel Spacing="12">
    <SettingsCard Header="@("桌面通知")" Description="控制此示例中的通知偏好">
        <ToggleSwitch id="quickstart-notifications"
                      AriaLabel="桌面通知"
                      OnContent=""
                      OffContent=""
                      IsOn="@_draft.Value"
                      IsOnChanged="v => _draft.Value = v" />
    </SettingsCard>
    <div style="display:flex;gap:8px;flex-wrap:wrap">
        <Button id="quickstart-apply"
                Content="@("保存")"
                IsAccent="true"
                IsEnabled="@Dirty"
                @onclick="Save" />
        <Button id="quickstart-revert"
                Content="@("撤销更改")"
                IsEnabled="@Dirty"
                @onclick="Revert" />
    </div>
    <TextBlock id="quickstart-status"
               aria-live="polite"
               Style="white-space:normal"
               Text="@StatusText" />
</StackPanel>

@code {
    readonly State<bool> _draft = new(true);
    readonly State<bool> _applied = new(true);
    readonly State<string> _feedback = new("");

    bool Dirty => _draft.Value != _applied.Value;
    string Current => _applied.Value ? "开启" : "关闭";
    string StatusText => Dirty ? $"有未保存的更改。当前生效：{Current}。"
        : _feedback.Value.Length == 0 ? $"当前生效：{Current}。"
        : $"{_feedback.Value}。当前生效：{Current}。";

    void Save()
    {
        _applied.Value = _draft.Value;
        _feedback.Value = "已保存";
    }

    void Revert()
    {
        _draft.Value = _applied.Value;
        _feedback.Value = "已撤销更改";
    }
}
```

The `.awaui` file is compiled into a partial `Component` class by `AwAUI.Markup` at build time; no `Build()` method is written by hand. If the build reports that the component is missing or the `.awaui` file is ignored, confirm the project references `AwAUI.Markup` `0.2.22` and that the file name matches the component name (`NotificationPreferences.awaui`).

## 5. Run and check

```powershell
dotnet run -c Release --no-restore
```

Expected result: a window titled `AwA.FluentUI · 通知偏好` with a `通知偏好` heading, a `桌面通知` settings card with a toggle, and 保存 / 撤销更改 buttons. Toggling the switch shows unsaved state; 保存 updates the status to `已保存。当前生效：关闭` (or `开启`); changing it again and clicking 撤销更改 restores the last applied value. This sample changes only in-memory state.

Next tasks: add controls to an existing interface in [controls.md](controls.md); add a custom Fluent title bar, DWM backdrop, or window actions in [windows.md](windows.md).