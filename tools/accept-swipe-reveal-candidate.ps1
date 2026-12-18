[CmdletBinding()]
param([switch]$Appearance)

$ErrorActionPreference = 'Stop'
Push-Location (Split-Path -Parent $PSScriptRoot)
try {
    $exe = (Resolve-Path 'artifacts/swipe-reveal-candidate-build/AwA.FluentUI.Gallery.Desktop.exe').Path
    $captureExe = (Resolve-Path 'artifacts/parity-capture-tools/capture-gallery-window.exe').Path
    $output = Join-Path (Resolve-Path 'artifacts').Path ('awa-swipe-reveal-candidate-' + (Get-Date -Format 'yyyyMMdd-HHmmss-fff'))
    Add-Type -AssemblyName UIAutomationClient,UIAutomationTypes
    Add-Type -TypeDefinition @'
using System;
using System.Runtime.InteropServices;
public static class SwipeRevealCaptureRect {
    [StructLayout(LayoutKind.Sequential)] public struct Rect { public int Left,Top,Right,Bottom; }
    [DllImport("dwmapi.dll")] public static extern int DwmGetWindowAttribute(IntPtr h,int a,out Rect r,int bytes);
    [DllImport("user32.dll")] public static extern uint GetDpiForWindow(IntPtr h);
}
'@
    $fixtureArgument=if($Appearance){'--parity-swipe-reveal-appearance'}else{'--parity-swipe-reveal'}
    $p = Start-Process -FilePath $exe -ArgumentList $fixtureArgument,'--software' -WorkingDirectory (Split-Path $exe) -WindowStyle Hidden -PassThru
    $work = $null
    try {
        $window = $null
        for($i = 0; $i -lt 48 -and !$window; $i++) {
            Start-Sleep -Milliseconds 200
            $p.Refresh()
            if($p.HasExited){ throw "Owned fixture exited before UIA: $($p.ExitCode)" }
            if($p.MainWindowHandle -ne 0 -and $p.MainWindowTitle -ceq 'AwA.FluentUI Gallery' -and $p.Path -eq $exe) {
                $window = [Windows.Automation.AutomationElement]::FromHandle($p.MainWindowHandle)
            }
        }
        if(!$window -or $window.Current.ProcessId -ne $p.Id -or $p.Path -ne $exe){ throw 'Could not authenticate owned fixture.' }
        $hwnd = $p.MainWindowHandle
        $scope = [Windows.Automation.TreeScope]::Descendants
        function Find-Own([string]$name) {
            $window.FindFirst($scope, [Windows.Automation.AndCondition]::new(
                [Windows.Automation.PropertyCondition]::new([Windows.Automation.AutomationElement]::NameProperty, $name),
                [Windows.Automation.PropertyCondition]::new([Windows.Automation.AutomationElement]::ProcessIdProperty, $p.Id)))
        }
        $region = Find-Own 'Swipe face parity'
        $replay = Find-Own 'Replay right swipe'
        if(!$region -or !$replay){ throw 'Missing controls on exact fixture.' }
        if ((Find-Own 'Accept') -or (Find-Own 'Flag')) { throw 'Unrevealed tray present in initial accessibility tree.' }
        $dpi = [SwipeRevealCaptureRect]::GetDpiForWindow($hwnd)
        if($dpi -ne 192){ throw "192 DPI required for candidate crop; got $dpi." }
        $frame = [SwipeRevealCaptureRect+Rect]::new()
        if([SwipeRevealCaptureRect]::DwmGetWindowAttribute($hwnd,9,[ref]$frame,16) -ne 0){ throw 'Missing owned DWM bounds.' }
        $b = $region.Current.BoundingRectangle
        if([Math]::Abs($b.Width-1000) -gt 2 -or [Math]::Abs($b.Height-136) -gt 2){throw "Not the 500x68 DIP fixture: $b"}
        # Interior band from the leading edge and past both 80-DIP actions; no surrounding controls.
        $left = [int]($b.Left - $frame.Left + 2); $top = [int]($b.Top - $frame.Top + 12)
        $width = 350; $height = 44
        if($left -lt 0 -or $top -lt 0 -or $left+$width -gt $frame.Right-$frame.Left -or $top+$height -gt $frame.Bottom-$frame.Top){throw 'Crop not within owned window.'}
        $replayPattern=[Windows.Automation.InvokePattern]$replay.GetCurrentPattern([Windows.Automation.InvokePattern]::Pattern)
        $work = Start-Process -FilePath $captureExe -ArgumentList @("$hwnd","$($p.Id)","$left","$top","$width","$height",'5000',$output) -WindowStyle Hidden -PassThru
        Start-Sleep -Milliseconds 390
        if($p.HasExited -or $p.Path -ne $exe -or $p.MainWindowHandle -ne $hwnd -or $window.Current.ProcessId -ne $p.Id){ throw 'Fixture identity changed before replay.' }
        $replayPattern.Invoke()
        if(!$work.WaitForExit(8000) -or $work.ExitCode -ne 0){throw 'Owned WGC failed.'}
        $committed = Find-Own 'Swipe reveal: left committed'
        $accept = Find-Own 'Accept'
        $flag = Find-Own 'Flag'
        if(!$committed -or !$accept -or !$flag){throw 'Replay did not commit both owned native buttons.'}
        $a = $accept.Current.BoundingRectangle; $f = $flag.Current.BoundingRectangle
        if([Math]::Abs($a.Width-160) -gt 1 -or [Math]::Abs($f.Width-160) -gt 1 -or
            [Math]::Abs($a.Height-132) -gt 1 -or [Math]::Abs($f.Height-132) -gt 1 -or
            [Math]::Abs($a.Right-$f.Left) -gt 1 -or [Math]::Abs($a.Left-$b.Left-2) -gt 1 -or
            [Math]::Abs($a.Top-$b.Top-2) -gt 1 -or [Math]::Abs($f.Top-$a.Top) -gt 1){throw "Unexpected settled action bounds: Accept=$a Flag=$f Surface=$b"}
        if($Appearance){
            $palette=@'
from collections import Counter
from PIL import Image
from pathlib import Path
import json,sys
p=Path(sys.argv[1])
frames=json.loads((p/'capture.json').read_text())['frames']
with Image.open(p/frames[0]['png']) as im:
    rest=im.convert('RGB').getpixel((20,3))
with Image.open(p/frames[-1]['png']) as im:
    arr=im.convert('RGB')
    first=Counter(arr.getpixel((x,y)) for x in range(10,145) for y in range(1,10)).most_common(1)[0][0]
    second=Counter(arr.getpixel((x,y)) for x in range(174,300) for y in range(1,10)).most_common(1)[0][0]
if not (rest==(243,243,243) and first==second and first[0]==first[1]==first[2] and 243<=first[0]<=250):
    raise ValueError((rest,first,second))
print(json.dumps(dict(rest=rest, accept=first, flag=second, roi=[350,44], outsideClosed=True, outsideClickCount=1, path=str(p))))
'@
            $answer=$palette | py -3.14 -B - $output
            if($LASTEXITCODE -ne 0){throw 'Default Reveal palette verification failed'}
            $answer | Set-Content -LiteralPath (Join-Path $output 'palette-summary.json') -Encoding utf8
            Write-Output $answer
            return
        }
        $analysis = @'
import json, sys
from pathlib import Path
from PIL import Image
p=Path(sys.argv[1]); frames=json.loads((p/"capture.json").read_text())["frames"]
assert frames, "No captured frames"
im=[]
for f in frames:
    with Image.open(p/f["png"]) as image:
        rgb=image.convert("RGB")
        assert rgb.size==(350,44)
        im.append([rgb.getpixel((x,3)) for x in range(350)])
rest=im[0][0]
painted=im[-1][0]
assert max(abs(a-b) for a,b in zip(rest,painted))>=24,(rest,painted)
def leading(row):
    for i,c in enumerate(row):
        if max(abs(a-b) for a,b in zip(c,painted))>4:
            return i
    return len(row)
counts=[leading(r) for r in im]
assert counts[0]==0 and 316 <= counts[-1] <= 322, counts
intermediate=sorted(set(x for x in counts if 8<x<308))
assert len(intermediate)>=3,counts
assert all(b>=a-2 for a,b in zip(counts,counts[1:])), counts
print(json.dumps({"frames":len(frames),"distinctPartialLeadingWidthsPx":intermediate,"settledLeadingWidthPx":counts[-1],"qpc100ns":[frames[0]["qpc100ns"],frames[-1]["qpc100ns"]]}))
'@
        $result = $analysis | py -3.14 -B - $output
        if($LASTEXITCODE -ne 0){throw 'Candidate motion analysis failed.'}
        $outside=Find-Own 'Replay outside press'
        if(!$outside){throw 'Missing owned outside replay'}
        ([Windows.Automation.InvokePattern]$outside.GetCurrentPattern([Windows.Automation.InvokePattern]::Pattern)).Invoke()
        Start-Sleep -Milliseconds 300
        if(!(Find-Own 'Outside clicks: 1; reveal None') -or (Find-Own 'Accept') -or (Find-Own 'Flag')){
            throw 'Outside press did not dismiss without consuming the sibling click'
        }
        [ordered]@{
            scope='Original AwA candidate only; app-internal routed pointer, not physical mouse or WinUI pair'
            dpi=$dpi; pid=$p.Id; title=$p.MainWindowTitle; candidateExe=$exe
            crop=@($left,$top,$width,$height)
            accept=@(($a.Left-$b.Left),($a.Top-$b.Top),$a.Width,$a.Height)
            flag=@(($f.Left-$b.Left),($f.Top-$b.Top),$f.Width,$f.Height)
            motion=($result | ConvertFrom-Json)
            outsidePressClosed=$true; outsideClickCount=1
        } | ConvertTo-Json -Depth 6 | Set-Content -LiteralPath (Join-Path $output 'candidate-summary.json') -Encoding utf8
        Get-Content -LiteralPath (Join-Path $output 'candidate-summary.json')
        Write-Output $output
    } finally {
        if($work -and !$work.HasExited -and $work.Path -eq $captureExe){ Stop-Process -Id $work.Id }
        if(!$p.HasExited -and $p.Path -eq $exe){ [void]$p.CloseMainWindow(); if(!$p.WaitForExit(3500)){ Stop-Process -Id $p.Id } }
    }
} finally { Pop-Location }
