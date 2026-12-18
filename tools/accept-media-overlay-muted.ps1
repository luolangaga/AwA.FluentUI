[CmdletBinding()]
param([switch]$Baseline)
$ErrorActionPreference='Stop'
Push-Location (Split-Path -Parent $PSScriptRoot)
try {
    $rel=if($Baseline){'artifacts/media-overlay-before/AwA.FluentUI.Gallery.Desktop.exe'}else{'artifacts/media-overlay-candidate/AwA.FluentUI.Gallery.Desktop.exe'}
    $exe=(Resolve-Path -LiteralPath $rel).Path
    $capture=(Resolve-Path -LiteralPath 'artifacts/parity-capture-tools/capture-gallery-window.exe').Path
    $pkg=Get-AppxPackage -Name Microsoft.WinUI3ControlsGallery | Select-Object -First 1
    $clip=(Resolve-Path -LiteralPath (Join-Path $pkg.InstallLocation 'Assets/SampleMedia/ladybug.wmv')).Path
    if((Get-FileHash -LiteralPath $clip -Algorithm SHA256).Hash -cne 'E11F335F56D6DF371F10DFDBADA6BB55BBEB80324F0800096C2F4BAE439BDDFD'){throw 'Unapproved media fixture.'}
    Add-Type -AssemblyName UIAutomationClient,UIAutomationTypes
    Add-Type -TypeDefinition @"
using System;
using System.Runtime.InteropServices;
public static class MediaOverlayOwnedRect {
 [StructLayout(LayoutKind.Sequential)] public struct Rect { public int L,T,R,B; }
 [DllImport("dwmapi.dll")] public static extern int DwmGetWindowAttribute(IntPtr h,int a,out Rect r,int size);
 [DllImport("user32.dll")] public static extern uint GetDpiForWindow(IntPtr h);
}
"@
    $p=Start-Process -FilePath $exe -WorkingDirectory (Split-Path -Parent $exe) -ArgumentList @('--parity-player-overlay-muted',('"{0}"' -f $clip)) -WindowStyle Hidden -PassThru
    try {
        $w=$null
        for($i=0;$i -lt 55 -and !$w;$i++){
            Start-Sleep -Milliseconds 150;$p.Refresh()
            if($p.HasExited){throw "Owned muted player exited ($($p.ExitCode))."}
            if($p.MainWindowTitle -ceq 'AwA.FluentUI Gallery' -and $p.MainWindowHandle -ne 0 -and $p.Path -ieq $exe){
                $w=[Windows.Automation.AutomationElement]::FromHandle($p.MainWindowHandle)
            }
        }
        if(!$w -or $w.Current.ProcessId -ne $p.Id){throw 'Muting and window ownership could not be verified.'}
        $scope=[Windows.Automation.TreeScope]::Descendants
        $owner=[Windows.Automation.PropertyCondition]::new([Windows.Automation.AutomationElement]::ProcessIdProperty,$p.Id)
        $nameProperty=[Windows.Automation.AutomationElement]::NameProperty
        $group=$w.FindFirst($scope,[Windows.Automation.AndCondition]::new($owner,
            [Windows.Automation.PropertyCondition]::new($nameProperty,'Overlay muted playback diagnostic')))
        if(!$group){throw 'Owned overlay section was not found.'}
        $geometry=$null
        for($i=0;$i -lt 34 -and !$geometry;$i++){
            Start-Sleep -Milliseconds 130
            $geometry=$group.FindAll($scope,$owner) | ForEach-Object {$_.Current.Name} |
                Where-Object {$_ -like 'Media geometry player*'} | Select-Object -First 1
        }
        $pattern='^Media geometry player ([\d.]+) ([\d.]+); video (-?[\d.]+) (-?[\d.]+) ([\d.]+) ([\d.]+); transport (-?[\d.]+) (-?[\d.]+) ([\d.]+) ([\d.]+)$'
        if($geometry -notmatch $pattern){throw "No inspectable layout geometry: $geometry."}
        $pw=[double]$Matches[1]; $ph=[double]$Matches[2];$vy=[double]$Matches[4];$vh=[double]$Matches[6];$ty=[double]$Matches[8];$th=[double]$Matches[10]
        $overlap=[Math]::Max(0,[Math]::Min($vy+$vh,$ty+$th)-[Math]::Max($vy,$ty))
        if($Baseline){
            [ordered]@{geometry=$geometry;overlapDip=$overlap;baseline=$true}|ConvertTo-Json -Compress
            if($overlap -gt 1 -or $vh -gt $ph-50){throw 'Expected old docked transport baseline.'}
            return
        }
        if([Math]::Abs($ph-$vh) -gt 1 -or $vy -ne 0 -or $overlap -lt $th-1 -or $th -lt 36){throw "Control layer does not cover the full-height video: $geometry"}
        $r=$group.Current.BoundingRectangle
        $dpi=[MediaOverlayOwnedRect]::GetDpiForWindow($p.MainWindowHandle)
        if($dpi -le 0){throw 'Window DPI unavailable.'}
        $scale=$dpi/96.0
        $frame=[MediaOverlayOwnedRect+Rect]::new()
        if([MediaOverlayOwnedRect]::DwmGetWindowAttribute($p.MainWindowHandle,9,[ref]$frame,16) -ne 0){throw 'Owned DWM bounds unavailable.'}
        $x=[int]($r.Left-$frame.L + $pw*.69*$scale)
        $y=[int]($r.Top-$frame.T + ($ty + $th*.37)*$scale)
        $cw=[int](105*$scale); $ch=[int]([Math]::Min(26,$th*.3)*$scale)
        if($x -lt 0 -or $y -lt 0 -or $x+$cw -gt $frame.R-$frame.L -or $y+$ch -gt $frame.B-$frame.T){throw 'Invalid overlay crop.'}
        $out=Join-Path (Resolve-Path 'artifacts').Path ('awa-muted-overlay-'+(Get-Date -Format HHmmss-fff))
        & $capture ([string]$p.MainWindowHandle) "$($p.Id)" $x $y $cw $ch 3800 $out
        if($LASTEXITCODE -ne 0){throw 'Owned video crop did not complete.'}
        $py=@"
import json,sys
from pathlib import Path
from PIL import Image
p=Path(sys.argv[1])
m=json.loads((p/'capture.json').read_text())
signals=[]
for f in m['frames']:
  with Image.open(p/f['png']) as img:
    im=img.convert('RGB')
    # Sparse RGB samples away from the buttons; require natural color variation, not just gray elapsed text.
    sample=[im.getpixel((x,y)) for x in range(4,im.width-4,7) for y in range(4,im.height-4,5)]
    signals.append(tuple((r//3,g//3,b//3) for r,g,b in sample if max(r,g,b)-min(r,g,b)>=6))
colored=sum(bool(s) for s in signals)
unique=len(set(s for s in signals if len(s)>=8))
print(json.dumps(dict(frames=len(signals),colored=colored,uniqueVideoSamples=unique,crop=m['crop'],artifact=str(p))))
if len(signals)<10 or colored<10 or unique<8:
  raise ValueError('No sustained moving color behind overlaid control chrome')
"@
        $py | py -3.14 -B - $out
        if($LASTEXITCODE -ne 0){throw 'No visually confirmed composited playback beneath the controls.'}
        [ordered]@{geometry=$geometry;overlapDip=$overlap;dpi=$dpi;permanentlyMuted=$true}|ConvertTo-Json -Compress
    }finally{
        $p.Refresh()
        if(!$p.HasExited -and $p.Path -ieq $exe){[void]$p.CloseMainWindow();if(!$p.WaitForExit(4500)){Stop-Process -Id $p.Id -ErrorAction SilentlyContinue}}
        $p.Dispose()
    }
}
finally {Pop-Location}

