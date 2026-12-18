#requires -Version 5.1
[CmdletBinding()]
param(
    [ValidateSet('Release','Isolated','IsolatedFix')][string]$Build = 'Release',
    [switch]$Locked,
    [switch]$Passive,
    [switch]$PlanOnly
)

$ErrorActionPreference = 'Stop'
$notTested = @(
    'Real Win+Z or Win+Arrow; Snap hover, flyout, and zone assignment',
    'Physical edge/corner resizing, title drags, and title double-click',
    'System-menu opening/commands, keyboard shortcuts, and mixed-DPI monitor transitions'
)
if ($Passive) {
    $notTested += @(
        'Passive only: no UIA ValuePattern write, no caption command, and no minimum-width resize/close test'
    )
}
if ($Locked) {
    $notTested += 'Locked fixture: does not attempt the disabled commands, resize, or edit Search.'
}
if ($PlanOnly) {
    $tests = @('Clean fixture identity and no foreground activation',
        'Native hit codes for caption, title and Search', 'System-menu command presence (no menu opened)')
    if ($Locked) {
        $tests += @('No WS_THICKFRAME or WS_MAXIMIZEBOX; disabled UIA Maximize and no native Maximize hit',
            'No resize hit at the sampled eight edge/corner bands')
        if (!$Passive) { $tests += 'Invoke only the fixture Close and confirm its process exits' }
    } else {
        $tests += 'Eight positive native resize hit tests'
        if (!$Passive) {
            $tests += @('Search UIA value round trip, caption maximize/restore/minimize and nonactivating restore',
                'Resize the fixture to its own minimum width, then invoke its Close')
        }
    }
    [pscustomobject]@{
        Mode = if ($Passive) { 'Passive' } else { 'Active' }
        Window = if ($Locked) { 'Locked' } else { 'Resizable' }
        Tests = $tests
        NotTested = $notTested
    } | ConvertTo-Json -Depth 3
    return
}
if ([Environment]::OSVersion.Platform -ne 'Win32NT' -or [Environment]::OSVersion.Version.Build -lt 22000) {
    throw 'This test requires Windows 11.'
}

$root = [IO.Path]::GetFullPath((Split-Path -Parent $PSScriptRoot)).TrimEnd('\')
$relative = switch ($Build) {
    'Isolated' { 'artifacts\avalonia-library-chrome-build\AwA.FluentUI.Avalonia.Gallery.exe' }
    'IsolatedFix' { 'artifacts\avalonia-library-chrome-fix-build\AwA.FluentUI.Avalonia.Gallery.exe' }
    default { 'samples\AwA.FluentUI.Avalonia.Gallery\bin\Release\net10.0\AwA.FluentUI.Avalonia.Gallery.exe' }
}
$exe = [IO.Path]::GetFullPath((Join-Path $root $relative))
if (!$exe.StartsWith($root + '\',[StringComparison]::OrdinalIgnoreCase)) { throw 'Fixture path is outside the checkout.' }
$node = Get-Item -LiteralPath $exe
if ($node.PSIsContainer -or $node.Name -cne 'AwA.FluentUI.Avalonia.Gallery.exe') { throw 'Wrong fixture binary.' }
while ($node) {
    if (($node.Attributes -band [IO.FileAttributes]::ReparsePoint) -ne 0) { throw "Reparse point not allowed: $($node.FullName)" }
    if ($node.FullName -ieq $root) { break }
    if ($node -is [IO.FileInfo]) { $node = $node.Directory } else { $node = $node.Parent }
}
if (!$node) { throw 'Unable to resolve the fixture checkout boundary.' }

Add-Type -AssemblyName UIAutomationClient, UIAutomationTypes
if (!('AwAChromeAcceptanceWin32' -as [type])) {
    Add-Type -TypeDefinition @'
using System;
using System.Runtime.InteropServices;
using System.Text;

public static class AwAChromeAcceptanceWin32
{
    [StructLayout(LayoutKind.Sequential)]
    public struct Rect { public int L, T, R, B; }

    [DllImport("user32.dll")] public static extern bool IsWindow(IntPtr h);
    [DllImport("user32.dll")] public static extern bool IsWindowVisible(IntPtr h);
    [DllImport("user32.dll")] public static extern bool IsZoomed(IntPtr h);
    [DllImport("user32.dll")] public static extern bool IsIconic(IntPtr h);
    [DllImport("user32.dll")] public static extern bool GetWindowRect(IntPtr h, out Rect r);
    [DllImport("user32.dll")] public static extern bool GetClientRect(IntPtr h, out Rect r);
    [DllImport("user32.dll")] public static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] private static extern IntPtr GetWindow(IntPtr h, uint command);
    [DllImport("user32.dll")] private static extern IntPtr GetAncestor(IntPtr h, uint flags);
    [DllImport("user32.dll")] private static extern uint GetWindowThreadProcessId(IntPtr h, out uint pid);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] private static extern int GetWindowText(IntPtr h, StringBuilder s, int length);
    [DllImport("user32.dll")] public static extern uint GetDpiForWindow(IntPtr h);
    [DllImport("user32.dll", EntryPoint = "GetWindowLongW")] private static extern uint GetWindowLong(IntPtr h, int index);
    [DllImport("user32.dll")] public static extern IntPtr SetThreadDpiAwarenessContext(IntPtr context);
    [DllImport("dwmapi.dll")] public static extern int DwmGetWindowAttribute(IntPtr h, int attribute, out Rect r, int bytes);
    [DllImport("user32.dll")] private static extern IntPtr SendMessageTimeout(IntPtr h, uint message, IntPtr w, IntPtr l,
        uint flags, uint timeoutMs, out IntPtr result);
    [DllImport("user32.dll")] public static extern bool SetWindowPos(IntPtr h, IntPtr after, int x, int y, int width,
        int height, uint flags);
    [DllImport("user32.dll")] public static extern bool ShowWindowAsync(IntPtr h, int command);
    [DllImport("user32.dll")] public static extern IntPtr GetSystemMenu(IntPtr h, bool reset);
    [DllImport("user32.dll")] public static extern uint GetMenuState(IntPtr menu, uint item, uint flags);
    [DllImport("user32.dll")] public static extern bool PostMessage(IntPtr h, uint message, IntPtr w, IntPtr l);

    public static bool IsFixture(IntPtr h, uint expectedPid, string title)
    {
        uint pid;
        if (h == IntPtr.Zero || !IsWindow(h) || GetWindowThreadProcessId(h, out pid) == 0 || pid != expectedPid
            || GetAncestor(h, 2) != h || GetWindow(h, 4) != IntPtr.Zero) return false;
        var text = new StringBuilder(title.Length + 64);
        return GetWindowText(h, text, text.Capacity) > 0 && String.Equals(text.ToString(), title, StringComparison.Ordinal);
    }

    public static uint Style(IntPtr h, uint pid, string title)
    {
        if (!IsFixture(h, pid, title)) throw new InvalidOperationException("The fixture HWND changed.");
        return GetWindowLong(h, -16);
    }

    public static int Hit(IntPtr h, uint pid, string title, int x, int y)
    {
        if (!IsFixture(h,pid,title)) throw new InvalidOperationException("The fixture HWND changed.");
        if (x < Int16.MinValue || x > Int16.MaxValue || y < Int16.MinValue || y > Int16.MaxValue)
            throw new ArgumentOutOfRangeException("x/y", "Point cannot be represented by WM_NCHITTEST.");
        IntPtr result;
        var point = new IntPtr(unchecked((int)((((uint)y & 0xffff) << 16) | ((uint)x & 0xffff))));
        if (SendMessageTimeout(h,0x84,IntPtr.Zero,point,0x23,650,out result) == IntPtr.Zero)
            throw new TimeoutException("Scoped WM_NCHITTEST failed.");
        return result.ToInt32();
    }
}
'@
}
$win = [AwAChromeAcceptanceWin32]
$caption = if ($Locked) { 'AwA Avalonia Locked Library Chrome Acceptance' } else { 'AwA Avalonia Library Chrome Acceptance' }
$fixtureSwitch = if ($Locked) { '--parity-awa-library-chrome-locked' } else { '--parity-awa-library-chrome' }
$p = $null
$started = $null
$h = [IntPtr]::Zero
$rootElement = $null
$stage = "identify and show the fixture"
$results = [Collections.Generic.List[object]]::new()

function Is-Owned([IntPtr]$candidate) {
    if (!$p) { return $false }
    $p.Refresh()
    if ($p.HasExited -or $p.StartTime -ne $started -or $p.Path -ine $exe) { return $false }
    return $win::IsFixture($candidate, [uint32]$p.Id, $caption)
}

function Assert-BackgroundFixture {
    if (!(Is-Owned $h) -or !$win::IsWindowVisible($h)) { throw "Fixture ownership or visibility changed at stage: $stage." }
    if ($win::GetForegroundWindow() -eq $h) { throw "The fixture is foreground at stage: $stage. Refusing background-only verification." }
}

function Find-Part([string]$id, [string]$name = '') {
    Assert-BackgroundFixture
    $byId = New-Object Windows.Automation.PropertyCondition([Windows.Automation.AutomationElement]::AutomationIdProperty, $id)
    $matches = @($rootElement.FindAll([Windows.Automation.TreeScope]::Descendants,$byId) |
        Where-Object { $_.Current.ProcessId -eq $p.Id -and !$_.Current.IsOffscreen -and (!$name -or $_.Current.Name -ceq $name) })
    if ($matches.Count -ne 1) { throw "Expected one scoped UIA part: $id/$name; received $($matches.Count)." }
    $matches[0]
}

function Invoke-Part([string]$id, [string]$name = '') {
    $part = Find-Part $id $name
    Assert-BackgroundFixture
    if (!$part.Current.IsEnabled -or $part.Current.ProcessId -ne $p.Id) { throw "Refusing unavailable or foreign part: $id." }
    $part.GetCurrentPattern([Windows.Automation.InvokePattern]::Pattern).Invoke()
}

function Wait-Until([scriptblock]$test, [string]$problem) {
    foreach ($i in 1..55) {
        if (& $test) { return }
        Start-Sleep -Milliseconds 60
    }
    throw $problem
}

function Hit([int]$x,[int]$y) { $win::Hit($h,[uint32]$p.Id,$caption,$x,$y) }

function Get-CenterHit($part,[string]$label) {
    $r = $part.Current.BoundingRectangle
    if ($r.IsEmpty -or $r.Width -le 0 -or $r.Height -le 0) { throw "Empty UIA bounds: $label." }
    Hit ([int]($r.Left + $r.Width / 2)) ([int]($r.Top + $r.Height / 2))
}

function Test-CenterHit($part,[int]$expected,[string]$label) {
    $actual = Get-CenterHit $part $label
    if ($actual -ne $expected) { throw "$label returned hit code $actual instead of $expected." }
    $actual
}

function Test-Zone([int[]]$xs, [int[]]$ys, [int]$expected) {
    foreach ($x in $xs) {
        foreach ($y in $ys) {
            if ((Hit $x $y) -eq $expected) { return [pscustomobject]@{ code=$expected; x=$x; y=$y } }
        }
    }
    throw "Missing native resize hit code $expected at the current DPI."
}

function Sample-Band([int[]]$coordinates) {
    for ($i=0; $i -lt $coordinates.Count; $i+=4) { $coordinates[$i] }
    if (($coordinates.Count-1)%4 -ne 0) { $coordinates[-1] }
}

function Assert-NoResize([int[]]$xs,[int[]]$ys) {
    $checked = 0
    foreach ($x in $xs) {
        foreach ($y in $ys) {
            $code = Hit $x $y
            if ($code -ge 10 -and $code -le 17) { throw "Locked fixture advertised resize hit $code at $x,$y." }
            $checked++
        }
    }
    $checked
}

$oldDpi = $win::SetThreadDpiAwarenessContext([IntPtr](-4))
if ($oldDpi -eq [IntPtr]::Zero) { throw 'The test thread could not enter per-monitor-V2 coordinates.' }
try {
    $p = Start-Process -FilePath $exe -ArgumentList $fixtureSwitch -WindowStyle Hidden -PassThru
    $started = $p.StartTime
    foreach ($i in 1..70) {
        $p.Refresh()
        if ($p.HasExited) { break }
        if ((Is-Owned $p.MainWindowHandle) -and $win::IsWindowVisible($p.MainWindowHandle)) {
            $h = $p.MainWindowHandle
            break
        }
        Start-Sleep -Milliseconds 75
    }
    Assert-BackgroundFixture
    $stage = "read fixture mode and UIA identity"
    $rootElement = [Windows.Automation.AutomationElement]::FromHandle($h)
    if ($rootElement.Current.ProcessId -ne $p.Id -or $rootElement.Current.Name -cne $caption) { throw 'UIA root identity mismatch.' }
    [void](Find-Part 'FixtureChromeMode' 'Library AwA chrome active')

    $stage = "read caption, title and search native hit targets"
    $dpi = $win::GetDpiForWindow($h)
    $raw = New-Object 'AwAChromeAcceptanceWin32+Rect'
    $visible = New-Object 'AwAChromeAcceptanceWin32+Rect'
    if ($dpi -eq 0 -or !$win::GetWindowRect($h,[ref]$raw) -or $win::DwmGetWindowAttribute($h,9,[ref]$visible,16) -ne 0) {
        throw 'Failed to read physical fixture bounds.'
    }
    $search = Find-Part 'FixtureTitleSearch'
    $maximize = Find-Part 'Maximize' 'Maximize'
    $close = Find-Part 'Close' 'Close'
    if ($Locked) {
        $nativeStyle = $win::Style($h,[uint32]$p.Id,$caption)
        if ($nativeStyle -eq 0 -or ($nativeStyle -band 0x00050000) -ne 0) {
            throw "Locked fixture still advertises native WS_THICKFRAME/WS_MAXIMIZEBOX, or style read failed: $nativeStyle."
        }
        if ($maximize.Current.IsEnabled -or !$close.Current.IsEnabled) {
            throw 'Locked fixture must disable Maximize and keep Close enabled in UIA.'
        }
        $maxHit = Get-CenterHit $maximize 'Disabled Maximize'
        if ($maxHit -notin @(0,1,2)) { throw "Disabled Maximize returned an actionable native hit: $maxHit." }
    } else {
        $maxHit = Test-CenterHit $maximize 9 'Maximize'
    }
    $hits = [ordered]@{
        minimize = Test-CenterHit (Find-Part 'Minimize' 'Minimize') 8 'Minimize'
        maximize = $maxHit
        close = Test-CenterHit $close 20 'Close'
        search = Test-CenterHit $search 1 'Search input'
    }
    $searchBounds = $search.Current.BoundingRectangle
    $dragX = [int]($visible.L + [Math]::Max(12,[Math]::Round(20 * $dpi / 96.0)))
    $dragY = [int]($searchBounds.Top + $searchBounds.Height / 2)
    $hits.title = Hit $dragX $dragY
    if ($hits.title -ne 2) { throw 'Title did not return HTCAPTION outside its interactive slot.' }
    if (!$Passive -and !$Locked) {
        $stage = "write only the fixture Search UIA value"
        Assert-BackgroundFixture
        $value = $search.GetCurrentPattern([Windows.Automation.ValuePattern]::Pattern)
        $value.SetValue('AwA background input check')
        Assert-BackgroundFixture
        if ($value.Current.Value -cne 'AwA background input check') { throw 'Title Search ValuePattern did not round trip.' }
    }

    $stage = "read eight native resize hit targets"
    Assert-BackgroundFixture
    $band = [int][Math]::Max(20,[Math]::Ceiling(16 * $dpi / 96.0))
    $left = $raw.L..($raw.L+$band)
    $right = ($raw.R-1)..($raw.R-1-$band)
    $top = $raw.T..($raw.T+$band)
    $bottom = ($raw.B-1)..($raw.B-1-$band)
    $middleX = [int](($visible.L + $visible.R)/2)
    $middleY = [int](($visible.T + $visible.B)/2)
    if ($Locked) {
        $leftGrid = @(Sample-Band $left)
        $rightGrid = @(Sample-Band $right)
        $topGrid = @(Sample-Band $top)
        $bottomGrid = @(Sample-Band $bottom)
        $edgeSamples = (
            (Assert-NoResize $left @($middleY)) + (Assert-NoResize $right @($middleY)) +
            (Assert-NoResize @($middleX) $top) + (Assert-NoResize @($middleX) $bottom) +
            (Assert-NoResize $leftGrid $topGrid) + (Assert-NoResize $rightGrid $topGrid) +
            (Assert-NoResize $leftGrid $bottomGrid) + (Assert-NoResize $rightGrid $bottomGrid)
        )
        $results.Add([pscustomobject]@{
            test='Locked caption and input roles; no native resize hit at sampled edge/corner points'; passed=$true
            hits=$hits; edgeSamples=$edgeSamples; maximizeUiaEnabled=$false
            wsThickFrame=$false; wsMaximizeBox=$false; nativeStyle=$nativeStyle
        })
    } else {
        $resize = @(
            Test-Zone $left @($middleY) 10
            Test-Zone $right @($middleY) 11
            Test-Zone @($middleX) $top 12
            Test-Zone $left $top 13
            Test-Zone $right $top 14
            Test-Zone @($middleX) $bottom 15
            Test-Zone $left $bottom 16
            Test-Zone $right $bottom 17
        )
        $results.Add([pscustomobject]@{ test='Caption, input, drag-region, and eight resize hit tests'; passed=$true; hits=$hits; resize=$resize })
    }

    Assert-BackgroundFixture
    $stage = "inspect known fixture system menu without opening it"
    Assert-BackgroundFixture
    $menu = $win::GetSystemMenu($h,$false)
    if ($menu -eq [IntPtr]::Zero) { throw 'System menu unavailable.' }
    if ($Locked) {
        if ($win::GetMenuState($menu,0xF060,0) -eq [uint32]::MaxValue) {
            throw 'Locked fixture is missing the native Close system-menu command.'
        }
        $results.Add([pscustomobject]@{ test='Locked system menu retains Close; menu not opened'; passed=$true })
        if (!$Passive) {
            $stage = "invoke the locked fixture Close button"
            Invoke-Part 'Close' 'Close'
            if (!$p.WaitForExit(4500)) { throw 'The locked fixture did not close via its caption button.' }
            $results.Add([pscustomobject]@{ test='Actual locked-window Close'; passed=$true })
        }
    } else {
        foreach ($cmd in @(0xF000,0xF010,0xF020,0xF030,0xF060,0xF120)) {
            if ($win::GetMenuState($menu,[uint32]$cmd,0) -eq [uint32]::MaxValue) {
                throw "Required native system menu command is absent: $cmd."
            }
        }
        $results.Add([pscustomobject]@{ test='System menu contains standard commands; menu not opened'; passed=$true })
    }

    if ($Passive -or $Locked) {
        if ($Passive) {
            $stage = "finish passive fixture observations"
            Assert-BackgroundFixture
        }
        $mode = if ($Passive) { 'Passive' } else { 'Active' }
        $variant = if ($Locked) { 'Locked' } else { 'Resizable' }
        [pscustomobject]@{ title=$caption; build=$Build; mode=$mode; window=$variant; dpi=$dpi; results=$results; notTested=$notTested } |
            ConvertTo-Json -Depth 7
        return
    }

    $stage = "invoke the fixture Maximize button"
    Invoke-Part 'Maximize' 'Maximize'
    Wait-Until { (Is-Owned $h) -and $win::IsZoomed($h) } 'The fixture did not maximize.'
    $stage = "verify and invoke the fixture Restore button"
    [void](Test-CenterHit (Find-Part 'Maximize' 'Restore') 9 'Restore')
    Invoke-Part 'Maximize' 'Restore'
    Wait-Until { (Is-Owned $h) -and !$win::IsZoomed($h) -and !$win::IsIconic($h) } 'The fixture did not restore.'
    $stage = "invoke the fixture Minimize button"
    Invoke-Part 'Minimize' 'Minimize'
    Wait-Until { (Is-Owned $h) -and $win::IsIconic($h) } 'The fixture did not minimize.'
    Assert-BackgroundFixture
    $stage = "request fixture-only nonactivating restore"
    if (!$win::ShowWindowAsync($h,4)) { throw 'Could not request nonactivating restore of the fixture.' }
    Wait-Until { (Is-Owned $h) -and !$win::IsIconic($h) -and !$win::IsZoomed($h) } 'The fixture did not leave minimized state.'
    Assert-BackgroundFixture
    $results.Add([pscustomobject]@{ test='Actual maximize, restore, minimize and nonactivating restore'; passed=$true })

    $stage = "resize only the fixture to its minimum width"
    $client = New-Object 'AwAChromeAcceptanceWin32+Rect'
    if (!$win::GetWindowRect($h,[ref]$raw) -or !$win::GetClientRect($h,[ref]$client)) { throw 'Cannot measure restored client width.' }
    $extra = [Math]::Max(0,($raw.R-$raw.L)-($client.R-$client.L))
    $minClient = [int][Math]::Ceiling(330*$dpi/96.0)
    # NOACTIVATE | NOZORDER | NOMOVE: request only the known test window's minimum width.
    if (!$win::SetWindowPos($h,[IntPtr]::Zero,0,0,$minClient+$extra,$raw.B-$raw.T,0x16)) { throw 'Scoped fixture resize failed.' }
    Start-Sleep -Milliseconds 350
    Assert-BackgroundFixture
    if (!$win::GetClientRect($h,[ref]$client) -or [Math]::Abs(($client.R-$client.L)-$minClient) -gt 4) {
        throw 'Fixture did not reach its requested minimum width.'
    }
    [void](Test-CenterHit (Find-Part 'Maximize' 'Maximize') 9 'Minimum-width Maximize')
    [void](Test-CenterHit (Find-Part 'Close' 'Close') 20 'Minimum-width Close')
    $stage = "invoke the fixture Close button"
    Invoke-Part 'Close' 'Close'
    if (!$p.WaitForExit(4500)) { throw 'The scoped caption Close did not terminate the fixture.' }
    $results.Add([pscustomobject]@{ test='Native hit targets and actual Close at the fixture minimum'; passed=$true; clientWidth=$client.R-$client.L })
    [pscustomobject]@{ title=$caption; build=$Build; mode='Active'; dpi=$dpi; results=$results; notTested=$notTested } | ConvertTo-Json -Depth 7
}
finally {
    # Only close our exact fixture, using its own HWND. Never force-kill or search by name.
    if ($h -ne [IntPtr]::Zero -and (Is-Owned $h)) {
        [void]$win::PostMessage($h,0x10,[IntPtr]::Zero,[IntPtr]::Zero)
        if (!$p.WaitForExit(3000)) { Write-Warning 'Exact fixture did not close itself; no further action taken.' }
    }
    [void]$win::SetThreadDpiAwarenessContext($oldDpi)
    if ($p) { $p.Dispose() }
}
