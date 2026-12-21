# Gallery 原生发行包（AwAUI 0.3.0）

- Linux：解包对应架构的 tar.gz，运行其中的 `AwA.FluentUI.Gallery.Desktop`。采用 AwAUI 0.3.0 的桌面单入口，自动按环境选择 Wayland 或 X11；系统仍需显示服务。媒体示例依赖系统 GStreamer。
- macOS：解包后打开 `AwA.FluentUI Gallery.app`。Apple 芯片选 ARM64，Intel 选 x64。交叉构建的预览包含 .NET 运行时，不是已公证的安装程序。
- 鸿蒙 NEXT：`samples/AwA.FluentUI.Gallery.HarmonyOS` 使用同一 Gallery 视图，通过 AwAUI 0.3.0 `OhosAppBuilder`、ArkTS XComponent 和 NativeAOT 共享库运行。项目中的 App 宿主来自上游 [v0.3.0 模板](https://github.com/AwAUI/AwAUI/tree/v0.3.0/templates/awaui-harmony-app)，保留其许可证。需要完整 DevEco/Hvigor 和鸿蒙 NDK；真机安装须使用匹配设备和应用 ID 的签名配置。

在仓库根目录用 .NET 10 SDK 或兼容 SDK 发布桌面预览：

```powershell
dotnet publish samples/AwA.FluentUI.Gallery.Desktop -c Release -r linux-x64 --self-contained true -o artifacts/publish/linux-x64
python tools/package-gallery-desktop.py linux-x64 artifacts/publish/linux-x64 artifacts/packages
```

替换两处 RID 可生成 `linux-arm64`、`osx-arm64` 和 `osx-x64` 版本。鸿蒙工具链就绪后，在鸿蒙项目目录运行 `awaui harmony doctor` 和 `awaui harmony build --abi arm64 --hap`；原生交叉链接使用 Linux 或 WSL 的 NDK。默认不包含签名材料。
