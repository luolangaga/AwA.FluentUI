[CmdletBinding()]
param([switch]$MutedVerified, [switch]$SkipFrames, [switch]$ReservedName)

# Launch only the opt-in Gallery fixture. The video is copied from the publicly shipped reference Gallery.
$ErrorActionPreference='Stop'
$repo=Split-Path -Parent $PSScriptRoot
$out=Join-Path $repo ('artifacts/media-picker-acceptance/'+(Get-Date -Format yyyyMMdd-HHmmss-fff))
[void](New-Item -ItemType Directory -Path $out)
$app=Get-AppxPackage -Name 'Microsoft.WinUI3ControlsGallery' | Select-Object -First 1
if(-not $app){throw 'The installed Windows Microsoft Gallery was not found'}
$ref=Join-Path $app.InstallLocation 'Assets/SampleMedia/ladybug.wmv'
if(-not (Test-Path -LiteralPath $ref -PathType Leaf)){throw 'Packaged test video not available'}
if ($MutedVerified -and (Get-FileHash -LiteralPath $ref -Algorithm SHA256).Hash -ne
    'E11F335F56D6DF371F10DFDBADA6BB55BBEB80324F0800096C2F4BAE439BDDFD') {
    throw 'Mute-fixture media bytes do not match the approved public test clip.'
}
$f1=Join-Path $out $(if ($ReservedName) { 'literal#%23.wmv' } else { 'picker-sample.wmv' })
$cn=([string][char]0x6D4B+[char]0x8BD5+[char]0x89C6+[char]0x9891)+'.wmv'
if ($ReservedName) { $cn = [IO.Path]::GetFileNameWithoutExtension($cn) + '#%23.wmv' }
$f2=Join-Path $out $cn
Copy-Item -LiteralPath $ref -Destination $f1
Copy-Item -LiteralPath $ref -Destination $f2
Add-Type -AssemblyName UIAutomationClient,UIAutomationTypes
Add-Type @"
using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Text;
public static class VideoNativePicker {
 delegate bool Callback(IntPtr h,IntPtr l);
 [DllImport("user32.dll")] static extern bool EnumWindows(Callback callback,IntPtr l);
 [DllImport("user32.dll")] static extern bool EnumChildWindows(IntPtr h,Callback callback,IntPtr l);
 [DllImport("user32.dll")] static extern int GetDlgCtrlID(IntPtr h);
 [DllImport("user32.dll")] static extern IntPtr GetDlgItem(IntPtr h,int id);
 [DllImport("user32.dll",CharSet=CharSet.Unicode)] static extern IntPtr SendMessageTimeout(IntPtr h,uint msg,IntPtr w,string l,uint flags,uint timeout,out IntPtr result);
 [DllImport("user32.dll")] static extern bool PostMessage(IntPtr h,uint m,IntPtr w,IntPtr l);
 static bool Owned(IntPtr h,int pid) { uint id; GetWindowThreadProcessId(h,out id); return h!=IntPtr.Zero && id==(uint)pid; }
 static string Class(IntPtr h) { var b=new StringBuilder(256); GetClassName(h,b,256); return b.ToString(); }
 public static bool SetFileName(IntPtr dialog,int pid,string path){
  if(!Owned(dialog,pid) || Class(dialog)!="#32770") return false;
  var matches=new HashSet<IntPtr>();
  EnumChildWindows(dialog,(container,l)=>{
    if(!Owned(container,pid) || GetDlgCtrlID(container)!=1148) return true;
    if(Class(container)=="Edit") matches.Add(container);
    EnumChildWindows(container,(edit,_l)=>{ if(Owned(edit,pid) && Class(edit)=="Edit") matches.Add(edit); return true;},IntPtr.Zero);
    return true;
  },IntPtr.Zero);
  if(matches.Count!=1) return false;
  foreach(var edit in matches) {
    IntPtr result; var ok=SendMessageTimeout(edit,0x000C,IntPtr.Zero,path,2,1000,out result);
    return ok!=IntPtr.Zero && result!=IntPtr.Zero;
  }
  return false;
 }
 public static bool ActivateButton(IntPtr dialog,int pid,int id) {
  if(!Owned(dialog,pid) || Class(dialog)!="#32770" || (id!=1 && id!=2)) return false;
  var button=GetDlgItem(dialog,id);
  return Owned(button,pid) && Class(button)=="Button" && PostMessage(button,0x00F5,IntPtr.Zero,IntPtr.Zero);
 }
 [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr h);
 [DllImport("user32.dll")] static extern IntPtr GetWindow(IntPtr h,uint relation);
 [DllImport("user32.dll")] static extern IntPtr GetAncestor(IntPtr h,uint mode);
 [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr h,out uint pid);
 [DllImport("user32.dll",CharSet=CharSet.Unicode)] static extern int GetClassName(IntPtr h,StringBuilder name,int capacity);
 public static IntPtr[] Dialogs(int pid,IntPtr owner){
  var results=new List<IntPtr>();
  EnumWindows((h,l)=> {
    uint id;
    GetWindowThreadProcessId(h,out id);
    if(id != (uint)pid || !IsWindowVisible(h) || (GetWindow(h,4)!=owner && GetAncestor(h,3)!=owner)) return true;
    var c=new StringBuilder(256);
    GetClassName(h,c,256);
    if(c.ToString()=="#32770") results.Add(h);
    return true;
  },IntPtr.Zero);
  return results.ToArray();
 }
}
"@
function Wait-For([scriptblock]$probe,[string]$message,[int]$timeout=6500) {
 $clock=[Diagnostics.Stopwatch]::StartNew()
 do {
  $value=& $probe
  if($value){return $value}
  Start-Sleep -Milliseconds 105
 }while($clock.ElapsedMilliseconds -lt $timeout)
 throw $message
}
function Property([Windows.Automation.AutomationElement]$root,$prop,[string]$value) {
 $cond=[Windows.Automation.PropertyCondition]::new($prop,$value)
 return $root.FindFirst([Windows.Automation.TreeScope]::Descendants,$cond)
}
function Has-Status([string]$status) {
 return Property $root ([Windows.Automation.AutomationElement]::NameProperty) $status
}
function Open-Dialog {
 $launch=Start-Process -WindowStyle Hidden -FilePath $winapp -ArgumentList @('ui','invoke',$button,'--action','invoke','-w',"$($h.ToInt64())",'--on','local') -PassThru
 $dialog=Wait-For { [VideoNativePicker]::Dialogs($appProc.Id,$h) | Select-Object -First 1 } 'No native owned Windows file dialog appeared'
 $d=[Windows.Automation.AutomationElement]::FromHandle($dialog)
 if($d.Current.Name -ne $title -or $d.Current.ProcessId -ne $appProc.Id){throw 'Native dialog ownership/title mismatch'}
 if(-not $launch.WaitForExit(2000) -or $launch.ExitCode -ne 0){throw 'Opening the exact playback button through UIA did not complete'}
 return $d
}
function Close-Dialog([Windows.Automation.AutomationElement]$d,[string]$path) {
 $handle=[IntPtr]$d.Current.NativeWindowHandle
 if($handle -notin [VideoNativePicker]::Dialogs($appProc.Id,$h)){throw 'The dialog no longer belongs to the owned player'}
 if($path -and -not [VideoNativePicker]::SetFileName($handle,$appProc.Id,$path)){throw 'Could not set the uniquely verified native filename edit'}
 $id=if($path){1}else{2}
 if(-not [VideoNativePicker]::ActivateButton($handle,$appProc.Id,$id)){throw 'Native open/cancel button not verified'}
 [void](Wait-For { -not ([VideoNativePicker]::Dialogs($appProc.Id,$h).Count) } 'The verified Windows dialog did not close')
}
$winapp=(Get-Command winapp -ErrorAction Stop).Source
$button=[string][char]0x6253+[char]0x5F00+[char]0x6587+[char]0x4EF6
$seekLabel=[string][char]0x64AD+[char]0x653E+[char]0x8FDB+[char]0x5EA6
function Get-PlaybackPosition {
 $seek=Has-Status $seekLabel
 if(-not $seek){return $null}
 $range=$null
 if(-not $seek.TryGetCurrentPattern([Windows.Automation.RangeValuePattern]::Pattern,[ref]$range)){return $null}
 if($range.Current.Maximum -lt 1){return $null}
 return [double]$range.Current.Value
}
function Assert-Playback {
 $start=Wait-For { $pos=Get-PlaybackPosition; if($pos -gt 0.025){$pos} } 'Selected video did not advance playback' 8500
 $end=Wait-For { $pos=Get-PlaybackPosition; if($pos -gt ($start+0.15)){$pos} } 'Selected video playback did not advance over time' 4500
 return @($start,$end)
}
$title=[string][char]0x9009+[char]0x62E9+[char]0x5A92+[char]0x4F53+[char]0x6587+[char]0x4EF6
# Capture and sound are independent: skipping images must still use the muted fixture.
$galleryRelative = if ($MutedVerified) { 'artifacts/original-media-muted-build/AwA.FluentUI.Gallery.Desktop.exe' }
    else { 'samples/AwA.FluentUI.Gallery.Desktop/bin/Release/net10.0/AwA.FluentUI.Gallery.Desktop.exe' }
$fixtureSwitch = if ($MutedVerified) { '--parity-media-picker-muted' } else { '--parity-media-picker' }
$exe=(Resolve-Path (Join-Path $repo $galleryRelative)).Path
$appProc=Start-Process -WindowStyle Hidden -FilePath $exe -ArgumentList $fixtureSwitch -PassThru
Write-Host "Playback fixture PID=$($appProc.Id)"
try{
 $h=Wait-For {$appProc.Refresh();if($appProc.MainWindowTitle -eq 'AwA.FluentUI Gallery' -and $appProc.MainWindowHandle){$appProc.MainWindowHandle}} 'Playback fixture did not open'
 $root=[Windows.Automation.AutomationElement]::FromHandle($h)
 $appProc.Refresh()
 if ($root.Current.ProcessId -ne $appProc.Id -or $appProc.Path -ne $exe -or
     $appProc.MainWindowTitle -ne 'AwA.FluentUI Gallery' -or $appProc.MainWindowHandle -ne $h) {
     throw 'Playback fixture identity mismatch'
 }
 [void](Wait-For {Property $root ([Windows.Automation.AutomationElement]::NameProperty) $button} 'Playback file button did not appear')
 $dial=Open-Dialog
 Close-Dialog $dial $f1
 [void](Wait-For { Has-Status (Split-Path -Leaf $f1) } 'Selected ASCII WMV did not reach playback')
 $asciiPlayback=Assert-Playback
 if ($MutedVerified -and !$SkipFrames) {
   $sampler=(Resolve-Path (Join-Path $repo 'artifacts/parity-capture-tools/capture-teaching-fixture.exe')).Path
   $clip=Join-Path $out 'playerFrames'
   $shot=Start-Process -WindowStyle Hidden -FilePath $sampler -ArgumentList @($h.ToInt64(),$appProc.Id,710,48,220,680,4900,$clip) -RedirectStandardError "$clip.stderr.txt" -PassThru
   if (!$shot.WaitForExit(24000) -or $shot.ExitCode -ne 0) { throw 'Owned fixture frame capture did not complete' }
 }
 $dial=Open-Dialog
 Close-Dialog $dial $null
 [void](Wait-For { Has-Status (Split-Path -Leaf $f1) } 'Cancel did not preserve the selected file')
 $dial=Open-Dialog
 Close-Dialog $dial $f2
 [void](Wait-For { Has-Status $cn } 'Selected Chinese filename did not reach playback')
 $unicodePlayback=Assert-Playback
 [ordered]@{ownerPid=$appProc.Id;nativeDialogClass='#32770';nativeDialogTitle=$title;asciiWmv='PASS';asciiPlayback=$asciiPlayback;retainsSelectionOnCancel='PASS';unicodeWmv='PASS';unicodePlayback=$unicodePlayback;mutedFixture=[bool]$MutedVerified;enteredOnlyGeneratedTestPaths=$true} | ConvertTo-Json | Set-Content -LiteralPath (Join-Path $out 'results.json') -Encoding utf8
 "PASS native owned picker, selected WMV, cancel retained selection, selected Unicode WMV, and both playback positions advanced. Evidence: $out"
} finally {
 if($h){foreach($owned in [VideoNativePicker]::Dialogs($appProc.Id,$h)){
  try{$native=[Windows.Automation.AutomationElement]::FromHandle($owned);if($native.Current.Name -eq $title){Close-Dialog $native $null}}catch{}
 }}
 if(-not $appProc.HasExited){[void]$appProc.CloseMainWindow();[void]$appProc.WaitForExit(5000)}
}
