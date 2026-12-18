[CmdletBinding()]
param()
Push-Location (Split-Path -Parent $PSScriptRoot)
try {

$ErrorActionPreference='Stop'
$exe=(Resolve-Path 'artifacts/combo-arrow-motion-live/AwA.FluentUI.Gallery.Desktop.exe').Path
Add-Type -AssemblyName UIAutomationClient,UIAutomationTypes
$p=Start-Process -FilePath $exe -ArgumentList '--parity-combo-chevron-queue','--software' -WorkingDirectory (Split-Path $exe) -WindowStyle Hidden -PassThru
try {
  $root=[Windows.Automation.AutomationElement]::RootElement
  $nameProp=[Windows.Automation.AutomationElement]::NameProperty
  $id=[Windows.Automation.AutomationElement]::ProcessIdProperty
  $all=[Windows.Automation.TreeScope]::Descendants
  $win=$null; $observed=''
  for($i=0; $i -lt 36 -and !$win; $i++){ Start-Sleep -Milliseconds 250; $p.Refresh(); if($p.HasExited){break}; if($p.MainWindowHandle -ne 0 -and $p.MainWindowTitle -eq 'AwA.FluentUI Gallery' -and $p.Path -eq $exe){$win=[Windows.Automation.AutomationElement]::FromHandle($p.MainWindowHandle)} }
  $p.Refresh(); if($p.HasExited){ throw ('Fixture exited before UIA: '+$p.ExitCode) }; $observed='PID='+$p.Id+' WinTitle='+$p.MainWindowTitle+' Handle='+$p.MainWindowHandle; Write-Host $observed
  if(!$win -or $p.Path -ne $exe -or $win.Current.ProcessId -ne $p.Id){throw 'Could not verify the owned Combo fixture'}

  $region=$win.FindFirst($all,[Windows.Automation.AndCondition]::new(
    [Windows.Automation.PropertyCondition]::new($id,$p.Id),
    [Windows.Automation.PropertyCondition]::new($nameProp,'Colors'),
    [Windows.Automation.PropertyCondition]::new([Windows.Automation.AutomationElement]::ControlTypeProperty,[Windows.Automation.ControlType]::ComboBox)))
  if(!$region){throw 'Missing ComboBox fixture'}
  $b=$region.Current.BoundingRectangle
  Add-Type -TypeDefinition @'
using System;
using System.Runtime.InteropServices;
public static class ComboQueueRect {
 [StructLayout(LayoutKind.Sequential)] public struct Rect { public int Left,Top,Right,Bottom; }
 [DllImport("dwmapi.dll")] public static extern int DwmGetWindowAttribute(IntPtr h,int a,out Rect r,int bytes);
 [DllImport("user32.dll")] public static extern uint GetDpiForWindow(IntPtr h);
}
'@
  $frame=[ComboQueueRect+Rect]::new()
  if([ComboQueueRect]::DwmGetWindowAttribute($p.MainWindowHandle,9,[ref]$frame,16) -ne 0){throw 'No DWM bounds'}
  if([ComboQueueRect]::GetDpiForWindow($p.MainWindowHandle) -ne 192){throw 'Old reference requires 192 dpi'}
  $x=[int]($b.Right-$frame.Left-70);$y=[int]($b.Top-$frame.Top+5)
  if($x+$frame.Left -lt $b.Left -or $x+60+$frame.Left -gt $b.Right -or
     $y+$frame.Top -lt $b.Top -or $y+54+$frame.Top -gt $b.Bottom){throw "Old crop not within ComboBox: $b"}
  $capture=(Resolve-Path 'artifacts/parity-capture-tools/capture-gallery-window.exe').Path
  $out=Join-Path (Resolve-Path 'artifacts').Path ('awa-combo-queue-motion-'+(Get-Date -Format HHmmss-fff))
  $pArgs=@([string]$p.MainWindowHandle,"$($p.Id)","$x","$y",'60','54','2000',$out)
  $receiver=Start-Process -FilePath $capture -ArgumentList $pArgs -WindowStyle Hidden -PassThru
  $btn=$win.FindFirst($all,[Windows.Automation.AndCondition]::new(
    [Windows.Automation.PropertyCondition]::new($id,$p.Id),
    [Windows.Automation.PropertyCondition]::new($nameProp,'Replay quick cancellation')))
  if(!$btn){throw 'Missing replay button'}
  Start-Sleep -Milliseconds 550
  ([Windows.Automation.InvokePattern]$btn.GetCurrentPattern([Windows.Automation.InvokePattern]::Pattern)).Invoke()
  if(!$receiver.WaitForExit(4500) -or $receiver.ExitCode -ne 0){throw 'WGC failed on owned fixture'}
  Write-Output $out
  $analyzer=@'
import sys, json
from pathlib import Path
from PIL import Image
out=Path(sys.argv[1])
rows=json.loads((out/'capture.json').read_text())['frames']
stops=[]
for row in rows:
    with Image.open(out/row['png']) as img:
        im=img.convert('RGB')
    pts=[(y,max(0,230-im.getpixel((x,y))[0])) for y in range(6,47) for x in range(14,44)]
    total=sum(a for y,a in pts)
    if not total:
        raise ValueError('Arrow was absent')
    stops.append((row['qpc100ns'],sum(y*a for y,a in pts)/total))
rest=stops[0][1]
motion=[(t,v-rest) for t,v in stops]
peak=max(v for t,v in motion)
up=min(v for t,v in motion)
if not (len(motion)>=12 and 3.4<=peak<=4.1 and -1.9<=up<=-1.1 and abs(motion[-1][1])<=0.05):
    raise ValueError(f'Incomplete press/rebound: {motion}')
first_peak=next(i for i,(_,v) in enumerate(motion) if v>=3.4)
if sum(0.15<v<3.35 for _,v in motion[:first_peak])<2:
    raise ValueError('Capture missed the early down/release trajectory')
print(json.dumps({'frames':len(motion),'downPx':peak,'overshootPx':up,'settledPx':motion[-1][1]}))
'@
  $analyzer | py -3.14 -B - $out
  if($LASTEXITCODE -ne 0){throw 'Arrow motion analysis failed'}
}finally{
   if(!$p.HasExited -and $p.Path -eq $exe){[void]$p.CloseMainWindow();if(!$p.WaitForExit(5000)){Stop-Process -Id $p.Id}}
}
} finally { Pop-Location }
