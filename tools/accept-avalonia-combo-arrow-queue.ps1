[CmdletBinding()]
param([ValidateSet(30,350)][int]$HoldMilliseconds = 30)
Push-Location (Split-Path -Parent $PSScriptRoot)
try {

$ErrorActionPreference='Stop'
$exe=(Resolve-Path 'samples/AwA.FluentUI.Avalonia.Gallery/bin/Release/net10.0/AwA.FluentUI.Avalonia.Gallery.exe').Path
Add-Type -AssemblyName UIAutomationClient,UIAutomationTypes
$p=Start-Process -FilePath $exe -ArgumentList '--parity-awa-combo-chevron-queue' -WorkingDirectory (Split-Path $exe) -Environment @{ AWA_COMBO_CHEVRON_REPLAY_HOLD_MS = [string]$HoldMilliseconds } -WindowStyle Hidden -PassThru
try {
  $root=[Windows.Automation.AutomationElement]::RootElement
  $nameProp=[Windows.Automation.AutomationElement]::NameProperty
  $id=[Windows.Automation.AutomationElement]::ProcessIdProperty
  $all=[Windows.Automation.TreeScope]::Descendants
  $win=$null; $observed=''
  for($i=0; $i -lt 36 -and !$win; $i++){ Start-Sleep -Milliseconds 250; $p.Refresh(); if($p.HasExited){break}; if($p.MainWindowHandle -ne 0 -and $p.MainWindowTitle -eq 'AwA Avalonia Combo Appearance Acceptance' -and $p.Path -eq $exe){$win=[Windows.Automation.AutomationElement]::FromHandle($p.MainWindowHandle)} }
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
  $capture=(Resolve-Path 'artifacts/parity-capture-tools/capture-awa-acceptance.exe').Path
  $out=Join-Path (Resolve-Path 'artifacts').Path ('avalonia-combo-queue-motion-'+(Get-Date -Format HHmmss-fff))
  $btn=$win.FindFirst($all,[Windows.Automation.AndCondition]::new(
    [Windows.Automation.PropertyCondition]::new($id,$p.Id),
    [Windows.Automation.PropertyCondition]::new($nameProp,'Replay quick cancellation')))
  if(!$btn){throw 'Missing replay button'}
  # Resolve the potentially slow first UIA query before starting the finite capture.
  $replay=[Windows.Automation.InvokePattern]$btn.GetCurrentPattern([Windows.Automation.InvokePattern]::Pattern)
  $pArgs=@([string]$p.MainWindowHandle,"$($p.Id)","$x","$y",'60','54','5000',$out)
  $receiver=Start-Process -FilePath $capture -ArgumentList $pArgs -WindowStyle Hidden -PassThru
  # The recorder flushes PNGs at completion, so verify lead-in via common QPC after capture.
  Start-Sleep -Milliseconds 550
  $invokeQpc100ns=[long]([System.Diagnostics.Stopwatch]::GetTimestamp() *
    (10000000.0 / [System.Diagnostics.Stopwatch]::Frequency))
  $replay.Invoke()
  if(!$receiver.WaitForExit(8000) -or $receiver.ExitCode -ne 0){throw 'WGC failed on owned fixture'}
  $receipt=$win.FindAll($all,[Windows.Automation.PropertyCondition]::new($id,$p.Id)) |
    ForEach-Object {$_.Current.Name} | Where-Object {$_ -like 'Replay QPC *'} | Select-Object -First 1
  if(!$receipt -or $receipt -notmatch '^Replay QPC (\d+) (\d+) (\d+) (\d+)$'){throw 'Owned fixture did not return the pointer timestamps'}
  if([int]$Matches[1] -ne $HoldMilliseconds){throw 'Owned fixture did not use the requested hold'}
  $input=[ordered]@{
    holdMilliseconds=$HoldMilliseconds
    invoke100ns=$invokeQpc100ns
    pressQpc=[long]$Matches[2]
    cancelQpc=[long]$Matches[3]
    frequency=[long]$Matches[4]
  }
  $input | ConvertTo-Json | Set-Content -LiteralPath (Join-Path $out 'input.json') -Encoding utf8
  Write-Output $out
  $analyzer=@'
import sys, json
from collections import Counter
from pathlib import Path
from PIL import Image
out=Path(sys.argv[1])
rows=json.loads((out/'capture.json').read_text())['frames']
stamp=json.loads((out/'input.json').read_text(encoding='utf-8-sig'))
press=stamp['pressQpc']*10_000_000//stamp['frequency']
cancel=stamp['cancelQpc']*10_000_000//stamp['frequency']
stops=[]
backgrounds=set()
rest_mass=None
for row in rows:
    with Image.open(out/row['png']) as img:
        im=img.convert('RGB')
    # The native pressed state darkens the entire field. Measure only contrast
    # against this frame's local modal background, not against a fixed white.
    pixels=[(y,im.getpixel((x,y))[0]) for y in range(16,40) for x in range(18,42)]
    bg=Counter(v for y,v in pixels).most_common(1)[0][0]
    backgrounds.add(bg)
    pts=[(y,bg-v) for y,v in pixels if bg-v>=12]
    total=sum(a for y,a in pts)
    if len(pts)<20 or not total:
        raise ValueError('Arrow was absent')
    if rest_mass is None:
        rest_mass=total
    if not .65*rest_mass<=total<=1.35*rest_mass:
        raise ValueError(f'Arrow contrast mass changed unexpectedly: {total} vs {rest_mass}')
    stops.append((row['qpc100ns'],sum(y*a for y,a in pts)/total))
if not (stops[0][0]<press<cancel<stops[-1][0] and stamp['invoke100ns']<press):
    raise ValueError('Capture does not span the input and rebound')
rest=stops[0][1]
motion=[(t,v-rest) for t,v in stops]
peak=max(v for t,v in motion)
up=min(v for t,v in motion)
if not (len(motion)>=12 and 3.4<=peak<=4.1 and -1.9<=up<=-1.1 and abs(motion[-1][1])<=0.05):
    raise ValueError(f'Incomplete press/rebound: {motion}')
first_peak=next(i for i,(_,v) in enumerate(motion) if v>=3.4)
if (motion[first_peak][0] < cancel) != (stamp['holdMilliseconds'] == 350):
    raise ValueError('Down endpoint was not on the expected side of pointer cancellation')
if sum(0.15<v<3.35 for _,v in motion[:first_peak])<2:
    raise ValueError('Capture missed the early down/release trajectory')
print(json.dumps({'frames':len(motion),'downPx':peak,'overshootPx':up,'settledPx':motion[-1][1],
                  'backgroundLevels':sorted(backgrounds),
                  'holdMs':(cancel-press)/10_000,
                  'leadInMs':(press-stops[0][0])/10_000}))
'@
  $result=$analyzer | py -3.14 -B - $out
  if($LASTEXITCODE -ne 0){throw 'Arrow motion analysis failed'}
  $result | Set-Content -LiteralPath (Join-Path $out 'motion.json') -Encoding utf8
  Write-Output $result
}finally{
   if(!$p.HasExited -and $p.Path -eq $exe){[void]$p.CloseMainWindow();if(!$p.WaitForExit(5000)){Stop-Process -Id $p.Id}}
}
} finally { Pop-Location }
