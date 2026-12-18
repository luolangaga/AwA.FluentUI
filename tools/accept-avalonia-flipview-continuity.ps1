[CmdletBinding()]
param()
$ErrorActionPreference='Stop'
Push-Location (Split-Path -Parent $PSScriptRoot)
try {
    $exe=(Resolve-Path -LiteralPath 'artifacts/avalonia-continuity-51/AwA.FluentUI.Avalonia.Gallery.exe').Path
    $capture=(Resolve-Path -LiteralPath 'artifacts/parity-capture-tools/capture-flip-neighbor.exe').Path
    Add-Type -AssemblyName UIAutomationClient,UIAutomationTypes
    Add-Type -TypeDefinition @"
using System;
using System.Runtime.InteropServices;
public static class FlipMotionParameters {
 [StructLayout(LayoutKind.Sequential)] public struct Rect { public int L,T,R,B; }
 [DllImport("dwmapi.dll")] public static extern int DwmGetWindowAttribute(IntPtr h,int a,out Rect r,int size);
 [DllImport("user32.dll")] public static extern uint GetDpiForWindow(IntPtr h);
 [DllImport("user32.dll", EntryPoint="SystemParametersInfoW", ExactSpelling=true)] public static extern bool GetClientAnimation(uint action,uint parameter,out int enabled,uint flags);
}
"@
    $enabled=0
    if(![FlipMotionParameters]::GetClientAnimation(0x1042,0,[ref]$enabled,0)){throw 'Could not read Windows animation preference; no interaction attempted.'}
    if(!$enabled){[ordered]@{windowsAnimates=$false;result='Opted out by system preference. Use deterministic Headless evidence.'}|ConvertTo-Json -Compress;return}
    $p=Start-Process -FilePath $exe -WorkingDirectory (Split-Path -Parent $exe) -ArgumentList '--parity-awa-flipview-neighbor' -WindowStyle Hidden -PassThru
    $rec=$null
    try {
        $w=$null
        for($i=0;$i -lt 50 -and !$w;$i++){
            Start-Sleep -Milliseconds 180;$p.Refresh()
            if($p.HasExited){throw 'Owned fixture exited.'}
            if($p.MainWindowTitle -ceq 'AwA Avalonia FlipView Appearance Acceptance' -and $p.MainWindowHandle -ne 0 -and $p.Path -ieq $exe){
                $w=[Windows.Automation.AutomationElement]::FromHandle($p.MainWindowHandle)
            }
        }
        if(!$w -or $w.Current.ProcessId -ne $p.Id){throw 'Owned FlipView motion fixture not verified.'}
        if([FlipMotionParameters]::GetDpiForWindow($p.MainWindowHandle) -ne 192){throw 'Fixture must run at 192 DPI.'}
        $scope=[Windows.Automation.TreeScope]::Descendants
        $owner=[Windows.Automation.PropertyCondition]::new([Windows.Automation.AutomationElement]::ProcessIdProperty,$p.Id)
        $nameProperty=[Windows.Automation.AutomationElement]::NameProperty
        function Find-Owned([string]$name){
            $c=[Windows.Automation.PropertyCondition]::new($nameProperty,$name)
            $w.FindFirst($scope,[Windows.Automation.AndCondition]::new($owner,$c))
        }
        $view=Find-Owned 'Vertical FlipView diagnostic'
        $replay=Find-Owned 'Replay 75 DIP drag'
        if(!$view -or !$replay -or $replay.Current.ControlType -ne [Windows.Automation.ControlType]::Button -or !(Find-Owned 'Selected page: 1')){
            throw 'Motion fixture is not at the expected initial state.'
        }
        $frame=[FlipMotionParameters+Rect]::new()
        if([FlipMotionParameters]::DwmGetWindowAttribute($p.MainWindowHandle,9,[ref]$frame,16) -ne 0){throw 'No DWM bounds.'}
        $r=$view.Current.BoundingRectangle
        $x=[int]($r.Left - $frame.L + 520)
        $y=[int]($r.Top - $frame.T + 12)
        if($r.Width -lt 780 -or $r.Height -lt 530 -or $x -lt 0 -or $y -lt 0 -or $x+24 -gt $frame.R-$frame.L -or $y+516 -gt $frame.B-$frame.T){throw 'Invalid viewport crop.'}
        $out=Join-Path (Resolve-Path 'artifacts').Path ('avalonia-flip-motion-'+(Get-Date -Format HHmmss-fff))
        $rec=Start-Process -FilePath $capture -ArgumentList @($p.MainWindowHandle.ToInt64(),$p.Id,$x,$y,24,516,4950,$out) -WindowStyle Hidden -RedirectStandardError "$out.stderr.txt" -PassThru
        Start-Sleep -Milliseconds 780
        ([Windows.Automation.InvokePattern]$replay.GetCurrentPattern([Windows.Automation.InvokePattern]::Pattern)).Invoke()
        if(!$rec.WaitForExit(9000) -or $rec.ExitCode -ne 0){throw 'Owned cropped motion capture did not complete.'}
        if(!(Find-Owned 'Gesture 75, page 2')){throw 'Replay did not select page 2.'}

        $audit=@"
import json,sys
from pathlib import Path
from PIL import Image
p=Path(sys.argv[1])
m=json.loads((p/'capture.json').read_text())
if m['pid']!=int(sys.argv[2]): raise ValueError('wrong PID')
signals=[]
for f in m['frames']:
    with Image.open(p/f['png']) as im:
        r=im.convert('RGB')
        n=sum(r.getpixel((12,y))==(0,150,84) for y in range(r.height))
    if not signals or signals[-1][1]!=n:
        signals.append((f['qpc100ns'],n))
baseline=signals[0][1]
levels=[(round((t-signals[0][0])/10000,1),n) for t,n in signals]
after_hold=[n for t,n in levels if 165<n<500]
print(json.dumps(dict(windowsAnimates=True,levels=levels,intermediate=len(set(after_hold)),artifact=str(p))))
if not (baseline==0 and any(125<=n<=155 for t,n in levels) and len(set(after_hold))>=3 and signals[-1][1]>=510):
    raise ValueError('Windows capture did not establish continued release motion')
idx=next(i for i,(_,n) in enumerate(levels) if 125<=n<=155)
seen=[n for _,n in levels[idx:]]
if any(b<a-2 for a,b in zip(seen,seen[1:])):
    raise ValueError('Visible neighbor moved backward upon commit')
"@
        $audit | py -3.14 -B - $out $p.Id
        if($LASTEXITCODE -ne 0){throw 'Continuation audit failed.'}
    } finally {
        if($rec){if(!$rec.HasExited -and $rec.Path -ieq $capture){Stop-Process -Id $rec.Id -ErrorAction SilentlyContinue};$rec.Dispose()}
        $p.Refresh()
        if(!$p.HasExited -and $p.Path -ieq $exe){[void]$p.CloseMainWindow();if(!$p.WaitForExit(4500)){Stop-Process -Id $p.Id -ErrorAction SilentlyContinue}}
        $p.Dispose()
    }
}
finally {Pop-Location}
