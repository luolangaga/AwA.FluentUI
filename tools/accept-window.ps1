# Real-input acceptance for the borderless Fluent window.
# Every step recomputes the window rect, because maximize/restore/drag move the caption buttons.
# Usage: pwsh -File tools/accept-window.ps1 -ProcessId <pid>

param([Parameter(Mandatory = $true)][int]$ProcessId)

Add-Type -TypeDefinition @'
using System;
using System.Runtime.InteropServices;
public struct RECTW { public int Left, Top, Right, Bottom; }
public static class UI {
    [DllImport("user32.dll")] public static extern bool SetForegroundWindow(IntPtr h);
    [DllImport("user32.dll")] public static extern bool GetWindowRect(IntPtr h, out RECTW r);
    [DllImport("user32.dll")] public static extern bool IsZoomed(IntPtr h);
    [DllImport("user32.dll")] public static extern bool IsIconic(IntPtr h);
    [DllImport("user32.dll")] public static extern bool ShowWindow(IntPtr h, int cmd);
    [DllImport("user32.dll")] public static extern bool SetCursorPos(int x, int y);
    [DllImport("user32.dll")] public static extern void mouse_event(uint flags, uint dx, uint dy, uint data, IntPtr extra);
    [DllImport("user32.dll")] public static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] public static extern uint GetWindowThreadProcessId(IntPtr h, IntPtr pid);
    [DllImport("kernel32.dll")] public static extern uint GetCurrentThreadId();
    [DllImport("user32.dll")] public static extern bool AttachThreadInput(uint attach, uint attachTo, bool on);
    [DllImport("user32.dll")] public static extern bool BringWindowToTop(IntPtr h);
    [DllImport("user32.dll")] public static extern bool SetWindowPos(IntPtr h, IntPtr after, int x, int y, int cx, int cy, uint flags);
    [DllImport("user32.dll")] public static extern IntPtr WindowFromPoint(int x, int y);
    [DllImport("user32.dll")] public static extern uint GetWindowThreadProcessId(IntPtr h, out uint pid);
    public const uint LEFTDOWN = 0x0002, LEFTUP = 0x0004;
    public static readonly IntPtr TOPMOST = new IntPtr(-1), NOTOPMOST = new IntPtr(-2);
    public const uint SWP_NOSIZE = 0x0001, SWP_NOMOVE = 0x0002, SWP_SHOWWINDOW = 0x0040;
}
'@

$h = (Get-Process -Id $ProcessId).MainWindowHandle
if ($h -eq [IntPtr]::Zero) { throw "window handle not found" }

function Rect() { $r = New-Object RECTW; [UI]::GetWindowRect($h, [ref]$r) | Out-Null; $r }
function Point($x, $y) { [UI]::SetCursorPos([int]$x, [int]$y) | Out-Null }
function Down() { [UI]::mouse_event([UI]::LEFTDOWN, 0, 0, 0, [IntPtr]::Zero) }
function Up() { [UI]::mouse_event([UI]::LEFTUP, 0, 0, 0, [IntPtr]::Zero) }
function Click($x, $y) { Point $x $y; Start-Sleep -Milliseconds 60; Down; Start-Sleep -Milliseconds 40; Up; Start-Sleep -Milliseconds 450 }
function DoubleClick($x, $y) {
    Point $x $y; Start-Sleep -Milliseconds 60
    Down; Start-Sleep -Milliseconds 30; Up; Start-Sleep -Milliseconds 70
    Down; Start-Sleep -Milliseconds 30; Up; Start-Sleep -Milliseconds 550
}
function Drag($x, $y, $dx, $dy) {
    Point $x $y; Start-Sleep -Milliseconds 80
    Down; Start-Sleep -Milliseconds 150
    for ($i = 1; $i -le 6; $i++) { Point ($x + [int]($dx * $i / 6)) ($y + [int]($dy * $i / 6)); Start-Sleep -Milliseconds 50 }
    Start-Sleep -Milliseconds 100; Up; Start-Sleep -Milliseconds 450
}
function CaptionX([string]$which) {
    $r = Rect
    switch ($which) { 'min' { $r.Right - 92 - 23 } 'max' { $r.Right - 46 - 23 } 'close' { $r.Right - 23 } }
}

# Caption and title coordinates are window-relative: the window is not at the screen origin.
function ClickCaption([string]$which) { $r = Rect; Click (CaptionX $which) ($r.Top + 24) }

[UI]::ShowWindow($h, 9) | Out-Null      # SW_RESTORE
# Other apps cover the window in this session, so raise it above them for the duration of the run.
[UI]::SetWindowPos($h, [UI]::TOPMOST, 0, 0, 0, 0, [UI]::SWP_NOSIZE -bor [UI]::SWP_NOMOVE -bor [UI]::SWP_SHOWWINDOW) | Out-Null
Start-Sleep -Milliseconds 500
$r = Rect
$warmX = [int](($r.Left + $r.Right) / 2)
$warmY = [int](($r.Top + $r.Bottom) / 2)
Point $warmX $warmY
Start-Sleep -Milliseconds 120
Down; Start-Sleep -Milliseconds 60; Up
Start-Sleep -Milliseconds 700
$probe = [UI]::WindowFromPoint((CaptionX 'max'), ($r.Top + 24))
$probePid = 0
[UI]::GetWindowThreadProcessId($probe, [ref]$probePid) | Out-Null
if ($probePid -ne $ProcessId) { throw "caption area is covered by another window (pid $probePid)" }
$r = Rect
"window $($r.Right - $r.Left)x$($r.Bottom - $r.Top) at $($r.Left),$($r.Top)"

# 1. maximize, then restore, both through the caption button.
ClickCaption 'max'
"maximize click -> zoomed=$([UI]::IsZoomed($h))"
ClickCaption 'max'
"restore click  -> zoomed=$([UI]::IsZoomed($h))"

# 2. double-click the title text.
$r = Rect
DoubleClick ($r.Left + 300) ($r.Top + 24)
"double click   -> zoomed=$([UI]::IsZoomed($h))"
$r = Rect
DoubleClick ($r.Left + 300) ($r.Top + 24)
"double click 2 -> zoomed=$([UI]::IsZoomed($h))"

# 3. drag by the title bar.
$before = Rect
Drag ($before.Left + 420) ($before.Top + 24) 140 90
$after = Rect
"drag           -> moved $($after.Left - $before.Left),$($after.Top - $before.Top)"

# 4. resize from the top edge (drag down shrinks the height).
$before = Rect
Drag (($before.Left + $before.Right) / 2) ($before.Top + 2) 0 80
$after = Rect
"top resize     -> height $($before.Bottom - $before.Top) -> $($after.Bottom - $after.Top)"

# 5. minimize through the caption button, then restore.
ClickCaption 'min'
"minimize click -> iconic=$([UI]::IsIconic($h))"
[UI]::ShowWindow($h, 9) | Out-Null
Start-Sleep -Milliseconds 700
"restored       -> iconic=$([UI]::IsIconic($h))"
