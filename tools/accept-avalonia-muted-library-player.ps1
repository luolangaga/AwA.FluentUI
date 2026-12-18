[CmdletBinding()]
param([ValidateSet('Isolated','Preview51')][string]$Build='Isolated')
$ErrorActionPreference='Stop'
Push-Location (Split-Path -Parent $PSScriptRoot)
try {
    $relative=if($Build -eq 'Preview51'){
        'artifacts/avalonia-continuity-51/AwA.FluentUI.Avalonia.Gallery.exe'
    }else{
        'artifacts/avalonia-muted-library-fixed/bin/AwA.FluentUI.Avalonia.Gallery/release/AwA.FluentUI.Avalonia.Gallery.exe'
    }
    $exe=(Resolve-Path -LiteralPath $relative).Path
    $sample=(Resolve-Path -LiteralPath 'artifacts/media-picker-acceptance/20261217-203556-600/picker-sample.wmv').Path
    if((Get-FileHash -LiteralPath $sample -Algorithm SHA256).Hash -cne 'E11F335F56D6DF371F10DFDBADA6BB55BBEB80324F0800096C2F4BAE439BDDFD'){throw 'Only the approved muted project WMV is permitted.'}
    $title='AwA Avalonia Muted Library Player Acceptance'
    Add-Type -AssemblyName UIAutomationClient,UIAutomationTypes
    $p=Start-Process -FilePath $exe -WorkingDirectory (Split-Path -Parent $exe) -WindowStyle Hidden -ArgumentList @('--accept-muted-player-library',('"{0}"' -f $sample)) -PassThru
    try {
        $w=$null
        for($i=0;$i -lt 90 -and !$w;$i++){
            Start-Sleep -Milliseconds 150
            $p.Refresh()
            if($p.HasExited){throw "Muted library fixture exited: $($p.ExitCode)"}
            if($p.MainWindowHandle -ne 0 -and $p.MainWindowTitle -ceq $title -and $p.Path -ieq $exe){
                $w=[Windows.Automation.AutomationElement]::FromHandle($p.MainWindowHandle)
            }
        }
        if(!$w -or $w.Current.ProcessId -ne $p.Id -or $w.Current.Name -cne $title){throw "Owned fixture not found: PID=$($p.Id), HWND=$($p.MainWindowHandle), title=$($p.MainWindowTitle), expectedExe=$($p.Path -ieq $exe), UIA=$($w.Current.Name)"}
        $scope=[Windows.Automation.TreeScope]::Descendants
        $idProperty=[Windows.Automation.AutomationElement]::AutomationIdProperty
        $owner=[Windows.Automation.PropertyCondition]::new([Windows.Automation.AutomationElement]::ProcessIdProperty,$p.Id)
        function ByOwnedId($key){
            $c=[Windows.Automation.PropertyCondition]::new($idProperty,$key)
            $w.FindFirst($scope,[Windows.Automation.AndCondition]::new($owner,$c))
        }
        function Status {
            $statusNode=ByOwnedId 'AcceptanceLibraryStatus'
            if($statusNode){ $statusNode.Current.Name }
        }
        function Wait-State($pattern,[int]$timeout=6500){
            $clock=[Diagnostics.Stopwatch]::StartNew()
            do{
                $value=Status
                if($value -match $pattern){return $value}
                Start-Sleep -Milliseconds 120
            }while($clock.ElapsedMilliseconds -lt $timeout)
            throw "Expected status '$pattern', found '$value'."
        }
        function Activate($key,$spoken) {
            $clock=[Diagnostics.Stopwatch]::StartNew()
            do{
                $b=ByOwnedId $key
                if($b -and $b.Current.Name -ceq $spoken -and $b.Current.IsEnabled -and $b.Current.ControlType -eq [Windows.Automation.ControlType]::Button){
                    ([Windows.Automation.InvokePattern]$b.GetCurrentPattern([Windows.Automation.InvokePattern]::Pattern)).Invoke()
                    return
                }
                Start-Sleep -Milliseconds 100
            }while($clock.ElapsedMilliseconds -lt 3000)
            throw "Owned enabled button '$spoken' ($key) not found. Status: $(Status)"
        }

        $ready=Wait-State '^Ready \| 0\.00s \| A/V engine, muted$'
        Activate 'AcceptanceLibraryPlayPause' 'Play'
        $playing=Wait-State '^Playing \| (?:0\.(?!00)[0-9]{2}|[1-9][0-9]*\.[0-9]{2})s \| A/V engine, muted$'
        Activate 'AcceptanceLibraryPlayPause' 'Pause'
        $paused=Wait-State '^Paused \| [0-9]+\.[0-9]+s \| A/V engine, muted$'
        if($paused -match '^Paused \| 4\.00s'){throw 'Pause already at target; cannot prove seek.'}
        Activate 'AcceptanceLibrarySeekToFour' 'Seek to 4 seconds'
        $located=Wait-State '^Paused \| 4\.00s \| A/V engine, muted$'
        Start-Sleep -Milliseconds 450
        if((Status) -cne $located){throw "Confirmed paused seek did not stay fixed: $(Status)"}
        Activate 'AcceptanceLibraryStop' 'Stop'
        $stopped=Wait-State '^Stopped \| 0\.00s \| A/V engine, muted$'
        [ordered]@{ready=$ready;playing=$playing;pausedBeforeSeek=$paused;locatedWithoutResume=$located;stopped=$stopped;approvedMuted=$true} | ConvertTo-Json -Compress
    } finally {
        $p.Refresh()
        if(!$p.HasExited -and $p.Path -ieq $exe){[void]$p.CloseMainWindow();if(!$p.WaitForExit(5500)){Stop-Process -Id $p.Id -ErrorAction SilentlyContinue}}
        $p.Dispose()
    }
}
finally {Pop-Location}
