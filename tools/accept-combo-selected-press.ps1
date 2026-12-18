[CmdletBinding()]
param([switch]$Dark)
$ErrorActionPreference='Stop'
Push-Location (Split-Path -Parent $PSScriptRoot)
try {
    $exe=(Resolve-Path -LiteralPath 'artifacts/combo-selected-press/AwA.FluentUI.Gallery.Desktop.exe').Path
    $capture=(Resolve-Path -LiteralPath 'artifacts/parity-capture-tools/capture-gallery-window.exe').Path
    Add-Type -AssemblyName UIAutomationClient,UIAutomationTypes
    Add-Type -TypeDefinition @"
using System;
using System.Runtime.InteropServices;
public static class ComboPressOwnedFrame {
 [StructLayout(LayoutKind.Sequential)] public struct Rect { public int Left,Top,Right,Bottom; }
 [DllImport("dwmapi.dll")] public static extern int DwmGetWindowAttribute(IntPtr h,int a,out Rect r,int size);
 [DllImport("user32.dll")] public static extern uint GetDpiForWindow(IntPtr h);
}
"@
    $flags=@('--parity-combo-selected-press','--software')
    if($Dark){$flags+='--parity-dark'}
    $proc=Start-Process -FilePath $exe -WorkingDirectory (Split-Path -Parent $exe) -ArgumentList $flags -WindowStyle Hidden -PassThru
    try {
        $w=$null
        for($i=0;$i -lt 45 -and !$w;$i++){
            Start-Sleep -Milliseconds 180
            $proc.Refresh()
            if($proc.HasExited){throw "Owned fixture exited: $($proc.ExitCode)."}
            if($proc.MainWindowTitle -ceq 'AwA.FluentUI Gallery' -and $proc.MainWindowHandle -ne 0 -and $proc.Path -ieq $exe){
                $w=[Windows.Automation.AutomationElement]::FromHandle($proc.MainWindowHandle)
            }
        }
        if(!$w -or $w.Current.ProcessId -ne $proc.Id){throw 'Owned Combo fixture not found.'}
        if([ComboPressOwnedFrame]::GetDpiForWindow($proc.MainWindowHandle) -ne 192){throw 'This crop expects 192 DPI.'}
        $scope=[Windows.Automation.TreeScope]::Descendants
        $owner=[Windows.Automation.PropertyCondition]::new([Windows.Automation.AutomationElement]::ProcessIdProperty,$proc.Id)
        $nameProperty=[Windows.Automation.AutomationElement]::NameProperty
        function Named($label,$role) {
            $conditions=@($owner,[Windows.Automation.PropertyCondition]::new($nameProperty,$label))
            if($role){$conditions+=[Windows.Automation.PropertyCondition]::new([Windows.Automation.AutomationElement]::ControlTypeProperty,$role)}
            $w.FindFirst($scope,[Windows.Automation.AndCondition]::new([Windows.Automation.Condition[]]$conditions))
        }
        function InvokeOwned($label) {
            $e=$null
            for($i=0;$i -lt 25 -and !$e;$i++){ $e=Named $label ([Windows.Automation.ControlType]::Button); if(!$e){Start-Sleep -Milliseconds 100} }
            if(!$e){throw "Owned input replay button not found: $label"}
            ([Windows.Automation.InvokePattern]$e.GetCurrentPattern([Windows.Automation.InvokePattern]::Pattern)).Invoke()
            Start-Sleep -Milliseconds 330
        }
        InvokeOwned 'Start Green replay'
        $row=Named Green ([Windows.Automation.ControlType]::ListItem)
        if(!$row){throw 'Opened Colors did not expose Green.'}
        $r=$row.Current.BoundingRectangle
        $frame=[ComboPressOwnedFrame+Rect]::new()
        if([ComboPressOwnedFrame]::DwmGetWindowAttribute($proc.MainWindowHandle,9,[ref]$frame,16) -ne 0){throw 'DWM bounds unavailable.'}
        $x=[int]($r.Left-$frame.Left)
        $y=[int]($r.Top-$frame.Top)
        $height=[int]$r.Height
        if($r.Width -lt 220 -or $height -lt 55 -or $height -gt 75 -or $x -lt 0 -or $y -lt 0){throw "Invalid Green crop: $r"}
        $prefix=Join-Path (Resolve-Path 'artifacts').Path ('awa-combo-selected-press-'+(Get-Date -Format HHmmss-fff))
        function SnapRow($action,$name){
            $ready=$null
            for($i=0;$i -lt 65 -and !$ready;$i++){
                $ready=Named $action $null
                if(!$ready){Start-Sleep -Milliseconds 110}
            }
            if(!$ready){throw "Did not observe stage $action."}
            if(!(Named Green ([Windows.Automation.ControlType]::ListItem))){throw "Green row gone during $name."}
            & $capture ([string]$proc.MainWindowHandle) "$($proc.Id)" $x $y 200 $height 460 "$prefix-$name"
            if($LASTEXITCODE -ne 0){throw "Local Green crop failed at $name."}
        }
        SnapRow 'Green hover, still selected' 'hover'
        SnapRow 'Green down, still selected' 'press'
        SnapRow 'Green cancel, still selected' 'return'
        $audit=@"
from collections import Counter
from pathlib import Path
from PIL import Image
import json, sys
prefix, variant=sys.argv[1:3]
blue=(76,194,255) if variant=='Dark' else (0,103,192)
out={}
for label in ('hover','press','return'):
    with Image.open(Path(prefix+'-'+label)/'0.png') as frame:
        im=frame.convert('RGB')
    h=im.height
    fill=Counter(im.getpixel((x,y)) for x in range(120,180) for y in range(h//2-4,h//2+4)).most_common(1)[0][0]
    pixels=[(x,y) for x in range(12) for y in range(h) if im.getpixel((x,y))==blue]
    span=max(y for x,y in pixels)-min(y for x,y in pixels)+1 if pixels else 0
    out[label]=dict(fill=fill,blueSpan=span,bluePixels=len(pixels))
print(json.dumps(dict(variant=variant,states=out,artifacts=prefix)))
a,b,c=out['hover'],out['press'],out['return']
if not (a==c and a['fill']!=b['fill'] and a['blueSpan']>b['blueSpan']>=12 and b['bluePixels']>0):
    raise ValueError('Green must switch fill/pill when held and restore on cancel')
"@
        $variant=if($Dark){'Dark'}else{'Light'}
        $audit | py -3.14 -B - $prefix $variant
        if($LASTEXITCODE -ne 0){throw 'Unexpected selected Green pixels.'}
    } finally {
        $proc.Refresh()
        if(!$proc.HasExited -and $proc.Path -ieq $exe){[void]$proc.CloseMainWindow();if(!$proc.WaitForExit(4000)){Stop-Process -Id $proc.Id -ErrorAction SilentlyContinue}}
        $proc.Dispose()
    }
}
finally {Pop-Location}
