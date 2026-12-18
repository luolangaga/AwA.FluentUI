[CmdletBinding()]
param([switch]$Preview51)
Push-Location (Split-Path -Parent $PSScriptRoot)
try {
    $ErrorActionPreference='Stop'
    $path=if($Preview51){'artifacts/avalonia-continuity-51/AwA.FluentUI.Avalonia.Gallery.exe'}else{'artifacts/avalonia-swipe-content-50/AwA.FluentUI.Avalonia.Gallery.exe'}
    $exe=(Resolve-Path -LiteralPath $path).Path
    Add-Type -AssemblyName UIAutomationClient,UIAutomationTypes
    $p=Start-Process -FilePath $exe -ArgumentList '--parity-awa-flipview-neighbor' -WindowStyle Hidden -PassThru
    try {
        $w=$null
        for($i=0;$i -lt 45 -and !$w;$i++){
            Start-Sleep -Milliseconds 200
            $p.Refresh()
            if($p.HasExited){throw 'Owned fixture exited'}
            if($p.MainWindowTitle -ceq 'AwA Avalonia FlipView Appearance Acceptance' -and $p.MainWindowHandle -ne 0 -and $p.Path -eq $exe){
                $w=[Windows.Automation.AutomationElement]::FromHandle($p.MainWindowHandle)
            }
        }
        if(!$w -or $w.Current.ProcessId -ne $p.Id){throw 'Owned FlipView fixture not found'}
        function Find-Fixture([string]$label){
            $w.FindFirst([Windows.Automation.TreeScope]::Descendants,[Windows.Automation.AndCondition]::new(
                [Windows.Automation.PropertyCondition]::new([Windows.Automation.AutomationElement]::NameProperty,$label),
                [Windows.Automation.PropertyCondition]::new([Windows.Automation.AutomationElement]::ProcessIdProperty,$p.Id)))
        }
        function Invoke-Gesture([string]$name,[string]$expected){
            $b=Find-Fixture $name
            if(!$b){throw "Missing owned fixture action $name"}
            ([Windows.Automation.InvokePattern]$b.GetCurrentPattern([Windows.Automation.InvokePattern]::Pattern)).Invoke()
            for($i=0;$i -lt 40;$i++){
                Start-Sleep -Milliseconds 125
                if(Find-Fixture $expected){return}
            }
            throw "No expected gesture result: $expected"
        }
        if(!(Find-Fixture 'Selected page: 1') -or !(Find-Fixture 'Vertical FlipView diagnostic')){throw 'Wrong initial fixture'}
        Add-Type -TypeDefinition @"
using System;
using System.Runtime.InteropServices;
public static class FlipOwnedFrame {
 [StructLayout(LayoutKind.Sequential)] public struct Rect { public int Left,Top,Right,Bottom; }
 [DllImport("dwmapi.dll")] public static extern int DwmGetWindowAttribute(IntPtr h,int a,out Rect r,int size);
 [DllImport("user32.dll")] public static extern uint GetDpiForWindow(IntPtr h);
}
"@
        if([FlipOwnedFrame]::GetDpiForWindow($p.MainWindowHandle) -ne 192){throw 'Neighbor crop expects 192 DPI.'}
        $frame=[FlipOwnedFrame+Rect]::new()
        if([FlipOwnedFrame]::DwmGetWindowAttribute($p.MainWindowHandle,9,[ref]$frame,16) -ne 0){throw 'No DWM frame.'}
        $r=(Find-Fixture 'Vertical FlipView diagnostic').Current.BoundingRectangle
        if($r.Width -lt 780 -or $r.Height -lt 530){throw 'Unexpected viewport bounds.'}
        $x=[int]($r.Left-$frame.Left+520)
        $y=[int]($r.Top-$frame.Top+420)
        if($x -lt 0 -or $y -lt 0 -or $x+120 -gt $frame.Right-$frame.Left -or $y+108 -gt $frame.Bottom-$frame.Top){throw 'Invalid fixture crop.'}
        $capture=(Resolve-Path 'artifacts/parity-capture-tools/capture-flip-neighbor.exe').Path
        $prefix=Join-Path (Resolve-Path 'artifacts').Path ('avalonia-flip-neighbor-'+(Get-Date -Format HHmmss-fff))
        function Capture-Slot($name) {
            & $capture ([string]$p.MainWindowHandle) "$($p.Id)" $x $y 120 108 400 "$prefix-$name"
            if($LASTEXITCODE -ne 0){throw "Crop failed: $name"}
        }
        Capture-Slot 'rest'
        Invoke-Gesture 'Hold 45 DIP drag' 'Holding 45, page 1'
        if(Find-Fixture 'Page two'){throw 'Preview-only neighbor exposed to Windows automation.'}
        Capture-Slot 'held'
        Invoke-Gesture 'Release held drag' 'Gesture 45, page 1'
        Start-Sleep -Milliseconds 250
        Capture-Slot 'return'
        $audit=@"
from pathlib import Path
from PIL import Image
import json, sys
p=sys.argv[1]
red=(144,49,58)
green=(0,150,84)
seen={}
for mode in ('rest','held','return'):
    with Image.open(Path(p+'-'+mode)/'0.png') as frame:
        im=frame.convert('RGB')
    if im.size != (120,108):
        raise ValueError(im.size)
    pixels=list(im.get_flattened_data())
    seen[mode]=dict(red=pixels.count(red),green=pixels.count(green))
if seen['rest']['red'] < 12000 or seen['return']['red'] < 12000 or seen['rest']['green'] or seen['return']['green'] or seen['held']['green'] < 8000 or seen['held']['red'] < 1500:
    raise ValueError(seen)
print(json.dumps(dict(crop=[120,108],colors=seen,artifacts=p)))
"@
        $audit | py -3.14 -B - $prefix
        if($LASTEXITCODE -ne 0){throw 'Neighbor pixels did not track the held drag.'}
        Invoke-Gesture 'Replay 75 DIP drag' 'Gesture 75, page 2'
        $realPage=$null
        for($i=0;$i -lt 25 -and !$realPage;$i++){
            Start-Sleep -Milliseconds 150
            $el=Find-Fixture 'Page two'
            if($el -and !$el.Current.IsOffscreen -and !$el.Current.BoundingRectangle.IsEmpty){$realPage=$el}
        }
        if(!$realPage){throw 'FlipView did not present Page two on Windows'}
        [pscustomobject]@{ShortDip=45;ShortPage=1;LongDip=75;LongPage=2;Page2Visible=$true;ScopedRoutedInput=$true}|ConvertTo-Json -Compress
    } finally {
        if(!$p.HasExited -and $p.Path -eq $exe){[void]$p.CloseMainWindow();if(!$p.WaitForExit(5000)){Stop-Process -Id $p.Id}}
    }
} finally { Pop-Location }
