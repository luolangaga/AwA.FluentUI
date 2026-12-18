[CmdletBinding()]
param(
 [Parameter(Mandatory)][switch]$AllowSpaceKey,
 [ValidateRange(0,4095)][int]$NativeCropX=60,
 [ValidateRange(0,4095)][int]$NativeCropY=590,
 [ValidateRange(0,300)][int]$HoldMs=0
)
$ErrorActionPreference='Stop'
if(-not $AllowSpaceKey){throw 'Explicitly pass -AllowSpaceKey to send Space only to each confirmed Gallery toggle.'}
if(-not $IsWindows){throw 'Run in PowerShell 7 on Windows.'}
$RepoRoot=(Resolve-Path -LiteralPath (Split-Path -Parent $PSScriptRoot)).Path
Push-Location -LiteralPath $RepoRoot
try {
Add-Type -AssemblyName UIAutomationClient,UIAutomationTypes
Add-Type @"
using System;
using System.Runtime.InteropServices;
public static class GalleryInput {
 [StructLayout(LayoutKind.Sequential)] struct Mouse { public int x,y; public uint data,flags,time; public IntPtr info; }
 [StructLayout(LayoutKind.Sequential)] struct Key { public ushort vk,scan; public uint flags,time; public IntPtr info; }
 [StructLayout(LayoutKind.Explicit)] struct InputUnion { [FieldOffset(0)] public Mouse mouse; [FieldOffset(0)] public Key key; }
 [StructLayout(LayoutKind.Sequential)] struct Input { public uint type; public InputUnion value; }
 [DllImport("user32.dll")] public static extern IntPtr GetForegroundWindow();
 [DllImport("user32.dll")] public static extern uint GetDpiForWindow(IntPtr hwnd);
 [DllImport("user32.dll")] public static extern bool SetForegroundWindow(IntPtr hwnd);
 [DllImport("user32.dll",SetLastError=true)] static extern uint SendInput(uint n, Input[] events, int size);
 public static uint SpacePhase(IntPtr target, bool release) {
   if (!release && GetForegroundWindow()!=target) return 0;
   var ev=new Input[]{new Input{type=1,value=new InputUnion{key=new Key{vk=0x20,flags=release?2u:0u}}}};
   return SendInput(1,ev,Marshal.SizeOf<Input>());
 }
 public static uint Space(IntPtr target) {
   if (GetForegroundWindow()!=target) return 0;
   var ev=new Input[]{new Input{type=1,value=new InputUnion{key=new Key{vk=0x20}}},
                       new Input{type=1,value=new InputUnion{key=new Key{vk=0x20,flags=2}}}};
   return SendInput(2,ev,Marshal.SizeOf<Input>());
 }
}
"@
$initial=[GalleryInput]::GetForegroundWindow()
$exe=(Resolve-Path 'samples\AwA.FluentUI.Gallery.Desktop\bin\Release\net10.0\AwA.FluentUI.Gallery.Desktop.exe').Path
$capture=(Resolve-Path 'artifacts\parity-capture-tools\capture-gallery-window.exe').Path
function DispatchSpace($h,$toggle,$expectedWhileHeld) {
 if($HoldMs -eq 0){
  $before=[Diagnostics.Stopwatch]::GetTimestamp()
  if([GalleryInput]::Space($h) -ne 2){throw 'Did not send paired Space events'}
  return @{before=$before;after=[Diagnostics.Stopwatch]::GetTimestamp()}
 }
 $down=[Diagnostics.Stopwatch]::GetTimestamp()
 if([GalleryInput]::SpacePhase($h,$false) -ne 1){throw 'Did not send Space down'}
 $afterDown=[Diagnostics.Stopwatch]::GetTimestamp()
 try {
  Start-Sleep -Milliseconds $HoldMs
  $during=$toggle.Current.ToggleState
  $foreground=[GalleryInput]::GetForegroundWindow()
 } finally {
  $up=[Diagnostics.Stopwatch]::GetTimestamp()
  $sent=[GalleryInput]::SpacePhase($h,$true)
  $afterUp=[Diagnostics.Stopwatch]::GetTimestamp()
 }
 if($sent -ne 1 -or $foreground -ne $h){throw 'Focus changed during the Space hold or the release failed'}
 return @{before=$up;after=$afterUp;downBefore=$down;downAfter=$afterDown;
          retained=($during -eq $expectedWhileHeld);duringState=$during.ToString()}
}
function Collect($p,$app,$x,$y,$name) {
 $p.Refresh();$h=$p.MainWindowHandle;if(-not $h){throw 'Window missing'}
 if([GalleryInput]::GetDpiForWindow($h) -ne 192){throw 'Expected a Gallery test window at 200% DPI'}
 $w=[Windows.Automation.AutomationElement]::FromHandle($h)
 $q=[Windows.Automation.PropertyCondition]::new([Windows.Automation.AutomationElement]::NameProperty,$name)
 $e=$w.FindFirst([Windows.Automation.TreeScope]::Descendants,$q)
 if(-not $e -or $e.Current.IsOffscreen){throw "Missing visible $name in $app"}
 $t=$e.GetCurrentPattern([Windows.Automation.TogglePattern]::Pattern)
 if($t.Current.ToggleState -ne [Windows.Automation.ToggleState]::Off){throw "$app initial state must be off"}
 [void][GalleryInput]::SetForegroundWindow($h)
 $e.SetFocus()
 Start-Sleep -Milliseconds 400
 if(-not [Windows.Automation.Automation]::Compare($e,[Windows.Automation.AutomationElement]::FocusedElement) -or [GalleryInput]::GetForegroundWindow() -ne $h){throw "No keyboard focus on $app ToggleSwitch"}
 $out=Join-Path $pwd ("artifacts\parity-capture-tools\$app-toggle-space-"+(Get-Date -Format HHmmss))
 $cap=Start-Process -WindowStyle Hidden -FilePath $capture -ArgumentList @($h.ToInt64(),$p.Id,$x,$y,80,40,3400,$out) -RedirectStandardError "$out.stderr.txt" -PassThru
 Start-Sleep -Milliseconds 650
 $f=[Diagnostics.Stopwatch]::Frequency
 $open=DispatchSpace $h $t ([Windows.Automation.ToggleState]::Off)
 Start-Sleep -Milliseconds 900
 if($t.Current.ToggleState -ne [Windows.Automation.ToggleState]::On){throw "$app did not switch on"}
 if(-not [Windows.Automation.Automation]::Compare($e,[Windows.Automation.AutomationElement]::FocusedElement)){throw 'Focus changed before closing'}
 $close=DispatchSpace $h $t ([Windows.Automation.ToggleState]::On)
 if(-not $cap.WaitForExit(6000) -or $cap.ExitCode -ne 0){Get-Content -LiteralPath "$out.stderr.txt";throw 'Capture failed'}
 if($t.Current.ToggleState -ne [Windows.Automation.ToggleState]::Off){throw "$app did not switch off"}
 @{clock='QPC';frequency=$f;input='SendInput Space keydown and keyup';requestedHoldMs=$HoldMs;
    openBefore=$open.before;openAfter=$open.after;closeBefore=$close.before;closeAfter=$close.after;
    openDownBefore=$open.downBefore;openDownAfter=$open.downAfter;closeDownBefore=$close.downBefore;closeDownAfter=$close.downAfter;
    openWhileHeld=$open.duringState;closeWhileHeld=$close.duringState;
    openRetainedWhileHeld=$open.retained;closeRetainedWhileHeld=$close.retained} |
  ConvertTo-Json | Set-Content -LiteralPath "$out\input.json" -Encoding utf8
 $m=Get-Content -LiteralPath "$out\capture.json" -Raw | ConvertFrom-Json
 [pscustomobject]@{Path=$out;Frames=$m.frames.Count;Changed=$m.changedFrames;Dpi=$m.dpi} | Format-List
}
$windows=@(Get-Process WinUIGallery | Where-Object { $_.MainWindowTitle -eq 'WinUI Gallery' })
if($windows.Count -ne 1){throw 'Exactly one visible official WinUI Gallery window is required.'}
$p=$windows[0]
try{
 Collect $p 'winui' $NativeCropX $NativeCropY 'simple ToggleSwitch'
 $candidate=Start-Process -FilePath $exe -ArgumentList '--parity-toggle-off' -PassThru
 try {
  Start-Sleep -Milliseconds 2450
  Collect $candidate 'awa' 96 116 'Off'
 } finally {
  if(-not $candidate.HasExited){[void]$candidate.CloseMainWindow();[void]$candidate.WaitForExit(5000)}
 }
}finally{
 if($initial -ne [IntPtr]::Zero -and [GalleryInput]::GetForegroundWindow() -eq $p.MainWindowHandle){[void][GalleryInput]::SetForegroundWindow($initial)}
}
} finally { Pop-Location }

