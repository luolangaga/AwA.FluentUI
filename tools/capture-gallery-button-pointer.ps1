[CmdletBinding()]
param([Parameter(Mandatory)][switch]$AllowPointer)
$ErrorActionPreference='Stop'
if(-not $IsWindows -or -not $AllowPointer){throw 'Use PowerShell 7 on Windows and pass -AllowPointer to run the guarded fixture.'}
Push-Location -LiteralPath (Split-Path -Parent $PSScriptRoot)
try {
Add-Type -AssemblyName UIAutomationClient,UIAutomationTypes
Add-Type @"
using System;
using System.Runtime.InteropServices;
public static class ButtonParityInput {
 [StructLayout(LayoutKind.Sequential)] public struct Point { public int X,Y; }
 [StructLayout(LayoutKind.Sequential)] struct Mouse { public int x,y; public uint data,flags,time; public IntPtr info; }
 [StructLayout(LayoutKind.Sequential)] struct Input { public uint type; public Mouse mouse; }
 [DllImport("user32.dll")] public static extern IntPtr GetForegroundWindow();
 [DllImport("user32.dll")] public static extern uint GetDpiForWindow(IntPtr hwnd);
 [DllImport("user32.dll")] public static extern bool SetForegroundWindow(IntPtr hwnd);
 [DllImport("user32.dll")] static extern bool GetCursorPos(out Point p);
 [DllImport("user32.dll")] static extern bool SetCursorPos(int x,int y);
 [DllImport("user32.dll")] static extern int GetSystemMetrics(int metric);
 [DllImport("user32.dll")] static extern IntPtr WindowFromPoint(Point p);
 [DllImport("user32.dll")] static extern IntPtr GetAncestor(IntPtr hwnd,uint flag);
 [DllImport("user32.dll")] static extern uint SendInput(uint count,Input[] events,int size);
 public static Point Cursor(){Point p;GetCursorPos(out p);return p;}
 public static bool At(int x,int y){var p=Cursor();return p.X==x && p.Y==y;}
 public static bool Owns(IntPtr h,int x,int y) {return GetAncestor(WindowFromPoint(new Point{X=x,Y=y}),2)==h;}
 public static bool Move(IntPtr h,int x,int y) {
  if(GetForegroundWindow()!=h || !Owns(h,x,y)) return false;
  int left=GetSystemMetrics(76),top=GetSystemMetrics(77),width=GetSystemMetrics(78),height=GetSystemMetrics(79);
  if(width<=0 || height<=0) return false;
  int ax=(int)(((x-left)*65536L+32768)/width);
  int ay=(int)(((y-top)*65536L+32768)/height);
  return SendInput(1,new[]{new Input{mouse=new Mouse{x=ax,y=ay,flags=0xE001}}},Marshal.SizeOf<Input>())==1;
 }
 public static bool Down(IntPtr h,int x,int y) {return GetForegroundWindow()==h && Owns(h,x,y) && At(x,y) && SendInput(1,new[]{new Input{mouse=new Mouse{flags=2}}},Marshal.SizeOf<Input>())==1;}
 public static bool Up() {return SendInput(1,new[]{new Input{mouse=new Mouse{flags=4}}},Marshal.SizeOf<Input>())==1;}
 public static void Restore(int expectedX,int expectedY,Point original) {if(At(expectedX,expectedY)) SetCursorPos(original.X,original.Y);}
}
"@
$exe=(Resolve-Path 'samples\AwA.FluentUI.Gallery.Desktop\bin\Release\net10.0\AwA.FluentUI.Gallery.Desktop.exe').Path
$capture=(Resolve-Path 'artifacts\parity-capture-tools\capture-gallery-window.exe').Path
$origin=[ButtonParityInput]::Cursor()
$prev=[ButtonParityInput]::GetForegroundWindow()
function CollectButton($p,$app,$v,$prop,$rx,$ry){
 $p.Refresh();$h=$p.MainWindowHandle
 if([ButtonParityInput]::GetDpiForWindow($h) -ne 192){throw "Expected the 200% DPI fixture"}
 $w=[Windows.Automation.AutomationElement]::FromHandle($h)
 $q=[Windows.Automation.PropertyCondition]::new($prop,$v)
 $b=$w.FindFirst([Windows.Automation.TreeScope]::Descendants,$q)
 if(-not $b -or $b.Current.IsOffscreen -or -not $b.Current.IsEnabled -or $b.Current.Name -ne 'Standard XAML'){throw 'Expected enabled Standard XAML fixture'}
 [void][ButtonParityInput]::SetForegroundWindow($h)
 Start-Sleep -Milliseconds 220
 if([ButtonParityInput]::GetForegroundWindow() -ne $h){throw 'Fixture could not receive pointer safely'}
 $B=$b.Current.BoundingRectangle
 if($B.Width -ne 331 -or $B.Height -ne 64){throw "Unexpected button size $B"}
 $x=[int]($B.X+($B.Width/2));$y=[int]($B.Y+$B.Height/2)
 $outside=[int]($B.X-20)
 if($rx -lt 0){$rx=[int]($B.X-$w.Current.BoundingRectangle.X-12);$ry=[int]($B.Y-$w.Current.BoundingRectangle.Y-12)}
 $moved=$false;$down=$false;$localOrigin=[ButtonParityInput]::Cursor()
 try {
  if(-not [ButtonParityInput]::Move($h,$outside,$y)){throw 'Background test point unavailable'}
  $moved=$true
  Start-Sleep -Milliseconds 350
  $out=Join-Path $pwd ("artifacts\parity-capture-tools\$app-button-pointer-motion-"+(Get-Date -Format HHmmss))
  $cap=Start-Process -WindowStyle Hidden -FilePath $capture -ArgumentList @($h.ToInt64(),$p.Id,$rx,$ry,355,88,3400,$out) -RedirectStandardError "$out.stderr.txt" -PassThru
  Start-Sleep -Milliseconds 650
  if(-not [ButtonParityInput]::At($outside,$y)){throw 'Pointer moved; leave user input untouched'}
  $q0=[Diagnostics.Stopwatch]::GetTimestamp()
  if(-not [ButtonParityInput]::Move($h,$x,$y)){throw 'Button test point unavailable'}
  $q1=[Diagnostics.Stopwatch]::GetTimestamp()
  Start-Sleep -Milliseconds 550
  $q2=[Diagnostics.Stopwatch]::GetTimestamp()
  if(-not [ButtonParityInput]::Down($h,$x,$y)){throw 'Button did not receive guarded mouse down'}
  $down=$true;$q3=[Diagnostics.Stopwatch]::GetTimestamp()
  Start-Sleep -Milliseconds 380
  $q4=[Diagnostics.Stopwatch]::GetTimestamp()
  if(-not [ButtonParityInput]::Up()){throw 'Mouse release failed'}
  $down=$false;$q5=[Diagnostics.Stopwatch]::GetTimestamp()
  Start-Sleep -Milliseconds 500
  if(-not [ButtonParityInput]::At($x,$y)){throw 'Pointer moved during capture'}
  $q6=[Diagnostics.Stopwatch]::GetTimestamp()
  if(-not [ButtonParityInput]::Move($h,$outside,$y)){throw 'Unable to leave button safely'}
  $q7=[Diagnostics.Stopwatch]::GetTimestamp()
  if(-not $cap.WaitForExit(5500) -or $cap.ExitCode -ne 0){Get-Content -LiteralPath "$out.stderr.txt";throw 'Capture failed'}
  @{clock='QPC';frequency=[Diagnostics.Stopwatch]::Frequency;hoverBefore=$q0;hoverAfter=$q1;downBefore=$q2;downAfter=$q3;upBefore=$q4;upAfter=$q5;leaveBefore=$q6;leaveAfter=$q7} | ConvertTo-Json | Set-Content -LiteralPath "$out\input.json" -Encoding utf8
  $m=Get-Content -LiteralPath "$out\capture.json" -Raw | ConvertFrom-Json
  "Path=$out frames=$($m.frames.Count) changed=$($m.changedFrames) DPI=$($m.dpi)"
 } finally {
  if($down){[void][ButtonParityInput]::Up()}
  if($moved){[ButtonParityInput]::Restore($x,$y,$localOrigin);[ButtonParityInput]::Restore($outside,$y,$localOrigin)}
 }
}
$windows=@(Get-Process WinUIGallery | Where-Object {$_.MainWindowTitle -eq 'WinUI Gallery'})
if($windows.Count -ne 1){throw 'Exactly one visible official WinUI Gallery window is required.'}
$native=$windows[0]
try {
 CollectButton $native 'winui' 'Button1' ([Windows.Automation.AutomationElement]::AutomationIdProperty) 48 594
 $candidate=Start-Process -FilePath $exe -ArgumentList '--parity-button' -PassThru
 try{
  Start-Sleep -Milliseconds 2350
  CollectButton $candidate 'awa' 'Standard XAML' ([Windows.Automation.AutomationElement]::NameProperty) -1 -1
 }finally{if(-not $candidate.HasExited){[void]$candidate.CloseMainWindow();[void]$candidate.WaitForExit(5000)}}
} finally {
 if($prev -ne [IntPtr]::Zero -and [ButtonParityInput]::GetForegroundWindow() -eq $native.MainWindowHandle){[void][ButtonParityInput]::SetForegroundWindow($prev)}
}
} finally { Pop-Location }

