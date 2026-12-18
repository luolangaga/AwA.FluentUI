[CmdletBinding()]
param([switch]$Dark)
Push-Location (Split-Path -Parent $PSScriptRoot)
try {

$ErrorActionPreference='Stop'
$exe=(Resolve-Path 'artifacts/combo-arrow-motion-live/AwA.FluentUI.Gallery.Desktop.exe').Path
Add-Type -AssemblyName UIAutomationClient,UIAutomationTypes
$fixtureArgs=@('--parity-combo-chevron-queue','--software')
if($Dark){$fixtureArgs+='--parity-dark'}
$p=Start-Process -FilePath $exe -ArgumentList $fixtureArgs -WorkingDirectory (Split-Path $exe) -WindowStyle Hidden -PassThru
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
  $x=[int]($b.Left-$frame.Left-10);$y=[int]($b.Top-$frame.Top-10)
  if($x -lt 0 -or $y -lt 0 -or $b.Height -ne 64 -or $b.Width -ne 400){throw 'Expected 200x32 DIP ComboBox fixture'}
  $capture=(Resolve-Path 'artifacts/parity-capture-tools/capture-gallery-window.exe').Path
  $prefix=(Join-Path (Resolve-Path 'artifacts').Path ('awa-combo-focus-'+(Get-Date -Format HHmmss-fff)))
  function Invoke-Fixture([string]$label){
    $e=$win.FindFirst($all,[Windows.Automation.AndCondition]::new(
      [Windows.Automation.PropertyCondition]::new($id,$p.Id),
      [Windows.Automation.PropertyCondition]::new($nameProp,$label)))
    if(!$e){throw "Missing owned button $label"}
    ([Windows.Automation.InvokePattern]$e.GetCurrentPattern([Windows.Automation.InvokePattern]::Pattern)).Invoke()
    Start-Sleep -Milliseconds 280
  }
  function Sample([string]$slot){
    & $capture ([string]$p.MainWindowHandle) "$($p.Id)" $x $y 80 84 450 "$prefix-$slot"
    if($LASTEXITCODE -ne 0){throw "Focus crop failed: $slot"}
  }
  Invoke-Fixture 'Keyboard focus'
  Sample 'keyboard'
  Invoke-Fixture 'Pointer focus'
  Sample 'pointer'
  $analyzer=@'
from pathlib import Path
from PIL import Image
import json, sys
prefix=sys.argv[1]
dark=sys.argv[2]=='Dark'
blue=(76,194,255) if dark else (0,103,192)
face=(45,45,45) if dark else (251,251,251)
surround=(32,32,32) if dark else (243,243,243)
def at(mode):
    im=Image.open(Path(prefix+'-'+mode)/'0.png').convert('RGB')
    count=sum(p==blue for p in im.get_flattened_data())
    return count,im.getpixel((65,8)),im.getpixel((65,4))
k=at('keyboard'); p=at('pointer')
if not (k[0]>=160 and p[0]==0 and k[1]==face and p[1]==surround and k[2]!=k[1] and p[2]==p[1]):
    raise ValueError((k,p))
print(json.dumps({'prefix':prefix,'keyboard':k,'pointer':p}))
'@
  $variant=if($Dark){"Dark"}else{"Light"}
  $analyzer | py -3.14 -B - $prefix $variant
  if($LASTEXITCODE -ne 0){throw 'Win32 scoped focus paint check failed'}
}finally{
   if(!$p.HasExited -and $p.Path -eq $exe){[void]$p.CloseMainWindow();if(!$p.WaitForExit(5000)){Stop-Process -Id $p.Id}}
}
} finally { Pop-Location }
