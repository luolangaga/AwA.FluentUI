[CmdletBinding()]
param(
    [string]$Executable,
    [switch]$PlanOnly,
    [switch]$IncludeShellInput,
    [switch]$OpenSystemMenuWithoutGlobalShortcut,
    [ValidateRange(0,120)][int]$WaitForUserActivationSeconds = 0,
    [string[]]$Only
)

$ErrorActionPreference = 'Stop'
$PSNativeCommandUseErrorActionPreference = $false
$plans = @('Caption maximize / restore', 'Title double click', 'Title drag', 'Drag out of maximized',
    'Caption minimize and taskbar restore', 'Resize left / top / right / bottom',
    'Resize all four corners', 'System menu Move / Size', 'Keyboard Snap left / right',
    'Drag Snap to screen edge', 'Snap Layouts by maximize hover and Win+Z',
    'Min-size and content review', 'Monitor and DPI coverage', 'Caption close', 'Alt+F4 close')
if ($PlanOnly) { $plans; return }
$manualSnapCase = 'Snap Layouts hover: choose first left zone'
$manualSnapActivation = $WaitForUserActivationSeconds -gt 0
if ($manualSnapActivation -and
    (-not $IncludeShellInput -or $Only.Count -ne 1 -or $Only[0] -ne $manualSnapCase)) {
    throw "-WaitForUserActivationSeconds requires -IncludeShellInput and -Only '$manualSnapCase'."
}
if (-not $Executable) {
    $Executable = Join-Path $PSScriptRoot '../samples/AwA.FluentUI.Gallery.Desktop/bin/Release/net10.0/AwA.FluentUI.Gallery.Desktop.exe'
}
$exe = (Resolve-Path -LiteralPath $Executable).Path
if ((Split-Path -Leaf $exe) -ne 'AwA.FluentUI.Gallery.Desktop.exe') { throw 'Only the Gallery test binary is allowed.' }
$winapp = (Get-Command winapp -ErrorAction Stop).Source
Add-Type -AssemblyName UIAutomationClient, UIAutomationTypes, System.Windows.Forms
Add-Type @"
using System;
using System.Runtime.InteropServices;
public static class AwAFrameProbe {
  [StructLayout(LayoutKind.Sequential)] public struct Rect { public int L,T,R,B; }
  [StructLayout(LayoutKind.Sequential)] public struct Pt { public int X,Y; }
  [StructLayout(LayoutKind.Sequential)] public struct GuiInfo { public int Size; public uint Flags; public IntPtr Active, Focus, Capture, MenuOwner, MoveSize, Caret; public Rect CaretRect; }
  [DllImport("user32.dll")] public static extern bool GetGUIThreadInfo(uint thread,ref GuiInfo info);
  [DllImport("user32.dll")] public static extern IntPtr GetSystemMenu(IntPtr h,bool reset);
  [DllImport("user32.dll")] public static extern uint GetMenuState(IntPtr menu,uint command,uint flags);
  [DllImport("user32.dll")] public static extern bool GetWindowRect(IntPtr h,out Rect r);
  [DllImport("user32.dll")] public static extern IntPtr SendMessageTimeout(IntPtr h,uint message,IntPtr w,IntPtr l,uint flags,uint timeout,out IntPtr result);
  [DllImport("user32.dll")] public static extern bool GetClientRect(IntPtr h,out Rect r);
  [DllImport("user32.dll")] public static extern bool ClientToScreen(IntPtr h,ref Pt p);
  [DllImport("user32.dll")] public static extern bool IsZoomed(IntPtr h);
  [DllImport("user32.dll")] public static extern bool IsIconic(IntPtr h);
  [DllImport("user32.dll")] public static extern bool IsWindow(IntPtr h);
  [DllImport("user32.dll")] public static extern bool ShowWindow(IntPtr h,int cmd);
  [DllImport("user32.dll")] public static extern bool SetForegroundWindow(IntPtr h);
  [DllImport("user32.dll")] public static extern IntPtr GetForegroundWindow();
  [DllImport("user32.dll")] public static extern bool PostMessage(IntPtr h,uint msg,IntPtr w,IntPtr l);
  [DllImport("user32.dll", CharSet = CharSet.Unicode)] public static extern IntPtr FindWindow(string windowClass,string windowName);
  [DllImport("user32.dll", CharSet = CharSet.Unicode)] public static extern bool SetWindowText(IntPtr h,string caption);
  [DllImport("user32.dll")] public static extern IntPtr WindowFromPoint(Pt point);
  [DllImport("user32.dll")] public static extern IntPtr GetAncestor(IntPtr h,uint mode);
  [DllImport("user32.dll")] public static extern uint GetWindowThreadProcessId(IntPtr h,out uint pid);
  [DllImport("user32.dll")] public static extern bool GetCursorPos(out Pt p);
  [DllImport("user32.dll")] public static extern bool SetCursorPos(int x,int y);
  [DllImport("user32.dll", CharSet = CharSet.Unicode)] public static extern int GetClassName(IntPtr h,System.Text.StringBuilder name,int capacity);
  [DllImport("user32.dll")] public static extern void mouse_event(uint flags,uint x,uint y,uint data,IntPtr extra);
  [DllImport("user32.dll")] public static extern bool SetWindowPos(IntPtr h,IntPtr after,int x,int y,int w,int height,uint flags);
  [DllImport("user32.dll")] public static extern uint GetDpiForWindow(IntPtr h);
  [DllImport("user32.dll")] public static extern IntPtr SetThreadDpiAwarenessContext(IntPtr value);
  [DllImport("dwmapi.dll")] public static extern int DwmGetWindowAttribute(IntPtr h,int key,out Rect r,int size);
}
"@
$oldDpi = [AwAFrameProbe]::SetThreadDpiAwarenessContext([IntPtr](-4))
$stamp = Get-Date -Format 'yyyyMMdd-HHmmss-fff'
$artifact = Join-Path (Split-Path -Parent $PSScriptRoot) "artifacts/window-acceptance/$stamp"
if (Test-Path -LiteralPath $artifact) { throw "Choose a fresh artifact path" }
[void](New-Item -ItemType Directory -Path $artifact)
$results = [Collections.Generic.List[object]]::new()
$initialMouse = [AwAFrameProbe+Pt]::new()
[void][AwAFrameProbe]::GetCursorPos([ref]$initialMouse)
$script:lastMouse = $null
$script:p = $null
$script:h = [IntPtr]::Zero
$script:baseline = $null
$script:work = $null
$script:dpi = 0

function Assert([bool]$Condition, [string]$Message) { if (-not $Condition) { throw $Message } }
function Wait-Until([scriptblock]$Condition, [string]$Message, [int]$Milliseconds = 2300) {
    $clock = [Diagnostics.Stopwatch]::StartNew()
    do {
        if (& $Condition) { return }
        Start-Sleep -Milliseconds 45
    } while ($clock.ElapsedMilliseconds -lt $Milliseconds)
    throw $Message
}
function Check-Window {
    $script:p.Refresh()
    Assert (-not $p.HasExited -and [AwAFrameProbe]::IsWindow($h)) 'Owned test window is gone.'
    [uint32]$windowPid = 0
    [void][AwAFrameProbe]::GetWindowThreadProcessId($h, [ref]$windowPid)
    Assert ($windowPid -eq $p.Id -and $p.MainWindowHandle -eq $h) 'Window identity no longer matches the launched process.'
    Assert ([IO.Path]::GetFullPath($p.Path) -eq $exe) 'Unexpected executable.'
}
function Check-Foreground {
    Check-Window
    Assert ([AwAFrameProbe]::GetForegroundWindow() -eq $h) 'BLOCKED: the test window is not foreground; no OS-wide input was sent.'
}
function Rect {
    Check-Window
    $r = [AwAFrameProbe+Rect]::new()
    Assert ([AwAFrameProbe]::GetWindowRect($h, [ref]$r)) 'Unable to measure window.'
    return $r
}
function VisibleRect {
    Check-Window
    $r = [AwAFrameProbe+Rect]::new()
    if ([AwAFrameProbe]::DwmGetWindowAttribute($h, 9, [ref]$r, 16) -eq 0) { return $r }
    return Rect
}
function PhysicalClient {
    Check-Window
    $r = [AwAFrameProbe+Rect]::new()
    $pt = [AwAFrameProbe+Pt]::new()
    Assert ([AwAFrameProbe]::GetClientRect($h, [ref]$r) -and [AwAFrameProbe]::ClientToScreen($h, [ref]$pt)) 'Cannot measure client.'
    return @{ L = $pt.X; T = $pt.Y; R = $pt.X + $r.R; B = $pt.Y + $r.B }
}
function MousePosition {
    $pt = [AwAFrameProbe+Pt]::new()
    [void][AwAFrameProbe]::GetCursorPos([ref]$pt)
    return $pt
}
function OwnedPoint([int]$X,[int]$Y) {
    Check-Foreground
    $pt = [AwAFrameProbe+Pt]::new()
    $pt.X=$X; $pt.Y=$Y
    return ([AwAFrameProbe]::GetAncestor([AwAFrameProbe]::WindowFromPoint($pt), 2) -eq $h)
}
function UI([string[]]$Arguments, [switch]$RequireForeground) {
    if ($RequireForeground) { Check-Foreground } else { Check-Window }
    $hwnd = $h.ToInt64().ToString([Globalization.CultureInfo]::InvariantCulture)
    $o = & $winapp ui @Arguments -w $hwnd --on local
    if ($LASTEXITCODE -ne 0) { throw "winapp ui $($Arguments[0]) exited $LASTEXITCODE. $($o | Select-Object -First 2)" }
    return $o
}
function Keys([string]$Sequence) {
    if (-not $IncludeShellInput) { throw 'BLOCKED: run with -IncludeShellInput to test real Windows keyboard shortcuts.' }
    UI @('send-keys',$Sequence,'--via','send-input','--allow-system-keys') -RequireForeground | Out-Null
}
function Token([string]$Role) {
    $names = switch ($Role) {
        'min' { @('Minimize',([string][char]0x6700+[char]0x5C0F+[char]0x5316)) }
        'max' { @('Maximize',([string][char]0x6700+[char]0x5927+[char]0x5316)) }
        'restore' { @('Restore',([string][char]0x8FD8+[char]0x539F)) }
        'close' { @('Close',([string][char]0x5173+[char]0x95ED)) }
    }
    $root = [Windows.Automation.AutomationElement]::FromHandle($h)
    $client = PhysicalClient
    $stripTop = [Math]::Round(54 * $dpi/96)
    foreach ($name in $names) {
        $q = [Windows.Automation.PropertyCondition]::new([Windows.Automation.AutomationElement]::NameProperty,$name)
        foreach ($el in $root.FindAll([Windows.Automation.TreeScope]::Descendants,$q)) {
            $c=$el.Current
            if ($c.ControlType -ne [Windows.Automation.ControlType]::Button -or $c.IsOffscreen -or -not $c.IsEnabled) { continue }
            $r=$c.BoundingRectangle
            if ($r.Y -ge $client.T-4 -and $r.Bottom -le $client.T+$stripTop -and $r.Right -le $client.R+5 -and $r.X -ge $client.R-[Math]::Round(165*$dpi/96)) {
                return @{ name=$name; x=[int]($r.X+$r.Width/2); y=[int]($r.Y+$r.Height/2) }
            }
        }
    }
    throw "Caption button not discoverable: $Role"
}
function Caption([string]$Role, [switch]$Hover) {
    $b = Token $Role
    Assert (OwnedPoint $b.x $b.y) 'BLOCKED: caption point is covered.'
    if ($Hover) { UI @('hover',$b.name,'--dwell-time','1100') -RequireForeground | Out-Null }
    else { UI @('click',$b.name) -RequireForeground | Out-Null }
    $script:lastMouse = MousePosition
}
function Save([string]$Name) {
    $file = Join-Path $artifact ($Name+'.png')
    UI @('screenshot','--output',$file) | Out-Null
    Assert ((Test-Path -LiteralPath $file -PathType Leaf) -and (Get-Item -LiteralPath $file).Length -gt 0) 'Evidence screenshot missing.'
    return $file
}
function Save-SnapOverlay([string]$Name) {
    $file = Join-Path $artifact ($Name+'.png')
    UI @('screenshot','--capture-screen','--output',$file) | Out-Null
    Assert ((Test-Path -LiteralPath $file -PathType Leaf) -and (Get-Item -LiteralPath $file).Length -gt 0) 'Overlay screenshot missing.'
    return $file
}
function Reset-OwnedWindow {
    Check-Window
    [void][AwAFrameProbe]::ShowWindow($h,9)
    Assert ([AwAFrameProbe]::SetWindowPos($h,[IntPtr]::Zero,$baseline.L,$baseline.T,($baseline.R-$baseline.L),($baseline.B-$baseline.T),0x14)) 'Cannot reset owned test window.'
    [void][AwAFrameProbe]::SetForegroundWindow($h)
    Start-Sleep -Milliseconds 200
}
function DragPoint([int]$X,[int]$Y,[int]$DX,[int]$DY,[int]$Dwell=120) {
    Assert (OwnedPoint $X $Y) "BLOCKED: drag start is not on the verified window ($X,$Y)."
    UI @('drag',"$X,$Y","$($X+$DX),$($Y+$DY)",'--hold-ms','140','--dwell-ms',"$Dwell") -RequireForeground | Out-Null
    $script:lastMouse = MousePosition
}
function Run-Case([string]$Name,[scriptblock]$Case) {
    if ($Only -and -not @($Only | Where-Object { $Name -like $_ }).Count) { return }
    try {
        $detail = @(& $Case)
        $results.Add([ordered]@{case=$Name;status='PASS';details=$detail})
        Write-Host "PASS $Name"
    } catch {
        $message=$_.Exception.Message
        $status=if ($message.StartsWith('BLOCKED:')) {'BLOCKED'} else {'FAIL'}
        $results.Add([ordered]@{case=$Name;status=$status;details=$message})
        Write-Host "$status $Name $message"
    }
}
function Measure-SnapHalf([ValidateSet('left','right')][string]$Side) {
    Check-Window
    $actual = [AwAFrameProbe+Rect]::new()
    if ([AwAFrameProbe]::DwmGetWindowAttribute($h, 9, [ref]$actual, 16) -ne 0) {
        throw 'BLOCKED: DWM visible bounds unavailable; cannot verify exact Snap geometry.'
    }
    $mid = $work.Left + [int][Math]::Floor($work.Width / 2.0)
    $left = if ($Side -eq 'left') { $work.Left } else { $mid }
    $right = if ($Side -eq 'left') { $mid } else { $work.Right }
    $tolerance = [Math]::Max(6, [int][Math]::Ceiling(8 * $dpi / 96.0))
    [ordered]@{
        side = $Side
        actualLTRB = @($actual.L,$actual.T,$actual.R,$actual.B)
        expectedLTRB = @($left,$work.Top,$right,$work.Bottom)
        tolerancePx = $tolerance
        matches = (-not [AwAFrameProbe]::IsIconic($h) -and -not [AwAFrameProbe]::IsZoomed($h) -and
            [Math]::Abs($actual.L - $left) -le $tolerance -and
            [Math]::Abs($actual.R - $right) -le $tolerance -and
            [Math]::Abs($actual.T - $work.Top) -le $tolerance -and
            [Math]::Abs($actual.B - $work.Bottom) -le $tolerance)
    }
}
function SnapBounds([string]$Side) {
    return (Measure-SnapHalf $Side).matches
}
function Wait-SnapHalf([string]$Side, [string]$Name, [int]$Timeout = 3800) {
    $last = $null
    try {
        Wait-Until { SnapBounds $Side } "Expected the exact $Side half-screen Snap zone." $Timeout
    } finally {
        $last = Measure-SnapHalf $Side
        $last | ConvertTo-Json -Depth 3 | Set-Content -LiteralPath (Join-Path $artifact ($Name + '-geometry.json')) -Encoding utf8
    }
    # Check the sampled rectangle used for the saved report too.
    Assert $last.matches "Snap geometry changed before evidence collection: actual $($last.actualLTRB -join ','), expected $($last.expectedLTRB -join ',')."
    "Verified $Side half: $($last.actualLTRB -join ',') (expected $($last.expectedLTRB -join ','), tolerance $($last.tolerancePx) px)"
}
function HitRoot([int]$X,[int]$Y) {
    $pt=[AwAFrameProbe+Pt]::new(); $pt.X=$X;$pt.Y=$Y
    return [AwAFrameProbe]::GetAncestor([AwAFrameProbe]::WindowFromPoint($pt),2)
}
function Find-SnapLayout {
    $desktop=[Windows.Automation.AutomationElement]::RootElement
    foreach($name in @('Snap Layouts','Snap layouts',([string][char]0x8D34+[char]0x9760+[char]0x5E03+[char]0x5C40),'SnapAssistFlyout','SnapLayoutPicker')){
        foreach($prop in @([Windows.Automation.AutomationElement]::NameProperty,[Windows.Automation.AutomationElement]::AutomationIdProperty)){
            $q=[Windows.Automation.PropertyCondition]::new($prop,$name)
            foreach($node in $desktop.FindAll([Windows.Automation.TreeScope]::Descendants,$q)){
                $v=$node.Current
                if($v.IsOffscreen -or $v.BoundingRectangle.IsEmpty){continue}
                $shell=Get-Process -Id $v.ProcessId -ErrorAction SilentlyContinue
                if($shell -and $shell.ProcessName -in @('explorer','ShellExperienceHost','StartMenuExperienceHost')){return $name}
            }
        }
    }
    return $null
}
# Use the existing nonce-based per-process fixture AppUserModelID for the
# isolated taskbar or manual Snap case. The nonce also gives a unique caption.
# No shell settings or pins are modified.
$taskbarCase = 'Taskbar restores the isolated minimized window'
$taskbarNonce = if ($manualSnapActivation -or
    ($IncludeShellInput -and $Only.Count -eq 1 -and $Only[0] -ne '*' -and $taskbarCase -like $Only[0])) {
    [Guid]::NewGuid().ToString('N').Substring(0,16)
} else { $null }
$taskbarIdentity = if ($taskbarNonce) { "AwA.FluentUI.Acceptance.$taskbarNonce" } else { $null }
$taskbarCaption = if ($taskbarNonce) { "AwA Gallery Taskbar Test $taskbarNonce" } else { $null }
function Launch-Fixture {
    $script:p = if($manualSnapActivation) {
        # User activates this test-only window via its unique taskbar entry.
        Start-Process -FilePath $exe -ArgumentList "--acceptance-taskbar=$taskbarNonce" -WindowStyle Minimized -PassThru
    } elseif($taskbarNonce) {
        Start-Process -FilePath $exe -ArgumentList "--acceptance-taskbar=$taskbarNonce" -PassThru
    } else {
        Start-Process -FilePath $exe -PassThru
    }
    Wait-Until { $p.Refresh(); -not $p.HasExited -and $p.MainWindowHandle -ne [IntPtr]::Zero } 'Could not launch test Gallery.' 5000
    $script:h=$p.MainWindowHandle
    Check-Window
    $expectedTitle=if($taskbarCaption){$taskbarCaption}else{'AwA.FluentUI Gallery'}
    Assert ($p.MainWindowTitle -eq $expectedTitle) 'Unexpected window title.'
    $script:dpi=[AwAFrameProbe]::GetDpiForWindow($h)
    Assert ($dpi -ge 96) 'Cannot determine monitor DPI.'
}
try {
    Launch-Fixture
    if ($manualSnapActivation) {
        # No explicit activation, focus requests, positioning or pointer/keyboard input
        # until the user puts the unique fixture in the foreground. An app that
        # ignored minimized startup must not count as a manual activation.
        if ([AwAFrameProbe]::GetForegroundWindow() -eq $h -and -not [AwAFrameProbe]::IsIconic($h)) {
            throw 'BLOCKED: the fixture was already active at launch; manual activation was not observed and no pointer input was sent.'
        }
        Write-Host "Activate '$taskbarCaption' from its taskbar entry (PID $($p.Id)); waiting up to $WaitForUserActivationSeconds seconds."
        Wait-Until {
            Check-Window
            $p.MainWindowTitle -eq $taskbarCaption -and -not [AwAFrameProbe]::IsIconic($h) -and
                [AwAFrameProbe]::GetForegroundWindow() -eq $h
        } 'BLOCKED: timed out waiting for manual Snap fixture activation; no pointer input was sent.' ($WaitForUserActivationSeconds * 1000)
        Check-Foreground
    }
    $script:work = [Windows.Forms.Screen]::FromHandle($h).WorkingArea
    $script:dpi = [AwAFrameProbe]::GetDpiForWindow($h)
    if (-not $manualSnapActivation) { [void][AwAFrameProbe]::ShowWindow($h,9) }
    elseif ([AwAFrameProbe]::IsZoomed($h)) {
        throw 'BLOCKED: manually activated fixture is maximized; no pointer input was sent.'
    }
    $bw=[int]($work.Width*.64); $bh=[int]($work.Height*.62)
    if ($bw -lt 640 -or $bh -lt 440) { throw 'BLOCKED: monitor work area too small for the guarded edge tests.' }
    Assert ([AwAFrameProbe]::SetWindowPos($h,[IntPtr]::Zero,($work.Left+[int]($work.Width*.18)),($work.Top+[int]($work.Height*.16)),$bw,$bh,0x14)) 'Cannot center test window.'
    Start-Sleep -Milliseconds 230
    $script:baseline=Rect

    Run-Case 'Caption maximize / restore' {
        Reset-OwnedWindow
        Caption max
        Wait-Until { [AwAFrameProbe]::IsZoomed($h) } 'Maximize click did not maximize.'
        Save '01-maximized'
        Caption restore
        Wait-Until { -not [AwAFrameProbe]::IsZoomed($h) } 'Restore click did not restore.'
        $r=Rect
        Assert (([Math]::Abs($r.L-$baseline.L)+[Math]::Abs($r.T-$baseline.T)+[Math]::Abs($r.R-$baseline.R)+[Math]::Abs($r.B-$baseline.B)) -le 12) 'Restore lost window bounds.'
        Save '02-restored'
    }

    Run-Case 'Caption minimize / restore (OS restore, taskbar separately)' {
        Reset-OwnedWindow
        Caption min
        Wait-Until { [AwAFrameProbe]::IsIconic($h) } 'Minimize click did not minimize.'
        [void][AwAFrameProbe]::ShowWindow($h,9)
        Wait-Until { -not [AwAFrameProbe]::IsIconic($h) } 'Restore failed.'
    }

    Run-Case 'Title double-click maximize then restore' {
        Reset-OwnedWindow
        function DoubleClickTitle {
            $tree=[Windows.Automation.AutomationElement]::FromHandle($h)
            $client=PhysicalClient
            $query=[Windows.Automation.PropertyCondition]::new([Windows.Automation.AutomationElement]::NameProperty,'AwA.FluentUI Gallery')
            $label=$tree.FindAll([Windows.Automation.TreeScope]::Descendants,$query) | Where-Object {
                $b=$_.Current.BoundingRectangle
                -not $_.Current.IsOffscreen -and -not $b.IsEmpty -and $b.Y -ge $client.T -and $b.Bottom -le $client.T+[int](52*$dpi/96)
            } | Select-Object -First 1
            if(-not $label){throw 'BLOCKED: cannot identify a unique custom title-text hit target.'}
            $r=$label.Current.BoundingRectangle
            $x=[int]($r.X+$r.Width/2);$y=[int]($r.Y+$r.Height/2)
            Assert (OwnedPoint $x $y) 'BLOCKED: the title is covered.'
            [void][AwAFrameProbe]::SetCursorPos($x,$y)
            Start-Sleep -Milliseconds 70
            for($i=0;$i -lt 2;$i++){
                Assert (OwnedPoint $x $y) 'BLOCKED: title no longer belongs to the test window.'
                [AwAFrameProbe]::mouse_event(2,0,0,0,[IntPtr]::Zero)
                [AwAFrameProbe]::mouse_event(4,0,0,0,[IntPtr]::Zero)
                Start-Sleep -Milliseconds 85
            }
            $script:lastMouse=MousePosition
        }
        DoubleClickTitle
        Wait-Until { [AwAFrameProbe]::IsZoomed($h) } 'Double click did not maximize.'
        Start-Sleep -Milliseconds 300
        DoubleClickTitle
        Wait-Until { -not [AwAFrameProbe]::IsZoomed($h) } 'Second double click did not restore.'
    }

    Run-Case 'Drag a restored title bar' {
        Reset-OwnedWindow
        $client=PhysicalClient; $a=Rect
        DragPoint ($client.L+[int](112*$dpi/96)) ($client.T+[int](18*$dpi/96)) 92 54
        $b=Rect
        Assert ($b.L-$a.L -gt 50 -and $b.T-$a.T -gt 24 -and [Math]::Abs(($b.R-$b.L)-($a.R-$a.L)) -le 4) 'Title drag did not move the window as a unit.'
    }

    Run-Case 'Drag a maximized title bar to restore' {
        Reset-OwnedWindow
        Caption max
        Wait-Until { [AwAFrameProbe]::IsZoomed($h) } 'Initial maximize failed.'
        $client=PhysicalClient
        DragPoint ($client.L+[int](112*$dpi/96)) ($client.T+[int](18*$dpi/96)) 170 150
        Assert (-not [AwAFrameProbe]::IsZoomed($h) -and -not [AwAFrameProbe]::IsIconic($h)) 'Dragging out of maximized did not restore.'
    }

    $edges=@(
        @{n='left'; sx=-1; sy=0}, @{n='right'; sx=1; sy=0},
        @{n='top'; sx=0; sy=-1}, @{n='bottom'; sx=0; sy=1},
        @{n='top-left'; sx=-1; sy=-1}, @{n='top-right'; sx=1; sy=-1},
        @{n='bottom-left'; sx=-1; sy=1}, @{n='bottom-right'; sx=1; sy=1}
    )
    foreach($edge in $edges) {
        Run-Case "Resize $($edge.n)" {
            Reset-OwnedWindow
            $v=PhysicalClient; $before=Rect; $inset=[Math]::Max(2,[int]($dpi/48))
            $x=switch($edge.sx){-1{$v.L+$inset} 1{$v.R-$inset-1} default{[int](($v.L+$v.R)/2)}}
            $y=switch($edge.sy){-1{$v.T+$inset} 1{$v.B-$inset-1} default{[int](($v.T+$v.B)/2)}}
            $packed=[IntPtr](([long]($y -band 0xffff) -shl 16) -bor [long]($x -band 0xffff))
            $hit=[IntPtr]::Zero
            [void][AwAFrameProbe]::SendMessageTimeout($h,0x0084,[IntPtr]::Zero,$packed,2,1000,[ref]$hit)
            $name='resize-'+$edge.n+'.json'
            $detail=[ordered]@{hit=$hit.ToInt64();point=@($x,$y);before=@($before.L,$before.T,$before.R,$before.B);ownedPoint=(OwnedPoint $x $y)}
            $detail|ConvertTo-Json|Set-Content -LiteralPath (Join-Path $artifact $name) -Encoding utf8
            DragPoint $x $y ($edge.sx*64) ($edge.sy*52)
            $after=Rect
            $detail.after=@($after.L,$after.T,$after.R,$after.B)
            $detail.ownsForegroundAfterDrag=[AwAFrameProbe]::GetForegroundWindow() -eq $h
            $detail|ConvertTo-Json|Set-Content -LiteralPath (Join-Path $artifact $name) -Encoding utf8
            if($edge.sx -lt 0){Assert ($before.L-$after.L -gt 23 -and [Math]::Abs($after.R-$before.R) -le 8) 'Left edge failed or opposite edge moved.'}
            if($edge.sx -gt 0){Assert ($after.R-$before.R -gt 23 -and [Math]::Abs($after.L-$before.L) -le 8) 'Right edge failed or opposite edge moved.'}
            if($edge.sx -eq 0){Assert ([Math]::Abs(($after.R-$after.L)-($before.R-$before.L)) -le 8) 'Unexpected horizontal resize.'}
            if($edge.sy -lt 0){Assert ($before.T-$after.T -gt 20 -and [Math]::Abs($after.B-$before.B) -le 8) 'Top edge failed or opposite edge moved.'}
            if($edge.sy -gt 0){Assert ($after.B-$before.B -gt 20 -and [Math]::Abs($after.T-$before.T) -le 8) 'Bottom edge failed or opposite edge moved.'}
            if($edge.sy -eq 0){Assert ([Math]::Abs(($after.B-$after.T)-($before.B-$before.T)) -le 8) 'Unexpected vertical resize.'}
            if($edge.n -eq 'bottom-right'){Save '03-corner-resized'}
        }
    }

    Run-Case 'Drag to left edge offers actual Snap placement' {
        Reset-OwnedWindow
        $client=PhysicalClient
        $startX=$client.L+[int](112*$dpi/96);$startY=$client.T+[int](18*$dpi/96)
        $dropX=$work.Left+1;$dropY=[int](($work.Top+$work.Bottom)/2)
        DragPoint $startX $startY ($dropX-$startX) ($dropY-$startY) 500
        Wait-SnapHalf left '04-snap-edge'
        Save '04-snap-edge'
    }

    foreach($side in @('left','right')) {
        Run-Case "Win+$side places the real Snap zone" {
            Reset-OwnedWindow
            Keys "win+$side"
            Wait-SnapHalf $side "05-snap-$side" 3500
            Save "05-snap-$side"
        }
    }

    Run-Case 'Maximize hover shows Windows Snap Layouts' {
        Reset-OwnedWindow
        Caption max -Hover
        Save-SnapOverlay "08-snap-hover"
        $snap=Find-SnapLayout
        if(-not $snap){throw 'BLOCKED: Shell Snap overlay was not identified by UIA; no false visual pass.'}
        $snap
        if($IncludeShellInput -and [AwAFrameProbe]::GetForegroundWindow() -eq $h){Keys 'esc'}
    }

    Run-Case $manualSnapCase {
        if(-not $IncludeShellInput){throw 'BLOCKED: no opt-in to real shell input.'}
        if (-not $manualSnapActivation) {
            Reset-OwnedWindow
            $button=Token max
            if([AwAFrameProbe]::GetForegroundWindow() -ne $h) {
                # Only request standard accessibility focus on the verified fixture.
                # Never bypass foreground restrictions or synthesize input to activate it.
                try { UI @('focus',$button.name) | Out-Null } catch { throw 'BLOCKED: Windows did not grant the test fixture focus; no pointer input was sent.' }
            }
        }
        Check-Foreground
        $button=Token max
        $scale=$dpi/96
        # Upper-left tile in the first two-column layout. Verify that the
        # point goes from our window to the newly opened shell flyout.
        $x=$button.x-[int](80*$scale); $y=$button.y+[int](52*$scale)
        Assert (OwnedPoint $x $y) 'BLOCKED: intended overlay point did not start on the test window.'
        # Move straight to the verified HTMAXBUTTON without opening another
        # UI workflow. Poll the shell's hit-test window instead of assuming
        # a fixed dwell always leaves the popup open.
        Assert (OwnedPoint $button.x $button.y) 'BLOCKED: maximize button was covered before hover.'
        $packed=[IntPtr](([long]($button.y -band 0xffff) -shl 16) -bor [long]($button.x -band 0xffff))
        $nativeHit=[IntPtr]::Zero
        [void][AwAFrameProbe]::SendMessageTimeout($h,0x0084,[IntPtr]::Zero,$packed,2,500,[ref]$nativeHit)
        Assert ($nativeHit.ToInt64() -eq 9) 'BLOCKED: this point is not the owned HTMAXBUTTON region.'
        Assert ([AwAFrameProbe]::SetCursorPos($button.x,$button.y)) 'BLOCKED: could not hover the verified maximize button.'
        $script:lastMouse=[pscustomobject]@{X=$button.x;Y=$button.y}
        $deadline=[Diagnostics.Stopwatch]::StartNew()
        $candidate=[IntPtr]::Zero
        while($deadline.ElapsedMilliseconds -lt 1750){
            $pointer=MousePosition
            Assert ($pointer.X -eq $button.x -and $pointer.Y -eq $button.y) 'BLOCKED: pointer moved before Snap opened.'
            $next=HitRoot $x $y
            Assert ([AwAFrameProbe]::GetForegroundWindow() -in @($h,$next)) 'BLOCKED: unrelated foreground during hover.'
            if($next -ne [IntPtr]::Zero -and $next -ne $h){$candidate=$next;break}
            Start-Sleep -Milliseconds 25
        }
        Assert ($candidate -ne [IntPtr]::Zero) 'BLOCKED: no distinct shell flyout at the verified zone point.'
        [uint32]$shellPid=0
        [void][AwAFrameProbe]::GetWindowThreadProcessId($candidate,[ref]$shellPid)
        $shell=Get-Process -Id $shellPid -ErrorAction SilentlyContinue
        $sb=[Text.StringBuilder]::new(256);[void][AwAFrameProbe]::GetClassName($candidate,$sb,256)
        $shellClass=$sb.ToString()
        $rect=[AwAFrameProbe+Rect]::new();[void][AwAFrameProbe]::GetWindowRect($candidate,[ref]$rect)
        $overlayInfo = "Snap point $x,$y; shell=$($shell.ProcessName) class=$shellClass rect=$($rect.L),$($rect.T),$($rect.R),$($rect.B)"
        Write-Host $overlayInfo
        $overlayInfo
        [ordered]@{ popupHwnd=$candidate.ToInt64(); ownerPid=$shellPid; kind=$shellClass; x=$x; y=$y
            bounds=@($rect.L,$rect.T,$rect.R,$rect.B) } |
            ConvertTo-Json | Set-Content -LiteralPath (Join-Path $artifact '10-snap-shell-identity.json') -Encoding utf8
        Assert ($shell -and $shell.ProcessName -in @('explorer','ShellExperienceHost','StartMenuExperienceHost')) 'BLOCKED: overlay process is not an approved Windows shell.'
        Assert ($shellClass -match 'Snap|Xaml.*Island|^Xaml_WindowedPopupClass$|DesktopWindowXamlSource|Windows.UI.Core.CoreWindow' -and
            $rect.L -le $x -and $rect.R -gt $x -and $rect.T -le $y -and $rect.B -gt $y -and
            $rect.R-$rect.L -gt (120*$scale) -and $rect.R-$rect.L -lt (1000*$scale) -and
            $rect.B-$rect.T -gt (80*$scale) -and $rect.B-$rect.T -lt (720*$scale) -and
            [Math]::Abs($rect.T-$button.y) -lt (100*$scale) -and $rect.L -lt $button.x -and $rect.R -gt $button.x) "BLOCKED: unidentified or unanchored shell window; did not click. $overlayInfo"
        Check-Window
        Assert ([AwAFrameProbe]::GetForegroundWindow() -in @($h,$candidate)) 'BLOCKED: an unrelated window is foreground.'
        Assert ((HitRoot $x $y) -eq $candidate) 'BLOCKED: Snap flyout changed; did not click.'
        $pointer=MousePosition
        Assert ($pointer.X -eq $script:lastMouse.X -and $pointer.Y -eq $script:lastMouse.Y -and
            [Math]::Abs($pointer.X-$button.x) -lt (24*$scale) -and [Math]::Abs($pointer.Y-$button.y) -lt (20*$scale)) 'BLOCKED: pointer moved after hovering; no click was sent.'
        Assert ([AwAFrameProbe]::SetCursorPos($x,$y)) 'BLOCKED: could not position the pointer on the Snap overlay.'
        $script:lastMouse=[pscustomobject]@{X=$x;Y=$y}
        Start-Sleep -Milliseconds 90
        $pointer=MousePosition
        Assert ($pointer.X -eq $x -and $pointer.Y -eq $y -and (HitRoot $x $y) -eq $candidate -and
            [AwAFrameProbe]::GetForegroundWindow() -in @($h,$candidate)) 'BLOCKED: Snap flyout or pointer changed before selection.'
        [AwAFrameProbe]::mouse_event(2,0,0,0,[IntPtr]::Zero)
        [AwAFrameProbe]::mouse_event(4,0,0,0,[IntPtr]::Zero)
        $script:lastMouse=MousePosition
        Wait-SnapHalf left '11-snap-first-left-after'
        Save '11-snap-first-left-after'
    }

    Run-Case 'Win+Z Snap chooser and keyboard zone selection' {
        Reset-OwnedWindow
        $button=Token max
        Keys 'win+z'
        Start-Sleep -Milliseconds 710
        function Confirm-KeyboardOverlay {
            Check-Window
            $candidate=[AwAFrameProbe]::GetForegroundWindow()
            if($candidate -eq $h -or $candidate -eq [IntPtr]::Zero){throw 'BLOCKED: no distinct Windows keyboard Snap overlay is foreground.'}
            [uint32]$id=0;[void][AwAFrameProbe]::GetWindowThreadProcessId($candidate,[ref]$id)
            $shell=Get-Process -Id $id -ErrorAction SilentlyContinue
            $class=[Text.StringBuilder]::new(256);[void][AwAFrameProbe]::GetClassName($candidate,$class,256)
            $r=[AwAFrameProbe+Rect]::new();[void][AwAFrameProbe]::GetWindowRect($candidate,[ref]$r)
            $shellClass=$class.ToString()
            $metadata=[ordered]@{process=$shell.ProcessName;class=$shellClass;rect=@($r.L,$r.T,$r.R,$r.B);maxButton=@($button.x,$button.y);snapNodes=@()}
            if($shell -and $shell.ProcessName -eq 'explorer' -and $shellClass -in @('Xaml_WindowedPopupClass','XamlExplorerHostIslandWindow')){
                try {
                    $root=[Windows.Automation.AutomationElement]::FromHandle($candidate)
                    $nodes=$root.FindAll([Windows.Automation.TreeScope]::Descendants,[Windows.Automation.Condition]::TrueCondition)
                    $metadata.snapNodes=@(foreach($node in ($nodes | Select-Object -First 40)){
                        $v=$node.Current
                        if(-not $v.IsOffscreen -and -not $v.BoundingRectangle.IsEmpty){
                            [ordered]@{id=$v.AutomationId;name=$v.Name;type=$v.ControlType.ProgrammaticName;bounds=$v.BoundingRectangle.ToString()}
                        }
                    })
                } catch { $metadata.probeError=$_.Exception.Message }
            }
            $metadata | ConvertTo-Json -Depth 5 | Set-Content -LiteralPath (Join-Path $artifact '09-snap-WinZ-metadata.json') -Encoding utf8
            # Win+Z creates a keyboard-focused Explorer island on newer builds.
            # The pointer flyout can instead use the XAML windowed-popup class.
            # Allow neither unless it is the bounded overlay anchored to this caption.
            $scale=$dpi/96.0
            Assert ($shell -and $shell.ProcessName -eq 'explorer' -and $shellClass -in @('Xaml_WindowedPopupClass','XamlExplorerHostIslandWindow') -and
                 $r.R-$r.L -gt 100 -and $r.B-$r.T -gt 100 -and
                 $r.R-$r.L -lt (550*$scale) -and $r.B-$r.T -lt (540*$scale) -and
                 $button.x -ge $r.L-50 -and $button.x -le $r.R+50 -and [Math]::Abs($button.y-$r.T) -lt 130) "BLOCKED: foreground is not the anchored Windows Snap popover ($($class.ToString()))."
            return $candidate
        }
        $popup=Confirm-KeyboardOverlay
        $file=Join-Path $artifact '09-snap-WinZ.png'
        & $winapp ui screenshot --capture-screen --output $file -w "$($popup.ToInt64())" --on local | Out-Null
        Assert ($LASTEXITCODE -eq 0 -and (Test-Path -LiteralPath $file)) 'Could not collect verified keyboard Snap overlay screenshot.'
        $file
        $popup=Confirm-KeyboardOverlay
        & $winapp ui send-keys 'vk=0x31' --via send-input -w "$($popup.ToInt64())" --on local | Out-Null
        Assert ($LASTEXITCODE -eq 0) 'Windows keyboard layout selection failed.'
        Start-Sleep -Milliseconds 380
        # On some builds 1 directly places the zone; on others 1 first chooses
        # the layout and the anchored Explorer picker remains foreground.
        if(-not (SnapBounds left) -and [AwAFrameProbe]::GetForegroundWindow() -eq $popup){
            $popup=Confirm-KeyboardOverlay
            & $winapp ui send-keys 'vk=0x31' --via send-input -w "$($popup.ToInt64())" --on local | Out-Null
            Assert ($LASTEXITCODE -eq 0) 'Windows keyboard zone selection failed.'
        }
        Wait-SnapHalf left '06-snap-choice'
        Save '06-snap-choice'
    }

    Run-Case 'Minimum size and title/content fit' {
        Reset-OwnedWindow
        $v=PhysicalClient; $before=Rect
        DragPoint ($v.R-4) ($v.B-4) ([int](-.8*($before.R-$before.L))) ([int](-.8*($before.B-$before.T))) 220
        $after=Rect
        Assert ($after.R-$after.L -lt $before.R-$before.L -and $after.B-$after.T -lt $before.B-$before.T) 'Corner did not respond to shrink.'
        Assert ($after.R-$after.L -ge 280 -and $after.B-$after.T -ge 160) 'Window collapsed to an unusable size.'
        $null=Token 'close'
        Save '07-minimum-size'
    }

    $systemMenuCase=if($OpenSystemMenuWithoutGlobalShortcut){
        'System menu Move and Size via owned native menu (Alt+Space bypassed)'
    }else{'System menu Move and Size via the real keyboard'}
    Run-Case $systemMenuCase {
        function Open-OwnedSystemMenu {
            if($OpenSystemMenuWithoutGlobalShortcut){
                Check-Foreground
                Assert ([AwAFrameProbe]::PostMessage($h,0x0112,[IntPtr]0xF100,[IntPtr]0x20)) 'Could not request the owned Windows system menu.'
            }else{Keys 'alt+space'}
        }
        if(-not $IncludeShellInput){throw 'BLOCKED: no opt-in to real shell input.'}
        Reset-OwnedWindow
        function Confirm-SystemMenu([string]$Stage,[uint32]$RequiredFlag=0) {
            Check-Foreground
            [uint32]$owner=0
            $thread=[AwAFrameProbe]::GetWindowThreadProcessId($h,[ref]$owner)
            $info=[AwAFrameProbe+GuiInfo]::new()
            $info.Size=[Runtime.InteropServices.Marshal]::SizeOf($info)
            Assert ([AwAFrameProbe]::GetGUIThreadInfo($thread,[ref]$info)) 'Could not inspect the owned GUI thread.'
            $bounds=Rect
            $menu=[AwAFrameProbe]::GetSystemMenu($h,$false)
            [ordered]@{stage=$Stage; flags=$info.Flags; ownsMenu=($info.MenuOwner -eq $h); ownsMoveSize=($info.MoveSize -eq $h)
                moveMenu=[AwAFrameProbe]::GetMenuState($menu,0xF010,0); sizeMenu=[AwAFrameProbe]::GetMenuState($menu,0xF000,0)
                rect=@($bounds.L,$bounds.T,$bounds.R,$bounds.B)} |
                ConvertTo-Json | Set-Content -LiteralPath (Join-Path $artifact ("system-menu-"+$Stage+".json")) -Encoding utf8
            if ($RequiredFlag -eq 4) {
                Assert (($info.Flags -band 0xC) -ne 0 -and $info.MenuOwner -eq $h) "BLOCKED: no native menu was active for the owned window at $Stage."
            }
            if ($RequiredFlag -eq 2) {
                Assert (($info.Flags -band 0x2) -ne 0 -and $info.MoveSize -eq $h) "Native command did not enter the Move/Size loop at $Stage."
            }
        }
        $a=Rect
        Confirm-SystemMenu 'before-move'
        Open-OwnedSystemMenu
        Start-Sleep -Milliseconds 220
        Confirm-SystemMenu 'move-open' 4
        Keys 'vk=0x4D'
        Start-Sleep -Milliseconds 110
        Confirm-SystemMenu 'move-loop' 2
        Keys 'right right right enter'
        $b=Rect
        Confirm-SystemMenu 'after-move'
        Assert ($b.L-$a.L -gt 4) 'System menu Move did not move the window.'
        Confirm-SystemMenu 'before-size'
        Open-OwnedSystemMenu
        Start-Sleep -Milliseconds 220
        Confirm-SystemMenu 'size-open' 4
        Keys 'vk=0x53'
        Start-Sleep -Milliseconds 110
        Confirm-SystemMenu 'size-loop' 2
        Keys 'right'
        Start-Sleep -Milliseconds 100
        Confirm-SystemMenu 'size-edge' 2
        Keys 'right right right right enter'
        $c=Rect
        Confirm-SystemMenu 'after-size'
        Assert (($c.R-$c.L) -gt ($b.R-$b.L)+4) 'System menu Size did not resize the window.'
        "Move delta: $($b.L-$a.L) px; width delta: $(($c.R-$c.L)-($b.R-$b.L)) px."
    }

    Run-Case 'Monitor / scale coverage' {
        $screens=@([Windows.Forms.Screen]::AllScreens)
        if($screens.Count -lt 2){throw "BLOCKED: one monitor was available; primary run was at $dpi DPI."}
        throw "BLOCKED: $($screens.Count) monitors available; a manual multi-DPI and cross-monitor replay is still required."
    }

    Run-Case $taskbarCase {
        if(-not $IncludeShellInput){throw 'BLOCKED: no opt-in to real shell interaction.'}
        Reset-OwnedWindow
        Check-Foreground
        $other=@(Get-Process -Name $p.ProcessName -ErrorAction SilentlyContinue | Where-Object {
            $_.Id -ne $p.Id -and $_.MainWindowHandle -ne [IntPtr]::Zero
        })
        if($other.Count){throw 'BLOCKED: another Gallery window could share the taskbar button.'}
        $taskbar=[AwAFrameProbe]::FindWindow('Shell_TrayWnd',$null)
        if($taskbar -eq [IntPtr]::Zero){throw 'BLOCKED: no primary Windows taskbar.'}
        [uint32]$trayOwnerPid=0
        [void][AwAFrameProbe]::GetWindowThreadProcessId($taskbar,[ref]$trayOwnerPid)
        $shell=Get-Process -Id $trayOwnerPid -ErrorAction SilentlyContinue
        Assert ($shell -and $shell.ProcessName -eq 'explorer') 'BLOCKED: taskbar is not owned by Explorer.'
        $tag=if($taskbarCaption){$taskbarCaption}else{'AwA Gallery Taskbar Test '+[Guid]::NewGuid().ToString('N').Substring(0,8)}
        $oldTitle=$p.MainWindowTitle
        try{
            Assert ([AwAFrameProbe]::SetWindowText($h,$tag)) 'BLOCKED: could not identify the test window with a unique caption.'
            Wait-Until { $p.Refresh(); $p.MainWindowTitle -eq $tag } 'BLOCKED: unique fixture caption not observed.' 1600
            Caption min
            Wait-Until { [AwAFrameProbe]::IsIconic($h) } 'Minimize before taskbar test did not make the fixture iconic.'
            $postMinimizeFocus=[AwAFrameProbe]::GetForegroundWindow()
            $tray=[Windows.Automation.AutomationElement]::FromHandle($taskbar)
            $condition=[Windows.Automation.PropertyCondition]::new(
                [Windows.Automation.AutomationElement]::ControlTypeProperty,[Windows.Automation.ControlType]::Button)
            function Verified-TaskbarButtons {
                foreach($node in $tray.FindAll([Windows.Automation.TreeScope]::Descendants,$condition)){
                    $v=$node.Current
                    $appIdMatches=$taskbarIdentity -and $v.AutomationId -and
                        $v.AutomationId.Contains($taskbarIdentity,[StringComparison]::OrdinalIgnoreCase)
                    $captionMatches=$v.Name -and $v.Name.StartsWith($tag,[StringComparison]::Ordinal)
                    if($v.ProcessId -eq $trayOwnerPid -and ($appIdMatches -or $captionMatches) -and
                        -not $v.IsOffscreen -and -not $v.BoundingRectangle.IsEmpty -and $v.IsEnabled){ $node }
                }
            }
            $matches=@(Verified-TaskbarButtons)
            if($matches.Count -eq 0){Start-Sleep -Milliseconds 650; $matches=@(Verified-TaskbarButtons)}
            if($matches.Count -ne 1){throw 'BLOCKED: Explorer did not expose exactly one button for the unique process identity or caption.'}
            $item=$matches[0]
            [ordered]@{appId=$taskbarIdentity;caption=$tag;buttonName=$item.Current.Name;buttonId=$item.Current.AutomationId} |
                ConvertTo-Json | Set-Content -LiteralPath (Join-Path $artifact '12-taskbar-identity.json') -Encoding utf8
            $invoke=$null
            $hasInvoke=$item.TryGetCurrentPattern([Windows.Automation.InvokePattern]::Pattern,[ref]$invoke)
            $bounds=$item.Current.BoundingRectangle
            $taskRect=[AwAFrameProbe+Rect]::new()
            Assert ([AwAFrameProbe]::GetWindowRect($taskbar,[ref]$taskRect)) 'BLOCKED: taskbar rectangle unavailable.'
            Assert ($bounds.X -ge $taskRect.L-3 -and $bounds.Right -le $taskRect.R+3 -and
                $bounds.Y -ge $taskRect.T-3 -and $bounds.Bottom -le $taskRect.B+3) 'BLOCKED: button is outside the verified taskbar.'
            Check-Window
            Assert ([AwAFrameProbe]::IsIconic($h) -and [AwAFrameProbe]::GetForegroundWindow() -eq $postMinimizeFocus) 'BLOCKED: foreground changed before taskbar activation.'
            if($hasInvoke){
                $invoke.Invoke()
                $activation='UIA InvokePattern'
            } else {
                # Some Windows 11 taskbar buttons expose identity and bounds but
                # not InvokePattern. Only do a pointer fallback on an exact,
                # unique explicit process AppID; a title alone is insufficient.
                $expectedButtonId="Appid: $taskbarIdentity"
                Assert ($taskbarIdentity -and $item.Current.AutomationId -ieq $expectedButtonId) 'BLOCKED: no InvokePattern or exact taskbar AppID.'
                [int]$cx=$bounds.X + $bounds.Width/2
                [int]$cy=$bounds.Y + $bounds.Height/2
                Assert ((HitRoot $cx $cy) -eq $taskbar) 'BLOCKED: the exact taskbar button is covered.'
                [void][AwAFrameProbe]::SetCursorPos($cx,$cy)
                Start-Sleep -Milliseconds 95
                $current=@(Verified-TaskbarButtons)
                $mouse=MousePosition
                Assert ($current.Count -eq 1 -and $current[0].Current.AutomationId -ieq $expectedButtonId -and
                    $current[0].Current.BoundingRectangle.Contains($cx,$cy) -and
                    (HitRoot $cx $cy) -eq $taskbar -and $mouse.X -eq $cx -and $mouse.Y -eq $cy -and
                    [AwAFrameProbe]::GetForegroundWindow() -eq $postMinimizeFocus -and
                    [AwAFrameProbe]::IsIconic($h)) 'BLOCKED: taskbar identity, bounds or foreground changed before activation.'
                [AwAFrameProbe]::mouse_event(2,0,0,0,[IntPtr]::Zero)
                [AwAFrameProbe]::mouse_event(4,0,0,0,[IntPtr]::Zero)
                $script:lastMouse=MousePosition
                $activation='verified physical click by exact AppID'
            }
            Wait-Until { -not [AwAFrameProbe]::IsIconic($h) -and [AwAFrameProbe]::GetForegroundWindow() -eq $h } 'Explorer taskbar button did not restore and activate the owned window.'
            "Verified Explorer taskbar $activation, bounds $bounds"
            Save '12-taskbar-restored'
        } finally {
            if([AwAFrameProbe]::IsWindow($h)){[void][AwAFrameProbe]::SetWindowText($h,$oldTitle)}
        }
    }

    Run-Case 'Caption Close exits only the owned fixture' {
        Reset-OwnedWindow
        Caption close
        Wait-Until { $p.Refresh(); $p.HasExited } 'Caption Close did not exit the isolated process.'
    }

    Run-Case 'Alt+F4 closes a freshly launched test fixture' {
        if(-not $IncludeShellInput){throw 'BLOCKED: keyboard shell input not selected.'}
        if(-not $p.HasExited){throw 'BLOCKED: previous test process did not close.'}
        Launch-Fixture
        Check-Foreground
        Keys 'alt+f4'
        Wait-Until { $p.Refresh(); $p.HasExited } 'Alt+F4 did not close the fixture.'
    }
} catch {
    $status=if($_.Exception.Message.StartsWith('BLOCKED:')){'BLOCKED'}else{'FAIL'}
    $results.Add([ordered]@{case='Setup and ownership';status=$status;details=$_.Exception.Message})
} finally {
    if($p){
        $p.Refresh()
        if(-not $p.HasExited -and $p.Path -eq $exe){[void]$p.CloseMainWindow();[void]$p.WaitForExit(4000)}
    }
    if($script:lastMouse){
        $cur=MousePosition
        if($cur.X -eq $script:lastMouse.X -and $cur.Y -eq $script:lastMouse.Y){
            [void][AwAFrameProbe]::SetCursorPos($initialMouse.X,$initialMouse.Y)
        }
    }
    if($oldDpi -ne [IntPtr]::Zero){[void][AwAFrameProbe]::SetThreadDpiAwarenessContext($oldDpi)}
}
$report=[ordered]@{
    timestamp=(Get-Date -Format o)
    exe=$exe
    sha256=(Get-FileHash -LiteralPath $exe).Hash
    librarySha256=(Get-FileHash -LiteralPath (Join-Path (Split-Path -Parent $exe) 'AwA.FluentUI.dll')).Hash
    windows=[Environment]::OSVersion.VersionString
    dpi=$dpi
    monitors=@([Windows.Forms.Screen]::AllScreens | ForEach-Object { @{ bounds=$_.Bounds.ToString(); work=$_.WorkingArea.ToString(); primary=$_.Primary } })
    results=$results.ToArray()
    evidence=$artifact
}
$report | ConvertTo-Json -Depth 7 | Set-Content -LiteralPath (Join-Path $artifact 'results.json') -Encoding utf8
"Evidence: $artifact"
$report.results | ForEach-Object { [pscustomobject]$_ } | Format-Table -Property case,status
if(@($report.results | Where-Object status -ne 'PASS').Count) { exit 1 }
