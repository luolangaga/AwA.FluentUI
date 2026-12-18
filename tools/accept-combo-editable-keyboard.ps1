[CmdletBinding()]
param([switch]$Escape)
$ErrorActionPreference='Stop'
Push-Location (Split-Path -Parent $PSScriptRoot)
try {
    $exe=(Resolve-Path -LiteralPath 'artifacts/combo-editable-keyboard/AwA.FluentUI.Gallery.Desktop.exe').Path
    Add-Type -AssemblyName UIAutomationClient,UIAutomationTypes
    $p=Start-Process -FilePath $exe -WorkingDirectory (Split-Path -Parent $exe) -ArgumentList @('--parity-combo-editable-keyboard','--software') -WindowStyle Hidden -PassThru
    try {
        $win=$null
        for($i=0;$i -lt 48 -and !$win;$i++){
            Start-Sleep -Milliseconds 200
            $p.Refresh()
            if($p.HasExited){throw "Fixture exited early ($($p.ExitCode))."}
            if($p.MainWindowHandle -ne 0 -and $p.MainWindowTitle -ceq 'AwA.FluentUI Gallery' -and $p.Path -ieq $exe){
                $win=[Windows.Automation.AutomationElement]::FromHandle($p.MainWindowHandle)
            }
        }
        if(!$win -or $win.Current.ProcessId -ne $p.Id){throw 'Fixture ownership could not be verified.'}

        $scope=[Windows.Automation.TreeScope]::Descendants
        $processCondition=[Windows.Automation.PropertyCondition]::new([Windows.Automation.AutomationElement]::ProcessIdProperty,$p.Id)
        function ByType($type){
            $c=[Windows.Automation.PropertyCondition]::new([Windows.Automation.AutomationElement]::ControlTypeProperty,$type)
            $win.FindAll($scope,[Windows.Automation.AndCondition]::new($processCondition,$c))
        }
        function OwnedNodes {
            @($win.FindAll($scope,$processCondition))
        }
        function TreeSummary {
            (OwnedNodes | ForEach-Object { "$($_.Current.ControlType.ProgrammaticName):$($_.Current.Name)" }) -join ' | '
        }
        $edit=@()
        for($i=0;$i -lt 20 -and $edit.Count -ne 1;$i++){
            $edit=@(OwnedNodes | Where-Object {
                $probe=$null
                $_.TryGetCurrentPattern([Windows.Automation.ValuePattern]::Pattern,[ref]$probe) -and $probe.Current.Value -ceq '10'
            })
            if($edit.Count -ne 1){Start-Sleep -Milliseconds 150}
        }
        if($edit.Count -ne 1){throw "Expected one fixture edit, found $($edit.Count): $(TreeSummary)"}
        $edit=$edit[0]
        $exBefore=$null
        if(!$edit.TryGetCurrentPattern([Windows.Automation.ValuePattern]::Pattern,[ref]$exBefore) -or $exBefore.Current.Value -cne '10'){
            throw 'Expected fixture edit value 10 before arrow.'
        }

        $itemsBefore=@(ByType ([Windows.Automation.ControlType]::ListItem))
        if($itemsBefore.Count -ne 0){throw 'Fixture popup is not initially closed.'}

        function InvokeOwned([string]$label) {
            $buttonName=[Windows.Automation.PropertyCondition]::new([Windows.Automation.AutomationElement]::NameProperty,$label)
            $button=$win.FindFirst($scope,[Windows.Automation.AndCondition]::new($processCondition,$buttonName))
            if(!$button -or $button.Current.ControlType -ne [Windows.Automation.ControlType]::Button){throw "Owned replay button missing: $label."}
            ([Windows.Automation.InvokePattern]$button.GetCurrentPattern([Windows.Automation.InvokePattern]::Pattern)).Invoke()
        }
        if($Escape){
            InvokeOwned 'Replay Font Size Escape'
            $watch=[Diagnostics.Stopwatch]::StartNew()
            do{
                $draft=$exBefore.Current.Value
                if($draft -ceq '101'){break}
                Start-Sleep -Milliseconds 100
            }while($watch.ElapsedMilliseconds -lt 3600)
            if($draft -cne '101'){throw "Did not observe an actual draft 101: $draft"}
            $watch.Restart()
            do{
                $restored=$exBefore.Current.Value
                if($restored -ceq '10'){break}
                Start-Sleep -Milliseconds 100
            }while($watch.ElapsedMilliseconds -lt 6500)
            if($restored -cne '10'){throw "Escape did not restore 10: $restored"}
        }
        InvokeOwned 'Replay Font Size Up'
        $rows=@()
        for($i=0;$i -lt 24 -and $rows.Count -ne 14;$i++){
            Start-Sleep -Milliseconds 150
            $rows=@(ByType ([Windows.Automation.ControlType]::ListItem))
        }
        if($rows.Count -ne 14){throw "Expected all 14 options; observed $($rows.Count): $(TreeSummary)"}
        $expected='8,9,10,11,12,14,16,18,20,24,28,36,48,72'
        $actual=($rows | ForEach-Object {$_.Current.Name}) -join ','
        if($expected -cne $actual){throw "Fonts out of order: $actual"}
        $editRect=$edit.Current.BoundingRectangle
        $lastRect=$rows[-1].Current.BoundingRectangle
        if($lastRect.Height -le 0 -or $lastRect.Bottom -gt $editRect.Top + 2){throw 'Popup did not settle above the editable box.'}
        if($exBefore.Current.Value -cne '10'){throw 'Up committed an unintended changed value.'}
        $selected=$null
        if($rows[2].TryGetCurrentPattern([Windows.Automation.SelectionItemPattern]::Pattern,[ref]$selected) -and !$selected.Current.IsSelected){
            throw 'Initial row 10 lost selection.'
        }
        [ordered]@{
            initialRows=$itemsBefore.Count; expandedRows=$rows.Count; order=$actual; escapeTest=[bool]$Escape; draft=$draft; restored=$restored
            editValue=$exBefore.Current.Value; above=$true
            editTop=$editRect.Top; lastRowBottom=$lastRect.Bottom; routedAppInput=$true
        } | ConvertTo-Json -Compress
    }
    finally {
        $p.Refresh()
        if(!$p.HasExited -and $p.Path -ieq $exe){Stop-Process -Id $p.Id -ErrorAction SilentlyContinue}
        $p.Dispose()
    }
}
finally {Pop-Location}
