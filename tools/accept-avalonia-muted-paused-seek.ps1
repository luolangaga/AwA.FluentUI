[CmdletBinding()]
param()
$ErrorActionPreference='Stop'
$repo=(Resolve-Path -LiteralPath (Join-Path $PSScriptRoot '..')).Path
$exe=(Resolve-Path -LiteralPath (Join-Path $repo 'artifacts/avalonia-swipe-content-50/AwA.FluentUI.Avalonia.Gallery.exe')).Path
$file=(Resolve-Path -LiteralPath (Join-Path $repo 'artifacts/media-picker-acceptance/20261217-203556-600/picker-sample.wmv')).Path
if((Get-FileHash -LiteralPath $file -Algorithm SHA256).Hash -cne 'E11F335F56D6DF371F10DFDBADA6BB55BBEB80324F0800096C2F4BAE439BDDFD'){throw 'Unapproved media fixture.'}
$fixtureTitle='AwA Avalonia Muted Player Acceptance'
Add-Type -AssemblyName UIAutomationClient,UIAutomationTypes
$p=Start-Process -FilePath $exe -WorkingDirectory (Split-Path -Parent $exe) -ArgumentList @('--accept-muted-player',('"{0}"' -f $file)) -WindowStyle Hidden -PassThru
try {
    $w=$null
    for($i=0;$i -lt 45 -and !$w;$i++){
        Start-Sleep -Milliseconds 150
        $p.Refresh()
        if($p.HasExited){throw "Muted fixture exited early ($($p.ExitCode))."}
        if($p.Path -ieq $exe -and $p.MainWindowHandle -ne 0 -and $p.MainWindowTitle -ceq $fixtureTitle){
            $w=[Windows.Automation.AutomationElement]::FromHandle($p.MainWindowHandle)
        }
    }
    if(!$w -or $w.Current.ProcessId -ne $p.Id -or $w.Current.Name -cne $fixtureTitle){throw 'Ownership of muted acceptance window not verified.'}
    $scope=[Windows.Automation.TreeScope]::Descendants
    $automationIdProperty=[Windows.Automation.AutomationElement]::AutomationIdProperty
    $owner=[Windows.Automation.PropertyCondition]::new([Windows.Automation.AutomationElement]::ProcessIdProperty,$p.Id)
    function Named($key){
        $c=[Windows.Automation.PropertyCondition]::new($automationIdProperty,$key)
        $w.FindFirst($scope,[Windows.Automation.AndCondition]::new($owner,$c))
    }
    function ReadStatus {
        $e=Named AcceptancePlayerStatus
        if($e){$e.Current.Name}
    }
    function InvokeOwned($id,$name){
        $b=Named $id
        if(!$b -or $b.Current.Name -cne $name -or !$b.Current.IsEnabled -or $b.Current.ControlType -ne [Windows.Automation.ControlType]::Button){
            throw "Owned muted fixture button not ready: $name."
        }
        ([Windows.Automation.InvokePattern]$b.GetCurrentPattern([Windows.Automation.InvokePattern]::Pattern)).Invoke()
    }
    $ready=$null
    for($i=0;$i -lt 55 -and !$ready;$i++){
        Start-Sleep -Milliseconds 100
        if((ReadStatus) -match 'A/V engine, muted$'){$ready=Named AcceptancePlayerPlay}
    }
    if(!$ready){throw "Muted engine did not enter Ready: $(ReadStatus)"}
    InvokeOwned AcceptancePlayerPlay Play
    Start-Sleep -Milliseconds 700
    InvokeOwned AcceptancePlayerPause Pause
    Start-Sleep -Milliseconds 200
    $before=ReadStatus
    Start-Sleep -Milliseconds 450
    $paused=ReadStatus
    if($before -cne $paused -or $paused -notmatch '^[0-3][.,][0-9]+s .*A/V engine, muted$'){throw "No stable pre-seek paused video: $before -> $paused"}
    InvokeOwned AcceptancePlayerSkipToFour 'Skip to 4 seconds'
    $watch=[Diagnostics.Stopwatch]::StartNew()
    $after=''
    do{
        Start-Sleep -Milliseconds 140
        $after=ReadStatus
    }until($after -match '^4[.,][0-2][0-9]s .*A/V engine, muted$' -or $watch.ElapsedMilliseconds -gt 6200)
    $ms=$watch.ElapsedMilliseconds
    Start-Sleep -Milliseconds 450
    $steady=ReadStatus
    $passed=$after -match '^4[.,][0-2][0-9]s .*A/V engine, muted$' -and $after -ceq $steady
    [ordered]@{passed=$passed;paused=$paused;afterSeek=$after;afterMorePause=$steady;elapsedMs=$ms;resumed=$false} | ConvertTo-Json -Compress
    if(!$passed){exit 1}
}
finally {
    $p.Refresh()
    if(!$p.HasExited -and $p.Path -ieq $exe){[void]$p.CloseMainWindow();if(!$p.WaitForExit(5500)){Stop-Process -Id $p.Id -ErrorAction SilentlyContinue}}
    $p.Dispose()
}
