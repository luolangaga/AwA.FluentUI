[CmdletBinding()]
param([string]$AwAUICheckout)
$ErrorActionPreference = 'Stop'
$repo = (Resolve-Path -LiteralPath (Join-Path $PSScriptRoot '..')).Path
if (!$AwAUICheckout) { $AwAUICheckout = Join-Path $repo '.refs/AwAUI' }
$upstream = (Resolve-Path -LiteralPath $AwAUICheckout).Path
$tag = 'v0.3.0-preview.1'
$commit = (& git -C $upstream rev-parse "$tag^{commit}") | Select-Object -First 1
if ($LASTEXITCODE -ne 0 -or $commit -notlike '6de3f3c*') { throw 'Expected the upstream AwAUI v0.3.0-preview.1 tag.' }
$stage = Join-Path $repo ('artifacts/gallery-appwindow-' + (Get-Date -Format 'yyyyMMdd-HHmmss'))
if (Test-Path -LiteralPath $stage) { throw "The isolated output already exists: $stage" }
[void](New-Item -ItemType Directory -Path $stage)
$zip = Join-Path $stage 'upstream.zip'
$tree = Join-Path $stage 'upstream'
& git -C $upstream archive --format=zip "--output=$zip" $commit src build tooling Directory.Build.props Directory.Build.targets Directory.Packages.props global.json
if ($LASTEXITCODE) { throw 'Could not export the pinned AwAUI sources.' }
Expand-Archive -LiteralPath $zip -DestinationPath $tree

$source = Join-Path $tree 'src/Windows/AwAUI.Win32/Win32Window.cs'
$text = [IO.File]::ReadAllText($source)
$anchor = '        uint exStyle = borderless ? WS_EX_APPWINDOW : 0;'
$patch = @'
        // A legacy HWND redirection bitmap covers Mica under the GPU AppWindow.
        if (options.Decorations == WindowDecorations.System && options.TransparentBackground)
            exStyle |= 0x00200000u; // WS_EX_NOREDIRECTIONBITMAP
'@
if (!$text.Contains($anchor)) { throw 'The upstream Win32 source does not match the verified patch.' }
[IO.File]::WriteAllText($source,$text.Replace($anchor,$anchor+[Environment]::NewLine+$patch),[Text.UTF8Encoding]::new($false))

$win32 = Join-Path $tree 'src/Windows/AwAUI.Win32/AwAUI.Win32.csproj'
& dotnet build $win32 -c Release -f net10.0 '-p:RestoreSources=https://api.nuget.org/v3/index.json'
if ($LASTEXITCODE) { throw 'The DComp-only Win32 backend did not build.' }
$backend = Join-Path (Split-Path $win32) 'bin/Release/net10.0/AwAUI.Win32.dll'
$desktop = Join-Path $repo 'samples/AwA.FluentUI.Gallery.Desktop/AwA.FluentUI.Gallery.Desktop.csproj'
$release = Join-Path $stage 'release'
& dotnet build $desktop -c Release -o $release '-p:UseGalleryAppWindow=true' '-p:AwAUIVersion=0.3.0-preview.1' "-p:GalleryCompositionBackend=$backend" '-p:RestoreSources=https://api.nuget.org/v3/index.json'
if ($LASTEXITCODE) { throw 'The native Gallery Release did not build.' }
Write-Output (Join-Path $release 'AwA.FluentUI.Gallery.Desktop.exe')
