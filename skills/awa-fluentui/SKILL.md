---
name: awa-fluentui
description: Build and extend original AwA.FluentUI (AwAUI) C# apps and controls across Windows, macOS, Linux, and browser/WASM. Use for creating a first window, adding Fluent controls to an existing interface, implementing window or title-bar behavior, or finding real AwA.FluentUI APIs. Not for the Avalonia port, WinUI XAML, or WPF.
---

# AwA.FluentUI

Original C# library built on AwAUI nodes. It is **cross-platform**: the same controls and theme run on Windows, macOS and Linux desktop hosts and in browser/WASM, while native chrome (DWM backdrop, Snap Layouts, Win32 dialogs) is Windows-only. NuGet package: `Luolan.AwA.FluentUI`; assembly and C# namespace: `AwA.FluentUI`. Pinned preview: `0.1.0-preview.3`, paired with AwAUI `0.2.22` host packages. Components can be written as pure C# `Component.Build()` or as `.awaui` single-file markup (compiled at build time by `AwAUI.Markup`); both produce AwAUI nodes and can be mixed.

## Workflow

1. **Identify version and host first.** Read the project's `.csproj`, `obj/project.assets.json`, and existing entry point before choosing APIs: target framework (`net10.0` desktop or `net10.0-browser`), the `Luolan.AwA.FluentUI` / `AwA.FluentUI` reference (NuGet or project reference), the host packages (`AwAUI.Desktop` + `AwAUI.Desktop.Windows` / `.macOS` / `.Linux`, or `AwAUI.Browser`), and current `UseFluentUI()` registration. Keep the project's versions and host; do not silently replace them or switch to the Avalonia port, WPF, or WinUI XAML.
2. **Open the reference for the task.** Read only the relevant file:
   - 创建第一个窗口 / first window (C# `Component.Build()` and `.awaui` variants): [references/first-window.md](references/first-window.md)
   - 给现有界面加控件 / add controls to an existing interface: [references/controls.md](references/controls.md)
   - 实现窗口或标题栏行为 / window or title-bar behavior: [references/windows.md](references/windows.md)
   - 查类型和成员 / exact type or member lookup: [references/api-catalog.md](references/api-catalog.md)
   - 维护 API 目录 / regenerate or validate the catalog: [references/catalog-maintenance.md](references/catalog-maintenance.md)
3. **Use real APIs and the project's authoring style.** Search the exact type heading in `api-catalog.md` for declared public members and constructors, then follow its base type for inherited members such as `Content`, `Style`, and `IsEnabled`. If the project already uses `.awaui` files, keep that style and read the markup rules in [first-window.md](references/first-window.md); if it uses C# components, extend `Component.Build()`. The catalog is generated from source build 0.1.0-preview.2; when the project uses NuGet or a different version, confirm the signature against that package (or by building) before relying on it. Do not invent properties, overloads, `.awaui` syntax, or example output.
4. **Build, then verify behavior.** Adapt the task example to the project's existing structure, run `dotnet build` on the real project (including its actual target framework), and run the app when the change is visible. A successful build, Gallery presence, or headless test does not prove pointer/keyboard input, DWM backdrop, Snap behavior, or browser runtime behavior; state which host and interactions were actually exercised.

## Install and invoke

- **NuGet (manual path):** from NuGet.org install `Luolan.AwA.FluentUI` `0.1.0-preview.3`; add AwAUI `0.2.22` host packages for the target: `AwAUI.Desktop` is the platform-neutral composition root, paired with `AwAUI.Desktop.Windows`, `AwAUI.Desktop.macOS`, or `AwAUI.Desktop.Linux` for desktop, or `AwAUI.Browser` for `net10.0-browser`. Add `AwAUI.Markup` `0.2.22` when the project uses or will use `.awaui` files. Register `host.UseFluentUI()` on `AwAUI.UI.UIHost` in the entry point. Windows desktop commands, both component variants, and the first window are in [first-window.md](references/first-window.md); host differences are in [windows.md](references/windows.md).
- **Agent Skill (AI path):** ask your AI tool to fetch and install the whole `skills/awa-fluentui` folder from GitHub (`https://github.com/luolangaga/AwA.FluentUI/tree/main/skills/awa-fluentui`), keeping `SKILL.md`, `references/`, and `scripts/` together under the directory name `awa-fluentui`. Send this install prompt:
  > 请从这个 GitHub 仓库为我安装 Agent Skill：https://github.com/luolangaga/AwA.FluentUI/tree/main/skills/awa-fluentui 。把整个 awa-fluentui 文件夹（包含 SKILL.md、references/ 和 scripts/）放到你的 Skills 目录，目录名保留 awa-fluentui；安装完成后告诉我。

  Then invoke `$awa-fluentui` in the project. If the tool has no skill support, point it at this `SKILL.md` and the referenced files.