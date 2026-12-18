[CmdletBinding()]
param()
$ErrorActionPreference = 'Stop'
$repo = (Resolve-Path (Join-Path $PSScriptRoot '..')).Path
if (-not [string]::Equals($repo,'D:\AwA.FluentUI',[StringComparison]::OrdinalIgnoreCase)) {
    throw 'This check is restricted to the approved D:\AwA.FluentUI project clone.'
}

function Require-OrdinaryPath([string]$path) {
    for ($current = $path; $current; $current = Split-Path -Parent $current) {
        if ((Get-Item -LiteralPath $current).Attributes -band [IO.FileAttributes]::ReparsePoint) {
            throw 'Reparse point refused before reading any fixture bytes.'
        }
    }
}
$exe = Join-Path $repo 'samples\AwA.FluentUI.Avalonia.Gallery\bin\Release\net10.0\AwA.FluentUI.Avalonia.Gallery.exe'
$ascii = Join-Path $repo 'artifacts\media-picker-acceptance\20261217-203556-600\picker-sample.wmv'
$unicodeDir = Join-Path $repo 'artifacts\media-reserved-name-tests'
Require-OrdinaryPath $exe
Require-OrdinaryPath $ascii
Require-OrdinaryPath $unicodeDir
$unicodeMatches = @(Get-ChildItem -LiteralPath $unicodeDir -File |
    Where-Object { $_.Name -like '*#%23.wmv' -and $_.Name -match '[^\x00-\x7F]' })
if ($unicodeMatches.Count -ne 1) { throw 'Expected one pre-generated Unicode WMV with the reserved-name fixture suffix.' }
$unicode = $unicodeMatches[0].FullName
$allowed = @($ascii, $unicode)
$proof = 'E11F335F56D6DF371F10DFDBADA6BB55BBEB80324F0800096C2F4BAE439BDDFD'
foreach ($path in $allowed) {
    if ((Get-Item -LiteralPath $path).Attributes -band [IO.FileAttributes]::ReparsePoint) { throw 'Fixture symlink refused.' }
    if ((Get-FileHash -LiteralPath $path -Algorithm SHA256).Hash -ne $proof) { throw 'Fixture content is not approved.' }
}

Add-Type -AssemblyName UIAutomationClient,UIAutomationTypes
if (-not ('AwAAvaloniaPickerFixtureNative' -as [type])) {
Add-Type @'
using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Text;
public static class AwAAvaloniaPickerFixtureNative
{
    private delegate bool EnumProc(IntPtr hwnd, IntPtr parameter);
    [DllImport("user32")] private static extern bool EnumWindows(EnumProc callback, IntPtr unused);
    [DllImport("user32")] private static extern bool EnumChildWindows(IntPtr hwnd, EnumProc callback, IntPtr unused);
    [DllImport("user32")] private static extern IntPtr GetWindow(IntPtr hwnd, uint command);
    [DllImport("user32")] private static extern IntPtr GetAncestor(IntPtr hwnd, uint command);
    [DllImport("user32")] private static extern bool IsWindowVisible(IntPtr hwnd);
    [DllImport("user32")] private static extern int GetDlgCtrlID(IntPtr hwnd);
    [DllImport("user32")] private static extern IntPtr GetDlgItem(IntPtr hwnd, int id);
    [DllImport("user32")] private static extern uint GetWindowThreadProcessId(IntPtr hwnd, out uint pid);
    [DllImport("user32", CharSet=CharSet.Unicode)] private static extern int GetClassName(IntPtr hwnd, StringBuilder value, int capacity);
    [DllImport("user32", CharSet=CharSet.Unicode)] private static extern IntPtr SendMessageTimeout(IntPtr hwnd, uint msg, IntPtr w, string l, uint flags, uint timeout, out IntPtr result);
    [DllImport("user32")] private static extern bool PostMessage(IntPtr hwnd, uint msg, IntPtr w, IntPtr l);

    public static bool Owns(IntPtr hwnd, int pid)
    {
        uint owner;
        return hwnd != IntPtr.Zero && GetWindowThreadProcessId(hwnd, out owner) != 0 && owner == (uint)pid;
    }

    private static string ClassName(IntPtr hwnd)
    {
        var value = new StringBuilder(256);
        GetClassName(hwnd, value, value.Capacity);
        return value.ToString();
    }

    public static bool IsCandidate(IntPtr hwnd, IntPtr parent, int pid)
    {
        return Owns(hwnd, pid) && IsWindowVisible(hwnd) && ClassName(hwnd) == "#32770" &&
            (GetWindow(hwnd, 4) == parent || GetAncestor(hwnd, 3) == parent);
    }

    public static IntPtr[] Dialogs(IntPtr parent, int pid)
    {
        var results = new List<IntPtr>();
        EnumWindows((hwnd, unused) => {
            if (IsCandidate(hwnd, parent, pid)) results.Add(hwnd);
            return true;
        }, IntPtr.Zero);
        return results.ToArray();
    }

    public static bool SetFilename(IntPtr dialog, IntPtr parent, int pid, string file)
    {
        if (!IsCandidate(dialog, parent, pid)) return false;
        var edits = new HashSet<IntPtr>();
        EnumChildWindows(dialog, (combo, unused) => {
            if (!Owns(combo, pid) || GetDlgCtrlID(combo) != 1148) return true;
            if (ClassName(combo) == "Edit") edits.Add(combo);
            EnumChildWindows(combo, (edit, inner) => {
                if (Owns(edit, pid) && ClassName(edit) == "Edit") edits.Add(edit);
                return true;
            }, IntPtr.Zero);
            return true;
        }, IntPtr.Zero);
        if (edits.Count != 1) return false;
        foreach (var edit in edits)
        {
            IntPtr changed;
            return SendMessageTimeout(edit, 0x000C, IntPtr.Zero, file, 2, 1000, out changed) != IntPtr.Zero &&
                changed != IntPtr.Zero; // WM_SETTEXT to the exact verified filename edit; no global input.
        }
        return false;
    }

    public static bool ClickDialogButton(IntPtr dialog, IntPtr parent, int pid, int buttonId)
    {
        if (!IsCandidate(dialog, parent, pid) || (buttonId != 1 && buttonId != 2)) return false;
        var button = GetDlgItem(dialog, buttonId);
        return Owns(button, pid) && ClassName(button) == "Button" &&
            PostMessage(button, 0x00F5, IntPtr.Zero, IntPtr.Zero);
    }
}
'@
}

$windowTitle = 'AwA Avalonia Muted Picker Acceptance'
$pickerTitle = 'Choose approved muted video'
$winapp = (Get-Command winapp -ErrorAction Stop).Source
$session = $null
$handle = [IntPtr]::Zero
$root = $null

function Wait-For([scriptblock]$probe, [string]$failure, [int]$milliseconds = 8000) {
    $clock = [Diagnostics.Stopwatch]::StartNew()
    do {
        $result = & $probe
        if ($result) { return $result }
        Start-Sleep -Milliseconds 100
    } while ($clock.ElapsedMilliseconds -lt $milliseconds)
    throw $failure
}

function By-Id([string]$id) {
    $condition = [Windows.Automation.PropertyCondition]::new([Windows.Automation.AutomationElement]::AutomationIdProperty,$id)
    $item = $root.FindFirst([Windows.Automation.TreeScope]::Descendants,$condition)
    if ($item -and $item.Current.ProcessId -eq $session.Id) { return $item }
    return $null
}

function Text-ById([string]$id) {
    $item = By-Id $id
    if ($item) { return [string]$item.Current.Name }
    return $null
}

function Verified-Button([string]$id, [string]$name) {
    $button = By-Id $id
    if (-not $button -or $button.Current.Name -cne $name -or
        $button.Current.ControlType -ne [Windows.Automation.ControlType]::Button -or -not $button.Current.IsEnabled) {
        throw "Could not verify the owned '$name' button."
    }
    return $button
}

function Invoke-Transport([string]$id, [string]$name) {
    (Verified-Button $id $name).GetCurrentPattern([Windows.Automation.InvokePattern]::Pattern).Invoke()
}

function Capture-Dialog {
    $dialogs = @([AwAAvaloniaPickerFixtureNative]::Dialogs($handle,$session.Id))
    if ($dialogs.Count -gt 1) { throw 'More than one owned native dialog; refusing interaction.' }
    if ($dialogs.Count -ne 1) { return $null }
    $dialog = [Windows.Automation.AutomationElement]::FromHandle($dialogs[0])
    if ($dialog.Current.ProcessId -ne $session.Id -or $dialog.Current.Name -cne $pickerTitle) {
        throw 'Unexpected native dialog identity; refusing interaction.'
    }
    return $dialogs[0]
}

function Choose-Video([string]$path = '') {
    [void](Verified-Button 'AcceptancePickerOpen' 'Open approved video')
    if ($path -and $path -cnotin $allowed) { throw 'Refusing to enter an unapproved filename.' }
    # Invoke in a separate process so even a synchronous native modal wait cannot block this controller.
    $invoke = Start-Process -WindowStyle Hidden -FilePath $winapp -ArgumentList @(
        'ui','invoke','"Open approved video"','--action','invoke','-w',"$($handle.ToInt64())",'--on','local') -PassThru
    $dialog = Wait-For { Capture-Dialog } 'The scoped Gallery did not open an owned native file picker.'
    if ($path -and -not [AwAAvaloniaPickerFixtureNative]::SetFilename($dialog,$handle,$session.Id,$path)) {
        throw 'Cannot verify the native filename field.'
    }
    $button = if ($path) { 1 } else { 2 }
    if (-not [AwAAvaloniaPickerFixtureNative]::ClickDialogButton($dialog,$handle,$session.Id,$button)) {
        throw 'Cannot verify the native Open or Cancel button.'
    }
    [void](Wait-For { -not [AwAAvaloniaPickerFixtureNative]::IsCandidate($dialog,$handle,$session.Id) } 'Native dialog did not close.')
    if (-not $invoke.WaitForExit(2500) -or $invoke.ExitCode -ne 0) { throw 'Scoped UIA open invocation failed.' }
}

function Position {
    $condition = [Windows.Automation.PropertyCondition]::new([Windows.Automation.AutomationElement]::NameProperty,'Video position')
    $item = $root.FindFirst([Windows.Automation.TreeScope]::Descendants,$condition)
    $range = $null
    if (-not $item -or $item.Current.ProcessId -ne $session.Id -or
        -not $item.TryGetCurrentPattern([Windows.Automation.RangeValuePattern]::Pattern,[ref]$range)) { return $null }
    return [double]$range.Current.Value
}

function Play-And-VerifyMuted {
    Invoke-Transport 'AcceptancePlayerPlay' 'Play'
    $a = Wait-For { $pos=Position; if ($pos -gt 0.04) { $pos } } 'No initial video progress.'
    $b = Wait-For { $pos=Position; if ($pos -gt ($a+0.13)) { $pos } } 'The same video did not advance.'
    [void](Wait-For { (Text-ById 'AcceptancePlayerStatus') -match ' A/V engine, muted$' } 'No frame reported the muted A/V engine.')
    return [double]$b
}

try {
    $session = Start-Process -WindowStyle Hidden -FilePath $exe -ArgumentList @('--accept-muted-player-picker',('"{0}"' -f $ascii)) -PassThru
    $handle = Wait-For {
        $session.Refresh()
        if ($session.HasExited) { throw "Fixture process exited with status $($session.ExitCode)." }
        if ($session.MainWindowTitle -ceq $windowTitle -and $session.MainWindowHandle) { $session.MainWindowHandle }
    } 'No window with the exact restricted picker title.'
    if (-not [AwAAvaloniaPickerFixtureNative]::Owns($handle,$session.Id) -or
        -not [string]::Equals($session.Path,$exe,[StringComparison]::OrdinalIgnoreCase)) { throw 'Fixture owner mismatch.' }
    $root = [Windows.Automation.AutomationElement]::FromHandle($handle)
    if ($root.Current.ProcessId -ne $session.Id -or $root.Current.Name -cne $windowTitle) { throw 'Fixture automation root mismatch.' }
    [void](Wait-For { (Text-ById 'AcceptancePickerStatus') -ceq 'Initial fixture ready. Audio is muted.' } 'Initial muted clip failed to load.')

    Choose-Video $ascii
    $asciiSelection = 'Selection 2: '+[IO.Path]::GetFileName($ascii)
    [void](Wait-For { (Text-ById 'AcceptancePickerSelection') -ceq $asciiSelection } 'ASCII file picker selection was not committed.')
    $asciiPosition = Play-And-VerifyMuted
    Invoke-Transport 'AcceptancePlayerPause' 'Pause'
    Start-Sleep -Milliseconds 300
    $pause = Position
    if ($null -eq $pause -or $pause -lt $asciiPosition) { throw 'Could not establish the paused playback position.' }

    Choose-Video
    [void](Wait-For { (Text-ById 'AcceptancePickerStatus') -ceq 'Picker canceled. Selected video kept.' } 'Cancellation was not reported.')
    $afterCancel = Position
    if ((Text-ById 'AcceptancePickerSelection') -cne $asciiSelection -or
        $null -eq $afterCancel -or [Math]::Abs($afterCancel-$pause) -gt 0.035) {
        throw 'Native Cancel replaced the selected session or moved the paused playhead.'
    }

    Choose-Video $unicode
    $unicodeSelection = 'Selection 3: '+[IO.Path]::GetFileName($unicode)
    [void](Wait-For { (Text-ById 'AcceptancePickerSelection') -ceq $unicodeSelection } 'Unicode/reserved fixture was not committed.')
    $unicodePosition = Play-And-VerifyMuted
    [ordered]@{
        processId = $session.Id; windowTitle = $windowTitle; nativeClass = '#32770'
        asciiSelection = $asciiSelection; asciiPosition = $asciiPosition
        canceledSelectionKept = $true; pausedBeforeCancel = $pause; pausedAfterCancel = $afterCancel
        unicodeSelection = $unicodeSelection; unicodePosition = $unicodePosition
        muted = $true; physicalInputSent = $false
    } | ConvertTo-Json
}
finally {
    if ($session -and -not $session.HasExited -and $handle -ne [IntPtr]::Zero -and
        [AwAAvaloniaPickerFixtureNative]::Owns($handle,$session.Id)) {
        foreach ($dialog in [AwAAvaloniaPickerFixtureNative]::Dialogs($handle,$session.Id)) {
            try {
                $candidate = [Windows.Automation.AutomationElement]::FromHandle($dialog)
                if ($candidate.Current.ProcessId -eq $session.Id -and $candidate.Current.Name -ceq $pickerTitle) {
                    [void][AwAAvaloniaPickerFixtureNative]::ClickDialogButton($dialog,$handle,$session.Id,2)
                }
            } catch {}
        }
        [void]$session.CloseMainWindow()
        [void]$session.WaitForExit(4000)
    }
}

