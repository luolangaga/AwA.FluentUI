# 任务：给现有界面加控件

Use this when the project already renders an AwA.FluentUI / AwAUI interface and you need to add or change controls without replacing the existing page or window. Confirm the project's package/project reference, AwAUI version, and host as described in [SKILL.md](../SKILL.md). Every type used below is exported by `AwA.FluentUI` `0.1.0-preview.3`; search its exact heading in [api-catalog.md](api-catalog.md) for the full signature and read the base type for inherited properties such as `Content`, `Style`, `IsEnabled`, `Padding`, and `Spacing`.

## Inspect before editing

- Find the existing `UI.Component.Build()` (or `UIHost.Mount` root) and the container that owns the area: `StackPanel.Children`, `SettingsCard.Content`, `ContentControl.Content`, a `Grid` cell, or a `Window.Content`.
- Keep the existing layout and state ownership. Add one child or wrap the new controls in the smallest container that matches the surrounding idiom; do not rebuild an unrelated page.
- Names collide across layers. `AwA.FluentUI.Button` is not `AwAUI.UI.Button` or `AwAUI.Controls.Button`; `AwAUI.Controls.TextBox` is not `AwA.FluentUI.TextBox`. Prefer explicit `using AwA.FluentUI;` and qualify the rest (as [first-window.md](first-window.md) does) when both namespaces are imported.
- A Gallery page title is not always an exported API. Verify the type heading in [api-catalog.md](api-catalog.md) or against the actual package before using it.

## Find the right control

| Need | Start with |
| --- | --- |
| Actions and inputs | `Button`, `ToggleSwitch`, `CheckBox`, `RadioButton`, `Slider`, `NumberBox`, `TextBox`, `PasswordBox`, `SettingsCard` |
| Collections and selection | `ListView`, `TreeView`, `FlipView`, `ComboBox`, `TabView`, `NavigationView`, `BreadcrumbBar`, `SelectorBar` |
| Menus and flyouts | `MenuBar`, `MenuBarItem`, `MenuFlyoutItem`, `MenuFlyoutSubItem`, `CommandBar`, `ContentDialog`, `TeachingTip` |
| Layout and design | `StackPanel`, `Grid`, `Border`, `AcrylicBrush`, `LinearGradientBrush`, `ThemeShadow`, `Motion` |
| Platform-backed features | `MediaPlayerElement`, `FluentWindowShell`, `FluentWindowChrome`, `WindowActionExtensions` |

These are search terms, not a complete list. If a name is missing from the catalog section, it may be an upstream `AwAUI` type or only a Gallery sample name; inspect the example's imports before copying it.

## Pattern: compose a panel or add to an existing panel

`AwA.FluentUI.StackPanel` accepts children through `Children`; write control properties in object initializers, for example `new Button { Content = "保存", IsAccent = true }`. Both C# snippets compile against the pinned packages:

```csharp
using AwA.FluentUI;

StackPanel BuildSettingsPanel() => new()
{
    Spacing = 12,
    Padding = 24,
    Children =
    [
        new TextBlock { Text = "文档设置" },
        new Button { Content = "保存", IsAccent = true },
        new ToggleSwitch { Header = "自动保存", DefaultIsOn = true },
    ],
};
```

```csharp
using AwA.FluentUI;

void AddNotificationCard(StackPanel panel)
{
    panel.Children.Add(new SettingsCard
    {
        Header = "桌面通知",
        Description = "在通知中心显示提醒",
        Content = new ToggleSwitch
        {
            AriaLabel = "桌面通知",
            OnContent = "",
            OffContent = "",
            DefaultIsOn = true,
        },
    });
}
```

For an `.awaui` project (with `AwAUI.Markup` `0.2.22` referenced), the same card is markup. Component tags resolve through `@using AwA.FluentUI`; object-typed properties such as `Header` use `@("...")`, while `string` and `bool` properties accept literals:

```razor
@using AwA.FluentUI

<SettingsCard Header="@("桌面通知")" Description="在通知中心显示提醒">
    <ToggleSwitch AriaLabel="桌面通知"
                  OnContent=""
                  OffContent=""
                  DefaultIsOn="true" />
</SettingsCard>
```

## Pattern: let the control own its state, or control it explicitly

- Use `DefaultIsOn` once for an initially enabled switch that manages its own state.
- Use the nullable controlled property `IsOn` plus `IsOnChanged` only when the surrounding component owns that value. Do not pass the same constant controlled value on every render and expect user changes to persist. The complete draft/applied save-and-undo component is in [first-window.md](first-window.md).

```csharp
using AwA.FluentUI;

ToggleSwitch ControlledSwitch(bool value, Action<bool> onChanged) => new()
{
    Header = "桌面通知",
    IsOn = value,
    IsOnChanged = onChanged,
};
```

Inside a `UI.Component`, keep mutable values in `UI.State<T>` and update them from callbacks such as `OnClick` or `IsOnChanged`; reading `.Value` in `Build()` subscribes the component to rebuilds. Do not mutate a child element directly when a state-backed rebuild is available.

## Pattern: compose a menu

`MenuFlyoutItem` takes a `Click` callback, an optional icon glyph, or a command. The displayed `KeyboardAcceleratorTextOverride` is only text; add a real key handler when a shortcut must work.

```csharp
using AwA.FluentUI;

MenuBar BuildMenuBar() => new(
    new MenuBarItem("文件", new MenuFlyoutItem("新建", () => { })),
    new MenuBarItem("编辑", new MenuFlyoutItem("复制", () => { }, "\uE8C8")));
```

When checking a menu, exercise mouse and keyboard separately, including dismissal and focus return. Inspect the menu implementation before treating an accessible Invoke action as a physical click.

## Theme versus material

Use the host registration (`host.UseFluentUI()`) and the real resource tokens or brush types. A control's in-app brush and a Windows compositor backdrop operate at different layers: `AcrylicBrush` paints inside the app, while `WindowBackdrop` / `FluentWindowShell.Backdrop` request DWM material through the Windows host. Browser/WASM cannot request Windows DWM Mica, own a Win32 dialog, or participate in Windows Snap; see [windows.md](windows.md).

## Build and verify

Add the control to the existing project, then run `dotnet build` on that project. For visual changes, run the app and exercise the new control with a pointer, keyboard, and any save/undo path you added. Report exactly which interactions were observed.