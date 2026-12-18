#requires -Version 5.1
[CmdletBinding()]
param(
    [Parameter(Mandatory)][ValidateRange(1,2147483647)][int]$CustomPid,
    [Parameter(Mandatory)][ValidateRange(1,2147483647)][int]$NativePid,
    [ValidateSet('Release','Comparison','Isolated')][string]$Build = 'Release',
    [ValidateRange(0,180)][int]$ObserveSeconds = 0,
    [ValidateRange(100,2000)][int]$IntervalMilliseconds = 400,
    [switch]$Manual
)

$ErrorActionPreference = 'Stop'
if ($CustomPid -eq $NativePid) { throw 'Supply separate process IDs for the two running fixtures.' }
if ([Environment]::OSVersion.Platform -ne 'Win32NT' -or [Environment]::OSVersion.Version.Build -lt 22000) {
    throw 'This observer requires Windows 11.'
}
$root = [IO.Path]::GetFullPath((Split-Path -Parent $PSScriptRoot)).TrimEnd('\')
$relative = switch ($Build) {
    'Comparison' { 'artifacts\avalonia-snap-compare-build\AwA.FluentUI.Avalonia.Gallery.exe' }
    'Isolated' { 'artifacts\avalonia-library-chrome-build\AwA.FluentUI.Avalonia.Gallery.exe' }
    default { 'samples\AwA.FluentUI.Avalonia.Gallery\bin\Release\net10.0\AwA.FluentUI.Avalonia.Gallery.exe' }
}
$exe = [IO.Path]::GetFullPath((Join-Path $root $relative))
if (!$exe.StartsWith($root + '\',[StringComparison]::OrdinalIgnoreCase)) { throw 'Fixture is outside the checkout.' }
$node = Get-Item -LiteralPath $exe
if ($node.PSIsContainer -or $node.Name -cne 'AwA.FluentUI.Avalonia.Gallery.exe') { throw 'Wrong fixture binary.' }
while ($node) {
    if (($node.Attributes -band [IO.FileAttributes]::ReparsePoint) -ne 0) {
        throw 'The fixed fixture path may not pass through a reparse point.'
    }
    if ($node.FullName -ieq $root) { break }
    if ($node -is [IO.FileInfo]) { $node = $node.Directory } else { $node = $node.Parent }
}
if (!$node) { throw 'Unable to resolve the fixture checkout boundary.' }

if (!('AwASnapReadOnly' -as [type])) {
    Add-Type -TypeDefinition @'
using System;
using System.Runtime.InteropServices;
using System.Text;

public static class AwASnapReadOnly
{
    [StructLayout(LayoutKind.Sequential)]
    public struct Rect { public int L, T, R, B; }

    [StructLayout(LayoutKind.Sequential)]
    private struct MonitorInfo { public int Size; public Rect Monitor, Work; public uint Flags; }

    public struct Reading
    {
        public Rect Raw, Client, DwmFrame, Monitor, WorkArea;
        public uint Style, ExStyle, Dpi;
        public int DwmStatus;
        public bool IsPrimary, IsForeground, IsMinimized, IsMaximized;
    }

    [DllImport("user32.dll")] private static extern bool IsWindow(IntPtr h);
    [DllImport("user32.dll")] private static extern bool IsWindowVisible(IntPtr h);
    [DllImport("user32.dll")] private static extern bool IsZoomed(IntPtr h);
    [DllImport("user32.dll")] private static extern bool IsIconic(IntPtr h);
    [DllImport("user32.dll")] private static extern bool GetWindowRect(IntPtr h, out Rect rect);
    [DllImport("user32.dll")] private static extern bool GetClientRect(IntPtr h, out Rect rect);
    [DllImport("user32.dll")] private static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] private static extern IntPtr GetWindow(IntPtr h, uint what);
    [DllImport("user32.dll")] private static extern IntPtr GetAncestor(IntPtr h, uint flags);
    [DllImport("user32.dll")] private static extern uint GetWindowThreadProcessId(IntPtr h, out uint pid);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] private static extern int GetWindowText(IntPtr h, StringBuilder text, int length);
    [DllImport("user32.dll")] private static extern uint GetDpiForWindow(IntPtr h);
    [DllImport("user32.dll", EntryPoint = "GetWindowLongW")] private static extern uint GetWindowLong(IntPtr h, int index);
    [DllImport("user32.dll")] private static extern IntPtr MonitorFromWindow(IntPtr h, uint flags);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] private static extern bool GetMonitorInfo(IntPtr h, ref MonitorInfo monitor);
    [DllImport("dwmapi.dll")] private static extern int DwmGetWindowAttribute(IntPtr h, int attr, out Rect rect, int bytes);
    [DllImport("user32.dll")] public static extern IntPtr SetThreadDpiAwarenessContext(IntPtr c);

    public static bool IsFixture(IntPtr h, uint expectedPid, string title)
    {
        uint pid;
        if (h == IntPtr.Zero || !IsWindow(h) || GetWindowThreadProcessId(h, out pid) == 0 || pid != expectedPid
            || GetAncestor(h, 2) != h || GetWindow(h, 4) != IntPtr.Zero || !IsWindowVisible(h)) return false;
        var buffer = new StringBuilder(title.Length + 64);
        return GetWindowText(h, buffer, buffer.Capacity) > 0 &&
            String.Equals(buffer.ToString(), title, StringComparison.Ordinal);
    }

    public static Reading Read(IntPtr h, uint pid, string title, bool manual)
    {
        if (!IsFixture(h, pid, title)) throw new InvalidOperationException("Fixture ownership or visibility changed.");
        bool initiallyForeground = GetForegroundWindow() == h;
        if (initiallyForeground && !manual)
            throw new InvalidOperationException("Fixture is foreground; passive observations refused.");
        var result = new Reading();
        result.Dpi = GetDpiForWindow(h);
        result.Style = GetWindowLong(h, -16);
        result.ExStyle = GetWindowLong(h, -20);
        result.IsMaximized = IsZoomed(h);
        result.IsMinimized = IsIconic(h);
        if (result.Dpi == 0 || result.Style == 0 || !GetWindowRect(h, out result.Raw) || !GetClientRect(h, out result.Client))
            throw new InvalidOperationException("Fixture window data is unavailable.");
        result.DwmStatus = DwmGetWindowAttribute(h, 9, out result.DwmFrame, Marshal.SizeOf(typeof(Rect)));
        IntPtr monitor = MonitorFromWindow(h, 2);
        var monitorInfo = new MonitorInfo { Size = Marshal.SizeOf(typeof(MonitorInfo)) };
        if (monitor == IntPtr.Zero || !GetMonitorInfo(monitor, ref monitorInfo))
            throw new InvalidOperationException("Fixture monitor/work area is unavailable.");
        result.Monitor = monitorInfo.Monitor;
        result.WorkArea = monitorInfo.Work;
        result.IsPrimary = (monitorInfo.Flags & 1) != 0;
        result.IsForeground = initiallyForeground || GetForegroundWindow() == h;
        if (result.IsForeground && !manual)
            throw new InvalidOperationException("Fixture became foreground; passive observations refused.");
        if (!IsFixture(h, pid, title)) throw new InvalidOperationException("Fixture identity changed during observation.");
        return result;
    }
}
'@
}
$win = [AwASnapReadOnly]

function Open-Fixture([int]$processId,[string]$title) {
    $process = Get-Process -Id $processId
    try {
        if ($process.HasExited -or $process.Path -ine $exe -or
            !$win::IsFixture($process.MainWindowHandle,[uint32]$process.Id,$title)) {
            throw "PID $processId is not the exact expected running fixture."
        }
        return [pscustomobject]@{
            Process = $process; Handle = $process.MainWindowHandle; Started = $process.StartTime; Title = $title
        }
    }
    catch { $process.Dispose(); throw }
}

function Format-Rect($rect) {
    [ordered]@{ left=$rect.L; top=$rect.T; right=$rect.R; bottom=$rect.B
        width=$rect.R-$rect.L; height=$rect.B-$rect.T }
}

function Get-GeometryHint($frame,$work,[uint32]$dpi) {
    if (!$frame -or $work.Width -le 0 -or $work.Height -le 0 -or $frame.Width -le 0 -or $frame.Height -le 0) { return $null }
    $tolerance = [Math]::Max(3,[Math]::Ceiling($dpi / 24.0))
    $onLeft = [Math]::Abs($frame.Left-$work.Left) -le $tolerance
    $onRight = [Math]::Abs($frame.Right-$work.Right) -le $tolerance
    $onTop = [Math]::Abs($frame.Top-$work.Top) -le $tolerance
    $onBottom = [Math]::Abs($frame.Bottom-$work.Bottom) -le $tolerance
    $halfWidth = [Math]::Abs($frame.Width-$work.Width/2.0) -le $tolerance
    $halfHeight = [Math]::Abs($frame.Height-$work.Height/2.0) -le $tolerance
    if ($onLeft -and $onRight -and $onTop -and $onBottom) { return 'Approximate full work area' }
    if ($onTop -and $onBottom -and $halfWidth) {
        if ($onLeft) { return 'Approximate left half' }
        if ($onRight) { return 'Approximate right half' }
    }
    if ($onLeft -and $onRight -and $halfHeight) {
        if ($onTop) { return 'Approximate top half' }
        if ($onBottom) { return 'Approximate bottom half' }
    }
    if ($halfWidth -and $halfHeight -and ($onLeft -or $onRight) -and ($onTop -or $onBottom)) {
        return 'Approximate quarter of work area'
    }
    return 'Other geometry'
}

function Read-Fixture($slot) {
    $process = $slot.Process
    $process.Refresh()
    if ($process.HasExited) {
        if ($Manual) { return [ordered]@{ status='Process exited' } }
        throw 'A passive fixture exited during observation.'
    }
    if ($process.Path -ine $exe -or $process.StartTime -ne $slot.Started -or $process.MainWindowHandle -ne $slot.Handle) {
        throw 'Fixture process, executable or main HWND changed.'
    }
    $m = $win::Read($slot.Handle,[uint32]$process.Id,$slot.Title,$Manual.IsPresent)
    $work = Format-Rect $m.WorkArea
    $dwmFrame = if ($m.DwmStatus -eq 0) { Format-Rect $m.DwmFrame } else { $null }
    $hint = if ($m.IsMinimized) { $null } else { Get-GeometryHint $dwmFrame $work $m.Dpi }
    $coverage = if (!$m.IsMinimized -and $dwmFrame -and $work.Width -gt 0 -and $work.Height -gt 0) {
        [ordered]@{
            X=[Math]::Round(($dwmFrame.Left-$work.Left)/[double]$work.Width,5)
            Y=[Math]::Round(($dwmFrame.Top-$work.Top)/[double]$work.Height,5)
            Width=[Math]::Round($dwmFrame.Width/[double]$work.Width,5)
            Height=[Math]::Round($dwmFrame.Height/[double]$work.Height,5)
        }
    }
    $state = if ($m.IsMinimized) { 'Minimized' } elseif ($m.IsMaximized) { 'Maximized' } else { 'Normal' }
    return [ordered]@{
        status='Observed'; dpi=$m.Dpi; state=$state; foreground=$m.IsForeground
        monitor=(Format-Rect $m.Monitor); workArea=$work; primaryMonitor=$m.IsPrimary
        win32Window=(Format-Rect $m.Raw); client=(Format-Rect $m.Client); dwmExtendedFrame=$dwmFrame; dwmStatus=$m.DwmStatus
        geometryHint=$hint; workAreaFractions=$coverage
        style=('0x{0:X8}' -f $m.Style); exStyle=('0x{0:X8}' -f $m.ExStyle)
        bits=[ordered]@{
            caption=($m.Style -band 0x00C00000) -eq 0x00C00000
            sysMenu=($m.Style -band 0x00080000) -ne 0
            thickFrame=($m.Style -band 0x00040000) -ne 0
            minBox=($m.Style -band 0x00020000) -ne 0
            maxBox=($m.Style -band 0x00010000) -ne 0
            popup=($m.Style -band [uint32]2147483648) -ne 0
            appWindow=($m.ExStyle -band 0x00040000) -ne 0
            toolWindow=($m.ExStyle -band 0x00000080) -ne 0
        }
    }
}

$custom = $null
$native = $null
$oldDpi = $win::SetThreadDpiAwarenessContext([IntPtr](-4))
if ($oldDpi -eq [IntPtr]::Zero) { throw 'The observer could not enter per-monitor-V2 coordinates.' }
try {
    $custom = Open-Fixture $CustomPid 'AwA Avalonia Library Chrome Acceptance'
    $native = Open-Fixture $NativePid 'AwA Avalonia Native Chrome Reference'
    $events = [Collections.Generic.List[object]]::new()
    $clock = [Diagnostics.Stopwatch]::StartNew()
    $prior = $null
    do {
        $c = Read-Fixture $custom
        $n = Read-Fixture $native
        $sameContext = if ($c.status -eq 'Observed' -and $n.status -eq 'Observed') {
            $c.dpi -eq $n.dpi -and $c.workArea.Left -eq $n.workArea.Left -and $c.workArea.Top -eq $n.workArea.Top -and
                $c.workArea.Right -eq $n.workArea.Right -and $c.workArea.Bottom -eq $n.workArea.Bottom
        } else { $null }
        $pair = [ordered]@{ sameDpiAndWorkArea=$sameContext; custom=$c; native=$n }
        $signature = $pair | ConvertTo-Json -Depth 8 -Compress
        if ($signature -cne $prior) {
            $events.Add([pscustomobject]@{ atUtc=[DateTime]::UtcNow.ToString('o')
                observedAtMs=$clock.ElapsedMilliseconds; data=$pair })
            $prior = $signature
        }
        if ($clock.Elapsed.TotalSeconds -ge $ObserveSeconds) { break }
        Start-Sleep -Milliseconds $IntervalMilliseconds
    } while ($true)
    [pscustomobject]@{
        mode=if ($Manual) { 'Manual-operation observer (observation only)' } else { 'Background-only observation' }
        build=$Build
        fixtureConfigurationDip=[ordered]@{ titleWidth=880; titleHeight=620; minWidth=330; minHeight=310 }
        fixtures=[ordered]@{ customPid=$CustomPid; nativePid=$NativePid }
        observations=$events
        limits=@('No keyboard, pointer, window mutation, or Snap UI action was performed.',
            'Geometry hints are not proof of Snap, its invocation method, or success.',
            'Configured DIP minimum is from the paired fixture; the observer does not resize or force-check it.')
    } | ConvertTo-Json -Depth 10
}
finally {
    [void]$win::SetThreadDpiAwarenessContext($oldDpi)
    if ($custom) { $custom.Process.Dispose() }
    if ($native) { $native.Process.Dispose() }
}
