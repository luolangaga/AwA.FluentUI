
param()
$ErrorActionPreference='Stop'
Add-Type -AssemblyName UIAutomationClient,UIAutomationTypes
Add-Type @"
using System;
using System.Runtime.InteropServices;
public static class AwaFixtureWindows {
 [DllImport("user32.dll")] public static extern uint GetWindowThreadProcessId(IntPtr h,out uint pid);
 [DllImport("user32.dll")] public static extern bool IsIconic(IntPtr h);
 [DllImport("user32.dll")] public static extern bool IsWindowVisible(IntPtr h);
 [DllImport("user32.dll")] public static extern bool ShowWindowAsync(IntPtr h,int n);
}
"@
$repo=(Resolve-Path (Join-Path $PSScriptRoot '..')).Path
$exe=(Resolve-Path (Join-Path $repo 'samples\AwA.FluentUI.Avalonia.Gallery\bin\Release\net10.0\AwA.FluentUI.Avalonia.Gallery.exe')).Path
$sample=(Resolve-Path (Join-Path $repo 'artifacts\media-picker-acceptance\20261217-203556-600\picker-sample.wmv')).Path
$cap=(Resolve-Path (Join-Path $repo 'artifacts\parity-capture-tools\capture-gallery-muted.exe')).Path
$approved='E11F335F56D6DF371F10DFDBADA6BB55BBEB80324F0800096C2F4BAE439BDDFD'
if((Get-FileHash -LiteralPath $sample -Algorithm SHA256).Hash -ne $approved){throw 'Fixture hash does not match the approved project test clip'}
$title='AwA Avalonia Muted Player Acceptance'
$before=Get-Date
$p=Start-Process -WindowStyle Hidden -FilePath $exe -ArgumentList @('--accept-muted-player',('"{0}"' -f $sample)) -PassThru
try {
 $h=[IntPtr]::Zero
 for($i=0;$i -lt 100;$i++){
   Start-Sleep -Milliseconds 85
   $p.Refresh()
   if($p.HasExited){throw "Muted acceptance app exited before creating a window ($($p.ExitCode))"}
   if($p.MainWindowTitle -eq $title -and $p.MainWindowHandle){$h=$p.MainWindowHandle;break}
 }
 [uint32]$actual=0
 if($h -eq [IntPtr]::Zero -or [AwaFixtureWindows]::GetWindowThreadProcessId($h,[ref]$actual) -eq 0 -or $actual -ne $p.Id -or $p.StartTime -lt $before.AddSeconds(-2) -or -not [string]::Equals($p.Path,$exe,[StringComparison]::OrdinalIgnoreCase)){throw 'Cannot prove the freshly started fixture owns this exact window'}
 if([AwaFixtureWindows]::IsIconic($h)){
   [void][AwaFixtureWindows]::ShowWindowAsync($h,4)
   Start-Sleep -Milliseconds 500
 }
 if([AwaFixtureWindows]::IsIconic($h) -or -not [AwaFixtureWindows]::IsWindowVisible($h)){throw 'The exact fixture window was not visible; no input was sent'}
 $w=[Windows.Automation.AutomationElement]::FromHandle($h)
 if($w.Current.ProcessId -ne $p.Id -or $w.Current.Name -ne $title){throw 'Automation scope did not match the fixture'}
 function ById([string]$id) {
   $q=[Windows.Automation.PropertyCondition]::new([Windows.Automation.AutomationElement]::AutomationIdProperty,$id)
   $w.FindFirst([Windows.Automation.TreeScope]::Descendants,$q)
 }
 function FindStatus([string]$match) {
   $set=$w.FindAll([Windows.Automation.TreeScope]::Descendants,[Windows.Automation.PropertyCondition]::new([Windows.Automation.AutomationElement]::ControlTypeProperty,[Windows.Automation.ControlType]::Text))
   $set|Where-Object {$_.Current.ProcessId -eq $p.Id -and $_.Current.Name -match $match}|Select-Object -First 1
 }
 function InvokeOwned($control,[string]$name) {
   if(-not $control -or $control.Current.Name -ne $name -or $control.Current.ProcessId -ne $p.Id -or -not $control.Current.IsEnabled -or $control.Current.IsOffscreen -or $control.Current.ControlType -ne [Windows.Automation.ControlType]::Button){throw "Unverified fixture control: $name"}
   $control.GetCurrentPattern([Windows.Automation.InvokePattern]::Pattern).Invoke()
 }
 for($i=0;$i -lt 90 -and -not (FindStatus '(^Ready\. Press Play.*muted video|^0[.,]00s .*A/V engine, muted$)');$i++){Start-Sleep -Milliseconds 95}
 if(-not (FindStatus '(^Ready\. Press Play.*muted video|^0[.,]00s .*A/V engine, muted$)')){$observed=@($w.FindAll([Windows.Automation.TreeScope]::Descendants,[Windows.Automation.Condition]::TrueCondition) | Where-Object {$_.Current.ProcessId -eq $p.Id -and $_.Current.Name} | ForEach-Object {"$($_.Current.ControlType.ProgrammaticName):$($_.Current.Name)"})
throw ('No muted-engine ready status before playback. Fixture controls: '+($observed -join '; '))}
 $surface=ById AcceptancePlayerSurface
 $play=ById AcceptancePlayerPlay
 $pause=ById AcceptancePlayerPause
 $seek=ById AcceptancePlayerSkipToFour
 if(-not $surface -or $surface.Current.Name -ne 'Player Surface' -or $surface.Current.ProcessId -ne $p.Id){throw 'Exact media surface not exposed'}
 $sb=$surface.Current.BoundingRectangle;$wb=$w.Current.BoundingRectangle
 $x=[int]($sb.X-$wb.X+$sb.Width/2-90)
 $y=[int]($sb.Y-$wb.Y+$sb.Height*0.12)
 $cols=180;$rows=[int]($sb.Height*0.72)
 if($x -lt 16 -or $y -lt 16 -or $rows -lt 230 -or $x+$cols -gt $wb.Width-16 -or $y+$rows -gt $wb.Height-16){throw "Invalid test window ROI $x,$y,$cols,$rows"}
 $out=Join-Path $repo ('artifacts\avalonia-media-acceptance\'+(Get-Date -Format yyyyMMdd-HHmmss-fff))
 if(Test-Path -LiteralPath $out){throw 'Output collision'}
 [void][IO.Directory]::CreateDirectory([IO.Path]::GetDirectoryName($out))
 $rec=Start-Process -WindowStyle Hidden -FilePath $cap -ArgumentList @($h.ToInt64(),$p.Id,$x,$y,$cols,$rows,4900,$out) -RedirectStandardError "$out.stderr.txt" -PassThru
 Start-Sleep -Milliseconds 980
 $a=[Diagnostics.Stopwatch]::GetTimestamp();InvokeOwned $play 'Play';$a2=[Diagnostics.Stopwatch]::GetTimestamp()
 Start-Sleep -Milliseconds 790
 $playing=FindStatus '^(?!0[.,]00s)[0-9.,]+s .*A/V engine, muted$'
 if(-not $playing){throw 'No visual frame with the muted A/V engine running'}
 $b=[Diagnostics.Stopwatch]::GetTimestamp();InvokeOwned $pause 'Pause';$b2=[Diagnostics.Stopwatch]::GetTimestamp()
 Start-Sleep -Milliseconds 270
 $paused=(FindStatus '^[0-9.,]+s .*A/V engine, muted$').Current.Name
 Start-Sleep -Milliseconds 510
 $pausedAgain=(FindStatus '^[0-9.,]+s .*A/V engine, muted$').Current.Name
 if(-not $paused -or $paused -ne $pausedAgain){throw 'Player status changed during the settled pause'}
 $c=[Diagnostics.Stopwatch]::GetTimestamp();InvokeOwned $seek 'Skip to 4 seconds';InvokeOwned $play 'Play';$c2=[Diagnostics.Stopwatch]::GetTimestamp()
 for($i=0;$i -lt 20;$i++){
   $after=FindStatus '^[4-9][.,][0-9]+s .*A/V engine, muted$'
   if($after){break}
   Start-Sleep -Milliseconds 75
 }
 if(-not $after){throw 'No frame-confirmed 4s seek after resuming'}
 $resumedFrame=$after.Current.Name
 if(-not $rec.WaitForExit(6800) -or $rec.ExitCode -ne 0){throw 'Fixture WGC did not finish successfully'}
 $capture=Get-Content -LiteralPath "$out\capture.json" -Raw | ConvertFrom-Json
 if($capture.pid -ne $p.Id -or $capture.frames.Count -lt 6 -or $capture.changedFrames -lt 5){throw 'Insufficient independently captured frame evidence'}
 @{frequency=[Diagnostics.Stopwatch]::Frequency;pid=$p.Id;play=$a;playAfter=$a2;pause=$b;pauseAfter=$b2;resumeSeek=$c;resumeSeekAfter=$c2;paused=$paused;resumed=$resumedFrame;surface=$sb.ToString();window=$wb.ToString();mutedFixture=$true} | ConvertTo-Json | Set-Content -LiteralPath "$out\input.json" -Encoding utf8
 "Path=$out Frames=$($capture.frames.Count) Changed=$($capture.changedFrames) Paused=$paused Resumed=$resumedFrame"
} finally {
 if(-not $p.HasExited){
   [void]$p.CloseMainWindow()
   [void]$p.WaitForExit(3400)
 }
}
