[CmdletBinding()]
param()
$ErrorActionPreference='Stop'
Push-Location (Split-Path -Parent $PSScriptRoot)
try {
    $exe=(Resolve-Path -LiteralPath 'artifacts/avalonia-swipe-content-50/AwA.FluentUI.Avalonia.Gallery.exe').Path
    Add-Type -AssemblyName UIAutomationClient,UIAutomationTypes
    $p=Start-Process -FilePath $exe -ArgumentList '--parity-awa-combo-editable-keyboard' -WorkingDirectory (Split-Path -Parent $exe) -WindowStyle Hidden -PassThru
    try {
        $w=$null
        for($i=0;$i -lt 45 -and !$w;$i++){
            Start-Sleep -Milliseconds 200
            $p.Refresh()
            if($p.HasExited){throw 'Owned fixture exited.'}
            if($p.MainWindowTitle -ceq 'AwA Avalonia Combo Appearance Acceptance' -and $p.MainWindowHandle -ne 0 -and $p.Path -ieq $exe){
                $w=[Windows.Automation.AutomationElement]::FromHandle($p.MainWindowHandle)
            }
        }
        if(!$w -or $w.Current.ProcessId -ne $p.Id){throw 'Owned editable Combo fixture not found.'}
        $scope=[Windows.Automation.TreeScope]::Descendants
        $name=[Windows.Automation.AutomationElement]::NameProperty
        $owner=[Windows.Automation.PropertyCondition]::new([Windows.Automation.AutomationElement]::ProcessIdProperty,$p.Id)
        function Find-Owned($property,[string]$value) {
            $c=[Windows.Automation.PropertyCondition]::new($property,$value)
            $w.FindFirst($scope,[Windows.Automation.AndCondition]::new($owner,$c))
        }
        $combo=Find-Owned ([Windows.Automation.AutomationElement]::AutomationIdProperty) 'AwAComboAppearanceFontSize'
        if(!$combo){throw 'Could not locate the owned Font Size fixture.'}
        $expanded=[Windows.Automation.ExpandCollapsePattern]$combo.GetCurrentPattern([Windows.Automation.ExpandCollapsePattern]::Pattern)
        if($expanded.Current.ExpandCollapseState -ne [Windows.Automation.ExpandCollapseState]::Collapsed){throw 'Fixture did not start collapsed.'}
        $button=Find-Owned $name 'Replay Font Size Up'
        if(!$button -or $button.Current.ControlType -ne [Windows.Automation.ControlType]::Button){throw 'Owned replay button unavailable.'}
        ([Windows.Automation.InvokePattern]$button.GetCurrentPattern([Windows.Automation.InvokePattern]::Pattern)).Invoke()
        $desired='Arrow Up: open True; value 10; rows 14; above True; index 2'
        $observed=''
        for($i=0;$i -lt 30;$i++){
            Start-Sleep -Milliseconds 150
            if(Find-Owned $name $desired){$observed=$desired;break}
        }
        if(!$observed -or $expanded.Current.ExpandCollapseState -ne [Windows.Automation.ExpandCollapseState]::Expanded){
            $details=$w.FindAll($scope,$owner) | Where-Object {$_.Current.Name -like 'Arrow Up*'} | ForEach-Object {$_.Current.Name}
            throw "Arrow replay did not expand the 14-row list above Font Size 10: $details"
        }
        [ordered]@{windowsUiaExpanded=$true;rows=14;value='10';selectedIndex=2;above=$true;appRouted=$true} | ConvertTo-Json -Compress
    } finally {
        $p.Refresh()
        if(!$p.HasExited -and $p.Path -ieq $exe){[void]$p.CloseMainWindow();if(!$p.WaitForExit(5000)){Stop-Process -Id $p.Id -ErrorAction SilentlyContinue}}
        $p.Dispose()
    }
} finally {Pop-Location}
