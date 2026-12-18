[CmdletBinding()]
param([switch]$MeasurePalette,[switch]$MeasureContent)
Push-Location (Split-Path -Parent $PSScriptRoot)
try {
    $ErrorActionPreference='Stop'
    $relative=if($MeasureContent){
        'artifacts/avalonia-swipe-content-50/AwA.FluentUI.Avalonia.Gallery.exe'
    }else{
        'artifacts/avalonia-swipe-outside-48/AwA.FluentUI.Avalonia.Gallery.exe'
    }
    $exe=(Resolve-Path -LiteralPath $relative).Path
    Add-Type -AssemblyName UIAutomationClient,UIAutomationTypes
    $p=Start-Process -FilePath $exe -ArgumentList '--parity-awa-swipe-outside' -WindowStyle Hidden -PassThru
    try {
        $w=$null
        for($i=0;$i -lt 45 -and !$w;$i++){
            Start-Sleep -Milliseconds 200
            $p.Refresh()
            if($p.HasExited){throw 'Owned fixture exited'}
            if($p.MainWindowTitle -ceq 'AwA Avalonia Swipe Appearance Acceptance' -and $p.MainWindowHandle -ne 0 -and $p.Path -eq $exe){
                $w=[Windows.Automation.AutomationElement]::FromHandle($p.MainWindowHandle)
            }
        }
        if(!$w -or $w.Current.ProcessId -ne $p.Id){throw 'Owned Swipe fixture not found'}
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
        if((Find-Fixture 'Accept') -or (Find-Fixture 'Flag') -or !(Find-Fixture 'Swipe face parity')){throw 'Wrong initial Swipe fixture'}
        Invoke-Gesture 'Reveal actions' 'Flag'
        if(!(Find-Fixture 'Accept')){throw 'Reveal must show both native action controls'}
        if($MeasurePalette -or $MeasureContent){
            Add-Type -TypeDefinition @'
using System;
using System.Runtime.InteropServices;
public static class AwASwipePaintRect {
 [StructLayout(LayoutKind.Sequential)] public struct Rect { public int Left,Top,Right,Bottom; }
 [DllImport("dwmapi.dll")] public static extern int DwmGetWindowAttribute(IntPtr h,int a,out Rect r,int sz);
 [DllImport("user32.dll")] public static extern uint GetDpiForWindow(IntPtr h);
}
'@
            if([AwASwipePaintRect]::GetDpiForWindow($p.MainWindowHandle)-ne 192){throw 'Expected paired 192 DPI'}
            $frame=[AwASwipePaintRect+Rect]::new()
            if([AwASwipePaintRect]::DwmGetWindowAttribute($p.MainWindowHandle,9,[ref]$frame,16)-ne 0){throw 'No owned DWM bounds'}
            $a=(Find-Fixture 'Accept').Current.BoundingRectangle
            $flag=(Find-Fixture 'Flag').Current.BoundingRectangle
            $x=[int]($a.Left-$frame.Left+12);$y=[int]($a.Top-$frame.Top+8)
            if($x -lt 0 -or $y -lt 0 -or $a.Width -lt 140 -or $x+260+$frame.Left -gt $flag.Right){throw 'Owned action crop not valid'}
            $capture=(Resolve-Path 'artifacts/parity-capture-tools/capture-swipe-fixture.exe').Path
            $dir=Join-Path (Resolve-Path 'artifacts').Path ('avalonia-swipe-palette-'+(Get-Date -Format HHmmss-fff))
            & $capture ([string]$p.MainWindowHandle) "$($p.Id)" $x $y 260 20 450 $dir
            if($LASTEXITCODE -ne 0){throw 'Owned Swipe crop failed'}
            if($MeasureContent){
                $cx=[int]($a.Left - $frame.Left + 20); $cy=[int]($a.Top - $frame.Top + 6)
                $cw=[int]($flag.Right-$a.Left-40); $ch=[int]($a.Height-12)
                if($cx -lt 0 -or $cy -lt 0 -or $cw -lt 250 -or $cw -gt 320 -or $ch -lt 100 -or $ch -gt 140){throw 'Invalid two-action content crop.'}
                $contentDir=Join-Path (Resolve-Path 'artifacts').Path ('avalonia-swipe-content-'+(Get-Date -Format HHmmss-fff))
                & $capture ([string]$p.MainWindowHandle) "$($p.Id)" $cx $cy $cw $ch 450 $contentDir
                if($LASTEXITCODE -ne 0){throw 'Owned Swipe content crop failed.'}
                & py -3.14 -B tools/measure-swipe-content.py $contentDir $cw $ch
                if($LASTEXITCODE -ne 0){throw 'Owned Swipe content was not painted as two separated rows.'}
            }
            $audit=@'
from collections import Counter
from pathlib import Path
from PIL import Image
import json,sys
p=Path(sys.argv[1])
def color(im,x1,x2):
    return Counter(im.getpixel((x,y)) for x in range(x1,x2) for y in range(1,9)).most_common(1)[0][0]
with Image.open(p/'0.png') as frame:
    im=frame.convert('RGB')
    a,g=color(im,0,95),color(im,164,230)
if a!=g or a[0]!=a[1] or a[1]!=a[2] or not 243<=a[0]<=247:
    raise ValueError((a,g))
print(json.dumps(dict(acceptRgb=a, flagRgb=g, crop=[260,20], path=str(p))))
'@
            $audit | py -3.14 -B - $dir
            if($LASTEXITCODE -ne 0){throw 'Unexpected default Avalonia Reveal color'}
        }
        Invoke-Gesture 'Replay outside press' 'Outside clicks: 1; reveal None'
        if((Find-Fixture 'Accept') -or (Find-Fixture 'Flag')){throw 'External press left actions in the raw automation tree'}
        [pscustomobject]@{InitialClosed=$true;NativeActions=2;OutsideClicked=1;Closed=$true;ScopedRoutedInput=$true}|ConvertTo-Json -Compress
    } finally {
        if(!$p.HasExited -and $p.Path -eq $exe){[void]$p.CloseMainWindow();if(!$p.WaitForExit(5000)){Stop-Process -Id $p.Id}}
    }
} finally { Pop-Location }
