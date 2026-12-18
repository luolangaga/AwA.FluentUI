[CmdletBinding()]
param([switch]$Preview51)
Push-Location (Split-Path -Parent $PSScriptRoot)
try {

$ErrorActionPreference='Stop'
$exePath=if($Preview51){'artifacts/avalonia-continuity-51/AwA.FluentUI.Avalonia.Gallery.exe'}else{'samples/AwA.FluentUI.Avalonia.Gallery/bin/Release/net10.0/AwA.FluentUI.Avalonia.Gallery.exe'}
$exe=(Resolve-Path -LiteralPath $exePath).Path
$sample=(Resolve-Path 'artifacts/media-picker-acceptance/20261218-060011-236/literal#%23.wmv').Path
$sha='E11F335F56D6DF371F10DFDBADA6BB55BBEB80324F0800096C2F4BAE439BDDFD'
if((Get-FileHash -LiteralPath $sample -Algorithm SHA256).Hash -ne $sha){throw 'Unapproved sample'}
$capture=(Resolve-Path 'artifacts/parity-capture-tools/capture-gallery-muted.exe').Path
Add-Type -AssemblyName UIAutomationClient,UIAutomationTypes
Add-Type -TypeDefinition @'
using System;
using System.Runtime.InteropServices;
public static class AvaloniaNarrowDwm {
    [StructLayout(LayoutKind.Sequential)] public struct Rect { public int Left,Top,Right,Bottom; }
    [DllImport("dwmapi.dll")] public static extern int DwmGetWindowAttribute(IntPtr hwnd,int attribute,out Rect value,int cb);
    [DllImport("user32.dll")] public static extern uint GetDpiForWindow(IntPtr hwnd);
}
'@
$title='AwA Avalonia Muted Player Acceptance'
$p=Start-Process -FilePath $exe -ArgumentList @('--accept-muted-player-narrow', ('"{0}"' -f $sample)) -WindowStyle Hidden -WorkingDirectory (Split-Path $exe) -PassThru
try{
  $w=$null
  for($i=0;$i -lt 40 -and !$w;$i++){
     Start-Sleep -Milliseconds 250;$p.Refresh()
     if($p.HasExited){throw 'Muted narrow acceptance fixture exited'}
     if($p.MainWindowHandle -ne 0 -and $p.MainWindowTitle -eq $title -and $p.Path -eq $exe){
        $w=[Windows.Automation.AutomationElement]::FromHandle($p.MainWindowHandle)
     }
  }
  if(!$w -or $w.Current.ProcessId -ne $p.Id){throw 'Ownership mismatch'}
  $all=[Windows.Automation.TreeScope]::Descendants
  $idProp=[Windows.Automation.AutomationElement]::AutomationIdProperty
  function Part([string]$id){
     $w.FindFirst($all,[Windows.Automation.AndCondition]::new([Windows.Automation.PropertyCondition]::new($idProp,$id),
       [Windows.Automation.PropertyCondition]::new([Windows.Automation.AutomationElement]::ProcessIdProperty,$p.Id)))
  }

  $play=$null
  for($i=0;$i -lt 44 -and !$play;$i++){ Start-Sleep -Milliseconds 250; $candidate=Part 'AcceptancePlayerPlay'; if($candidate -and $candidate.Current.IsEnabled){$play=$candidate} }
  if(!$play -or $play.Current.ProcessId -ne $p.Id){throw 'Approved fixture Play not available'}
  ([Windows.Automation.InvokePattern]$play.GetCurrentPattern([Windows.Automation.InvokePattern]::Pattern)).Invoke()
  $playing=$false
  for($i=0;$i -lt 40 -and !$playing;$i++){
    Start-Sleep -Milliseconds 150
    $playbackLabel=(Part 'AcceptancePlayerStatus').Current.Name
    if($playbackLabel -match '^([0-9]+\.[0-9]+)s.*muted' -and [double]$matches[1] -gt 0.05){$playing=$true}
  }
  if(!$playing){throw "The muted video did not advance: $playbackLabel"}
  $surface=Part 'AcceptancePlayerSurface'
  if(!$surface -or $surface.Current.Name -ne 'Player Surface'){throw 'Expected video surface missing'}
  $dpi=[AvaloniaNarrowDwm]::GetDpiForWindow($p.MainWindowHandle); $scale=$dpi/96.0
  $b=$surface.Current.BoundingRectangle
  if($scale -le 0 -or $b.Width/$scale -lt 130 -or $b.Width/$scale -gt 169 -or $b.Height/$scale -lt 78){throw "Wrong fitted picture: $b"}
  if([math]::Abs(($b.Width/$b.Height)-(16.0/9.0)) -gt .03){throw "Picture did not keep 16:9 fitting: $b"}
  $frame=[AvaloniaNarrowDwm+Rect]::new()
  if([AvaloniaNarrowDwm]::DwmGetWindowAttribute($p.MainWindowHandle,9,[ref]$frame,16) -ne 0){throw 'Missing DWM bounds'}
  $x=[int]($b.X-$frame.Left+($b.Width-80*$scale)/2);$y=[int]($b.Y-$frame.Top+8*$scale)
  $cw=[int](80*$scale);$ch=[int](62*$scale)
  if($x -lt 0 -or $y -lt 0 -or $x+$cw -gt $frame.Right-$frame.Left -or $y+$ch -gt $frame.Bottom-$frame.Top){throw 'Crop outside verified window'}
  $out=Join-Path (Resolve-Path 'artifacts').Path ('avalonia-narrow-muted-'+(Get-Date -Format HHmmss-fff))
  & $capture ([string]$p.MainWindowHandle) "$($p.Id)" "$x" "$y" "$cw" "$ch" 4200 $out
  if($LASTEXITCODE -ne 0){throw 'Owned frame capture failed'}
  $scroll=$null
  foreach($e in $w.FindAll($all,[Windows.Automation.Condition]::TrueCondition)){
     if($e.Current.ProcessId -eq $p.Id -and ($e.Current.Name -eq 'Media transport controls' -or $e.Current.AutomationId -eq 'PART_TransportScrollViewer' -or $e.Current.ClassName -eq 'ScrollViewer')){
        $provider=$null
        if($e.TryGetCurrentPattern([Windows.Automation.ScrollPattern]::Pattern,[ref]$provider) -and $provider.Current.VerticallyScrollable){
            if($scroll){throw 'Expected one vertically scrolling transport strip'}
            $scroll=$provider
        }
     }
  }
  if(!$scroll){throw 'Native scroll pattern for overflowing transport unavailable'}
  $scroll.SetScrollPercent(-1,100)
  Start-Sleep -Milliseconds 350
  if($scroll.Current.VerticalScrollPercent -lt 99 -or $surface.Current.BoundingRectangle -ne $b){throw 'Scrolling the controls moved the fixed video surface'}
  $status=Part 'AcceptancePlayerStatus'
  [pscustomobject]@{Dpi=$dpi;Surface=$b.ToString();NativeTransportScrollPercent=$scroll.Current.VerticalScrollPercent;Status=$status.Current.Name;Frames=$out} | ConvertTo-Json -Compress
}finally{
  if(!$p.HasExited -and $p.Path -eq $exe){[void]$p.CloseMainWindow();if(!$p.WaitForExit(5000)){Stop-Process -Id $p.Id}}
}

}finally{Pop-Location}
