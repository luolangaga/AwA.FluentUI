[CmdletBinding()]
param()
Push-Location (Split-Path -Parent $PSScriptRoot)
try {

$ErrorActionPreference='Stop'
$exe=(Resolve-Path 'samples/AwA.FluentUI.Avalonia.Gallery/bin/Release/net10.0/AwA.FluentUI.Avalonia.Gallery.exe').Path
Add-Type -AssemblyName UIAutomationClient,UIAutomationTypes
$p=Start-Process -FilePath $exe -ArgumentList '--parity-awa-pivot-email' -WorkingDirectory (Split-Path $exe) -WindowStyle Hidden -PassThru
try {
  $root=[Windows.Automation.AutomationElement]::RootElement
  $nameProp=[Windows.Automation.AutomationElement]::NameProperty
  $id=[Windows.Automation.AutomationElement]::ProcessIdProperty
  $all=[Windows.Automation.TreeScope]::Descendants
  $win=$null; $observed=''
  for($i=0; $i -lt 36 -and !$win; $i++){ Start-Sleep -Milliseconds 250; $p.Refresh(); if($p.HasExited){break}; if($p.MainWindowHandle -ne 0 -and $p.MainWindowTitle -eq 'AwA Avalonia Pivot Appearance Acceptance' -and $p.Path -eq $exe){$win=[Windows.Automation.AutomationElement]::FromHandle($p.MainWindowHandle)} }
  $p.Refresh(); if($p.HasExited){ throw ('Fixture exited before UIA: '+$p.ExitCode) }; $observed='PID='+$p.Id+' WinTitle='+$p.MainWindowTitle+' Handle='+$p.MainWindowHandle; Write-Host $observed
  if(!$win -or $p.Path -ne $exe -or $win.Current.ProcessId -ne $p.Id){throw 'Could not verify the owned Pivot fixture'}

  function Find-Tab([string]$automationId) {
    $win.FindFirst($all,[Windows.Automation.AndCondition]::new(
      [Windows.Automation.PropertyCondition]::new($id,$p.Id),
      [Windows.Automation.PropertyCondition]::new([Windows.Automation.AutomationElement]::AutomationIdProperty,$automationId)))
  }
  $allTab=Find-Tab 'AwAPivotAll'
  $unread=Find-Tab 'AwAPivotUnread'
  if(!$allTab -or !$unread){throw 'Expected both owned Pivot tabs'}
  $flagged=Find-Tab 'AwAPivotFlagged'
  if(!$flagged){throw 'Expected Flagged'}
  $next=[Windows.Automation.SelectionItemPattern]$unread.GetCurrentPattern([Windows.Automation.SelectionItemPattern]::Pattern)
  $selected=[Windows.Automation.SelectionItemPattern]$allTab.GetCurrentPattern([Windows.Automation.SelectionItemPattern]::Pattern)
  if(!$selected.Current.IsSelected -or $next.Current.IsSelected){throw 'Pivot fixture entered with the wrong selection'}
  $b=$allTab.Current.BoundingRectangle
  $u=$unread.Current.BoundingRectangle
  Add-Type -TypeDefinition @'
using System;
using System.Runtime.InteropServices;
public static class PivotReceiptRect {
 [StructLayout(LayoutKind.Sequential)] public struct Rect { public int Left,Top,Right,Bottom; }
 [DllImport("dwmapi.dll")] public static extern int DwmGetWindowAttribute(IntPtr h,int a,out Rect r,int bytes);
 [DllImport("user32.dll")] public static extern uint GetDpiForWindow(IntPtr h);
}
'@
  $frame=[PivotReceiptRect+Rect]::new()
  if([PivotReceiptRect]::DwmGetWindowAttribute($p.MainWindowHandle,9,[ref]$frame,16) -ne 0){throw 'No DWM bounds'}
  if([PivotReceiptRect]::GetDpiForWindow($p.MainWindowHandle) -ne 192){throw 'Reference requires 192 dpi'}
  $x=[int]($b.X-$frame.Left)
  $y=[int]($b.Bottom-$frame.Top-96)
  $w=[int]($u.Right-$b.X)
  if($x -lt 0 -or $y -lt 0 -or $w -lt 150 -or $w -gt 480 -or $y+104 -gt $frame.Bottom-$frame.Top){
    throw "Unexpected Pivot capture geometry $x,$y,$w"
  }
  $capture=(Resolve-Path 'artifacts/parity-capture-tools/capture-pivot-fixture.exe').Path
  $out=Join-Path (Resolve-Path 'artifacts').Path ('avalonia-pivot-email-'+(Get-Date -Format HHmmss-fff))
  $pArgs=@([string]$p.MainWindowHandle,"$($p.Id)","$x","$y","$w",'104','5000',$out)
  $receiver=Start-Process -FilePath $capture -ArgumentList $pArgs -WindowStyle Hidden -PassThru
  Start-Sleep -Milliseconds 640
  $next.Select()
  if(!$receiver.WaitForExit(8200) -or $receiver.ExitCode -ne 0){throw 'WGC failed on owned fixture'}
  if(!$next.Current.IsSelected -or $selected.Current.IsSelected){throw 'Native Pivot selection failed'}
  $pFlag=$flagged.Current.BoundingRectangle
  [pscustomobject]@{All=[string]$b;Unread=[string]$u;Flagged=[string]$pFlag;UnreadRelativeX=$u.X-$b.X;Capture=$out}|ConvertTo-Json -Compress
  $audit=@'
import json, sys
from collections import Counter
from pathlib import Path
from PIL import Image
out=Path(sys.argv[1])
frames=json.loads((out/'capture.json').read_text())['frames']
groups={}
for entry in frames:
    with Image.open(out/entry['png']) as img:
        im=img.convert('RGB')
    points=[(x,y,im.getpixel((x,y))) for y in range(78,99) for x in range(im.width)
        if (lambda c:c[2]-c[0]>58 and c[1]-c[0]>28)(im.getpixel((x,y)))]
    if not points: continue
    bounds=(min(x for x,y,c in points),min(y for x,y,c in points),
            max(x for x,y,c in points),max(y for x,y,c in points))
    groups[bounds]=Counter(c for x,y,c in points).most_common(1)[0][0]
if len(groups)!=2: raise ValueError(f'Expected two attached endpoint placements, got {groups}')
ordered=sorted(groups.items())
for (x,y,r,b),color in ordered:
    if b-y+1!=6: raise ValueError(f'Expected 6 px height, got {(x,y,r,b)}')
print(json.dumps(dict(frames=len(frames), endpoints=[dict(rect=[x,y,r-x+1,b-y+1], color=color)
 for (x,y,r,b),color in ordered], nativeSelection=True)))
'@
  $audit | py -3.14 -B - $out
  if($LASTEXITCODE -ne 0){throw 'Pivot geometry did not pass'}
}finally{
   if(!$p.HasExited -and $p.Path -eq $exe){[void]$p.CloseMainWindow();if(!$p.WaitForExit(5000)){Stop-Process -Id $p.Id}}
}
} finally { Pop-Location }
