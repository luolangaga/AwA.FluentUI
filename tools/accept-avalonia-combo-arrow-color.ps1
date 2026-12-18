[CmdletBinding()]
param()
Push-Location (Split-Path -Parent $PSScriptRoot)
try {

$ErrorActionPreference='Stop'
$exe=(Resolve-Path 'samples/AwA.FluentUI.Avalonia.Gallery/bin/Release/net10.0/AwA.FluentUI.Avalonia.Gallery.exe').Path
Add-Type -AssemblyName UIAutomationClient,UIAutomationTypes
$p=Start-Process -FilePath $exe -ArgumentList '--parity-awa-combo' -WorkingDirectory (Split-Path $exe) -WindowStyle Hidden -PassThru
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
  $x=402;$y=309
  if($x+$frame.Left -lt $b.Left -or $x+60+$frame.Left -gt $b.Right -or
     $y+$frame.Top -lt $b.Top -or $y+38+$frame.Top -gt $b.Bottom){throw "Old crop not within ComboBox: $b"}
  $capture=(Resolve-Path 'artifacts/parity-capture-tools/capture-awa-acceptance.exe').Path
  $out=Join-Path (Resolve-Path 'artifacts').Path ('avalonia-combo-43-rest-'+(Get-Date -Format HHmmss-fff))
  & $capture ([string]$p.MainWindowHandle) "$($p.Id)" $x $y 60 38 400 $out
  if($LASTEXITCODE -ne 0){throw 'Owned capture failed'}
  & py -3.14 -B tools/compare-gallery-pixels.py artifacts/parity-capture-tools/avalonia-awa-combo-green-022902/0.png (Join-Path $out '0.png') --reference-region 344 117 60 38 --measure-only
  if($LASTEXITCODE -ne 0){throw 'Comparison failed'}
  & py -3.14 -B tools/compare-gallery-pixels.py artifacts/parity-capture-tools/awa-combo-chevron-181740/0.png (Join-Path $out '0.png') --reference-region 345 172 60 38 --measure-only
  if($LASTEXITCODE -ne 0){throw 'Comparison failed'}
  $audit=@'
import sys, json
from pathlib import Path
from PIL import Image
out=Path(sys.argv[1])
a=Image.open(out/'0.png').convert('RGB')
r=Image.open(Path('artifacts/awa-combo-queue-rest-064552-200/0.png')).convert('RGB')
old=Image.open(Path('artifacts/avalonia-combo-42-rest-064810-761/0.png')).convert('RGB')
def summarize(im):
    bg=im.getpixel((0,0))[0]
    mask={ (x,y): im.getpixel((x,y))[0] for y in range(38) for x in range(60)
           if bg-im.getpixel((x,y))[0]>15 }
    return bg, mask
bg,p=summarize(a)
want,q=summarize(r)
old_bg,prior=summarize(old)
if bg!=old_bg or p.keys()!=q.keys() or p.keys()!=prior.keys():
    raise ValueError('Color change affected the background or the shape coverage')
def error(mask):
    return sum(abs(mask[k]-q[k]) for k in q)/len(q)
if not min(prior.values())+35<=min(p.values())<=min(q.values()) or error(p)>8:
    raise ValueError('Default arrow foreground did not become neutral')
print(json.dumps(dict(path=str(out),pixels=len(p),background=bg,oldSolid=min(prior.values()),newSolid=min(p.values()),referenceSolid=min(q.values()),oldMeanError=error(prior),newMeanError=error(p))))

'@
  $audit | py -3.14 -B - $out
  if($LASTEXITCODE -ne 0){throw 'Arrow foreground verification failed'}
}finally{
   if(!$p.HasExited -and $p.Path -eq $exe){[void]$p.CloseMainWindow();if(!$p.WaitForExit(5000)){Stop-Process -Id $p.Id}}
}
} finally { Pop-Location }
