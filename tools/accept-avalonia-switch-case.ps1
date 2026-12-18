$ErrorActionPreference='Stop'
$exe=(Resolve-Path 'samples/AwA.FluentUI.Avalonia.Gallery/bin/Release/net10.0/AwA.FluentUI.Avalonia.Gallery.exe').Path
Add-Type -AssemblyName UIAutomationClient,UIAutomationTypes
$p=Start-Process -FilePath $exe -ArgumentList '--parity-awa-switch-case' -WindowStyle Hidden -PassThru
try{
    $root=[Windows.Automation.AutomationElement]::RootElement
    $name=[Windows.Automation.AutomationElement]::NameProperty
    $pidProp=[Windows.Automation.AutomationElement]::ProcessIdProperty
    $all=[Windows.Automation.TreeScope]::Descendants
    $known=[Windows.Automation.AndCondition]::new(
        [Windows.Automation.PropertyCondition]::new($name,'AwA Avalonia Switch Case Acceptance'),
        [Windows.Automation.PropertyCondition]::new($pidProp,$p.Id))
    $w=$null
    for($i=0;$i -lt 32 -and !$w;$i++){Start-Sleep -Milliseconds 250;$w=$root.FindFirst([Windows.Automation.TreeScope]::Children,$known)}
    if(!$w -or $p.Path -ne $exe -or $w.Current.NativeWindowHandle -eq 0){throw 'Owned case fixture not found'}
    function Find-FixtureName([string]$label) {
        $w.FindFirst($all,[Windows.Automation.AndCondition]::new(
            [Windows.Automation.PropertyCondition]::new($name,$label),
            [Windows.Automation.PropertyCondition]::new($pidProp,$p.Id)))
    }
    function Invoke-FixtureButton([string]$label) {
        $e=Find-FixtureName $label
        if(!$e){throw "No fixture button $label"}
        ([Windows.Automation.InvokePattern]$e.GetCurrentPattern([Windows.Automation.InvokePattern]::Pattern)).Invoke()
        Start-Sleep -Milliseconds 270
    }
    function Assert-Branch([string]$expected){
        foreach($label in @('Online case #1','Online case #2','Offline case','Waiting for confirmation')){
            $detected=$null -ne (Find-FixtureName $label)
            if($detected -ne ($label -eq $expected)){throw "Branch visibility: expected $expected but $label availability was $detected"}
        }
    }
    Assert-Branch 'Online case #1'
    Invoke-FixtureButton 'Show offline'
    Assert-Branch 'Offline case'
    $edit=[Windows.Automation.ValuePattern](Find-FixtureName 'Offline case').GetCurrentPattern([Windows.Automation.ValuePattern]::Pattern)
    $edit.SetValue('Offline draft retained')
    Invoke-FixtureButton 'Show fallback'
    Assert-Branch 'Waiting for confirmation'
    Invoke-FixtureButton 'Show offline'
    Assert-Branch 'Offline case'
    $edit=[Windows.Automation.ValuePattern](Find-FixtureName 'Offline case').GetCurrentPattern([Windows.Automation.ValuePattern]::Pattern)
    if($edit.Current.Value -ne 'Offline draft retained'){throw 'Retained editor lost text'}
    Invoke-FixtureButton 'Show online'
    Assert-Branch 'Online case #2'
    [pscustomobject]@{Visible='Online case #2';Default='Waiting for confirmation';RetainedEdit=$true;OnlyOneBranch=$true} | ConvertTo-Json -Compress
}finally{
  if(!$p.HasExited -and $p.Path -eq $exe){[void]$p.CloseMainWindow();if(!$p.WaitForExit(5000)){Stop-Process -Id $p.Id}}
}