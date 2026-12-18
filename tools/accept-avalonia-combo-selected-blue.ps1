[CmdletBinding()]
param()
Push-Location (Split-Path -Parent $PSScriptRoot)
try {
    $ErrorActionPreference='Stop'
    $exe=(Resolve-Path 'samples/AwA.FluentUI.Avalonia.Gallery/bin/Release/net10.0/AwA.FluentUI.Avalonia.Gallery.exe').Path
    $capture=(Resolve-Path 'artifacts/parity-capture-tools/capture-awa-acceptance.exe').Path
    Add-Type -AssemblyName UIAutomationClient,UIAutomationTypes
    Add-Type -TypeDefinition @'
using System;
using System.Runtime.InteropServices;
using System.Text;
public static class ComboBlueNative {
    public delegate bool EnumFunc(IntPtr hwnd, IntPtr value);
    [DllImport("user32.dll")] public static extern bool EnumWindows(EnumFunc fn, IntPtr p);
    [DllImport("user32.dll")] public static extern IntPtr GetWindow(IntPtr hwnd, uint command);
    [DllImport("user32.dll")] public static extern uint GetWindowThreadProcessId(IntPtr hwnd, out uint process);
    [DllImport("user32.dll", CharSet=CharSet.Unicode)] public static extern int GetClassName(IntPtr hwnd, StringBuilder name, int max);
    [DllImport("user32.dll")] public static extern bool IsWindowVisible(IntPtr hwnd);
    [DllImport("user32.dll")] public static extern uint GetDpiForWindow(IntPtr hwnd);
}
'@
    $p=Start-Process -FilePath $exe -ArgumentList '--parity-awa-combo' -WindowStyle Hidden -PassThru
    try {
        $window=$null
        for($i=0;$i -lt 40 -and !$window;$i++){
            Start-Sleep -Milliseconds 250
            $p.Refresh()
            if($p.HasExited){throw 'Owned fixture exited'}
            if($p.MainWindowHandle -ne 0 -and $p.MainWindowTitle -eq 'AwA Avalonia Combo Appearance Acceptance' -and $p.Path -eq $exe){
                $window=[Windows.Automation.AutomationElement]::FromHandle($p.MainWindowHandle)
            }
        }
        if(!$window -or $window.Current.ProcessId -ne $p.Id){throw 'Owned fixture not found'}
        if([ComboBlueNative]::GetDpiForWindow($p.MainWindowHandle) -ne 192){throw 'A paired crop requires 192 DPI'}
        $combo=$window.FindFirst([Windows.Automation.TreeScope]::Descendants,[Windows.Automation.AndCondition]::new(
            [Windows.Automation.PropertyCondition]::new([Windows.Automation.AutomationElement]::AutomationIdProperty,'AwAComboAppearanceColors'),
            [Windows.Automation.PropertyCondition]::new([Windows.Automation.AutomationElement]::ProcessIdProperty,$p.Id)))
        if(!$combo){throw 'Expected owned ComboBox'}
        $state=[Windows.Automation.ExpandCollapsePattern]$combo.GetCurrentPattern([Windows.Automation.ExpandCollapsePattern]::Pattern)
        if($state.Current.ExpandCollapseState -ne [Windows.Automation.ExpandCollapseState]::Collapsed){throw 'Unexpected initial popup state'}
        $state.Expand()
        Start-Sleep -Milliseconds 400
        $hwnd=$p.MainWindowHandle
        $found=[Collections.Generic.List[IntPtr]]::new()
        $null=[ComboBlueNative]::EnumWindows({
            param([IntPtr]$h,[IntPtr]$ignored)
            if([ComboBlueNative]::GetWindow($h,4) -eq $hwnd -and [ComboBlueNative]::IsWindowVisible($h)){
                [uint32]$ownerId=0
                [void][ComboBlueNative]::GetWindowThreadProcessId($h,[ref]$ownerId)
                if($ownerId -eq $p.Id){
                    $class=[Text.StringBuilder]::new(96)
                    [void][ComboBlueNative]::GetClassName($h,$class,$class.Capacity)
                    if($class.ToString() -match '^Avalonia-[0-9a-f-]{36}$'){$found.Add($h)}
                }
            }
            return $true
        },[IntPtr]::Zero)
        if($found.Count -ne 1){throw "Expected one owned Avalonia popup, found $($found.Count)"}
        $out=Join-Path (Resolve-Path 'artifacts').Path ('avalonia-combo-blue-'+(Get-Date -Format HHmmss-fff))
        & $capture ([string]$found[0]) "$($p.Id)" 12 86 22 66 450 $out
        if($LASTEXITCODE -ne 0){throw 'Own selected marker capture failed'}
        $state.Collapse()
        Start-Sleep -Milliseconds 180
        if($state.Current.ExpandCollapseState -ne [Windows.Automation.ExpandCollapseState]::Collapsed){throw 'Native collapse did not finish'}
        $py=@'
from PIL import Image
from pathlib import Path
import json,sys
p=Path(sys.argv[1])
im=Image.open(p/'0.png').convert('RGB')
hits=[(x,y) for x in range(im.width) for y in range(im.height) if im.getpixel((x,y))==(0,103,192)]
if len(hits)!=172: raise ValueError('Unexpected solid selected blue count: '+str(len(hits)))
print(json.dumps(dict(path=str(p),solidBlue=len(hits),bounds=[min(x for x,y in hits),min(y for x,y in hits),max(x for x,y in hits),max(y for x,y in hits)],collapsed=True)))
'@
        $py | py -3.14 -B - $out
        if($LASTEXITCODE -ne 0){throw 'Selected color assertion failed'}
    } finally {
        if(!$p.HasExited -and $p.Path -eq $exe){[void]$p.CloseMainWindow();if(!$p.WaitForExit(5000)){Stop-Process -Id $p.Id}}
    }
} finally { Pop-Location }
