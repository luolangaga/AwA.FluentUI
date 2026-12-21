[CmdletBinding()]
param(
    [string]$OutputDirectory = 'artifacts/gallery-web',
    [ValidatePattern('^\d+\.\d+\.\d+(?:-[0-9A-Za-z.-]+)?$')]
    [string]$SdkVersion,
    [switch]$Interpreter
)

$ErrorActionPreference = 'Stop'
$project = Join-Path $PSScriptRoot '../samples/AwA.FluentUI.Gallery.Browser/AwA.FluentUI.Gallery.Browser.csproj'
$dotnet = (Get-Command dotnet -CommandType Application).Source
$sdk = @()
if ($SdkVersion) {
    $sdkListing = & $dotnet --list-sdks
    if ($LASTEXITCODE -ne 0) { throw 'Could not list installed .NET SDKs.' }
    $pattern = '^' + [regex]::Escape($SdkVersion) + '\s+\[(.+)\]$'
    foreach ($line in $sdkListing) {
        if ($line -match $pattern) {
            $sdk = @(Join-Path (Join-Path $Matches[1] $SdkVersion) 'dotnet.dll')
            break
        }
    }
    if ($sdk.Count -eq 0) { throw "The requested .NET SDK is not installed: $SdkVersion" }
}

$aot = if ($Interpreter) { 'false' } else { 'true' }
$out = $ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($OutputDirectory)
& $dotnet @sdk publish $project -c Release -o $out "-p:RunAOTCompilation=$aot"
if ($LASTEXITCODE -ne 0) {
    throw 'Web Gallery publish failed. For the AOT build, use a .NET 10 SDK with its wasm-tools workload.'
}
Write-Output ("Publish this entire directory: " + (Join-Path $out 'wwwroot'))
