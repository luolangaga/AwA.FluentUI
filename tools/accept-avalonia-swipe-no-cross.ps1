[CmdletBinding()]
param()
Push-Location (Split-Path -Parent $PSScriptRoot)
try {
    $ErrorActionPreference='Stop'
    $exe=(Resolve-Path 'artifacts/avalonia-swipe-cross-49/AwA.FluentUI.Avalonia.Gallery.exe').Path
    Add-Type -AssemblyName UIAutomationClient,UIAutomationTypes
    $p=Start-Process -FilePath $exe -ArgumentList '--parity-awa-swipe-cross' -WindowStyle Hidden -PassThru
    try {
        $w=$null
        for($i=0;$i -lt 45 -and !$w;$i++){
            Start-Sleep -Milliseconds 200
            $p.Refresh()
            if($p.HasExited){throw 'Owned fixture exited'}
            if($p.MainWindowTitle -ceq 'AwA Avalonia Swipe Appearance Acceptance' -and $p.MainWindowHandle -ne 0 -and $p.Path -eq $exe){
                $w=[Windows.Automation.AutomationElement]::FromHandle($p.MainWindowHandle)
            }
        }
        if(!$w -or $w.Current.ProcessId -ne $p.Id){throw 'Owned Swipe fixture not found'}
        function Find-Fixture([string]$label){
            $w.FindFirst([Windows.Automation.TreeScope]::Descendants,[Windows.Automation.AndCondition]::new(
                [Windows.Automation.PropertyCondition]::new([Windows.Automation.AutomationElement]::NameProperty,$label),
                [Windows.Automation.PropertyCondition]::new([Windows.Automation.AutomationElement]::ProcessIdProperty,$p.Id)))
        }
        function Invoke-Gesture([string]$name,[string]$expected){
            $b=Find-Fixture $name
            if(!$b){throw "Missing owned fixture action $name"}
            ([Windows.Automation.InvokePattern]$b.GetCurrentPattern([Windows.Automation.InvokePattern]::Pattern)).Invoke()
            for($i=0;$i -lt 40;$i++){
                Start-Sleep -Milliseconds 125
                if(Find-Fixture $expected){return}
            }
            $seen=@($w.FindAll([Windows.Automation.TreeScope]::Descendants,[Windows.Automation.PropertyCondition]::new([Windows.Automation.AutomationElement]::ProcessIdProperty,$p.Id))|ForEach-Object {$_.Current.Name}|Where-Object {$_ -like "Tray *" -or $_ -like "Trace:*"}); throw "No expected gesture result: $expected; observed $seen"
        }
        if(!(Find-Fixture 'Tray None; replay 0')){throw 'Wrong initial owned Swipe fixture'}
        Invoke-Gesture 'Open left tray' 'Tray Left; replay 0'
        if(!(Find-Fixture 'Accept') -or (Find-Fixture 'Archive right')){throw 'Wrong initial tray'}
        Invoke-Gesture 'Replay leftward drag' 'Tray None; replay 1'
        if((Find-Fixture 'Accept') -or (Find-Fixture 'Archive right')){throw 'First gesture must close without crossing'}
        Invoke-Gesture 'Replay leftward drag' 'Tray Right; replay 2'
        if((Find-Fixture 'Accept') -or !(Find-Fixture 'Archive right')){throw 'Second gesture did not open only opposite actions'}
        [pscustomobject]@{Opened='Left';First='None';Second='Right';OppositeActionVisible=$true;ScopedRoutedInput=$true}|ConvertTo-Json -Compress
    } finally {
        if(!$p.HasExited -and $p.Path -eq $exe){[void]$p.CloseMainWindow();if(!$p.WaitForExit(5000)){Stop-Process -Id $p.Id}}
    }
} finally { Pop-Location }
