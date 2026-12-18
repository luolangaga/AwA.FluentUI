$ErrorActionPreference='Stop'
$exe=(Resolve-Path 'samples/AwA.FluentUI.Avalonia.Gallery/bin/Release/net10.0/AwA.FluentUI.Avalonia.Gallery.exe').Path
Add-Type -AssemblyName UIAutomationClient,UIAutomationTypes
$p=Start-Process -FilePath $exe -ArgumentList '--parity-awa-pager-control' -WindowStyle Hidden -PassThru
try{
    $root=[Windows.Automation.AutomationElement]::RootElement
    $name=[Windows.Automation.AutomationElement]::NameProperty
    $pidProp=[Windows.Automation.AutomationElement]::ProcessIdProperty
    $all=[Windows.Automation.TreeScope]::Descendants
    $known=[Windows.Automation.AndCondition]::new(
        [Windows.Automation.PropertyCondition]::new($name,'AwA Avalonia Pager Control Acceptance'),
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

    $group=Find-FixtureName 'Message pagination'
    if(!$group -or $group.Current.ControlType -ne [Windows.Automation.ControlType]::Group){throw 'Missing named pager Group'}
    function Assert-Page([int]$n) {
        $e=Find-FixtureName "Message page $n of 40"
        if(!$e){throw "Pagination did not display page $n"}
        $b=Find-FixtureName "Page $n"
        if(!$b -or $b.Current.HelpText -ne 'Current page'){throw "Current page is not marked to UIA: $n"}
    }
    Assert-Page 7
    Invoke-FixtureButton 'Next page'
    Assert-Page 8
    Invoke-FixtureButton 'Last page'
    Assert-Page 40
    if((Find-FixtureName 'Next page').Current.IsEnabled){throw 'Next not disabled on last page'}
    Invoke-FixtureButton 'First page'
    Assert-Page 1
    if((Find-FixtureName 'Previous page').Current.IsEnabled){throw 'Previous not disabled on first page'}
    Invoke-FixtureButton 'Page 2'
    Assert-Page 2
    Invoke-FixtureButton 'Previous page'
    Assert-Page 1
    [pscustomobject]@{Group=$group.Current.Name;Pages=@(7,8,40,1,2,1);BoundaryButtons=$true;CurrentPageHelpText=$true} | ConvertTo-Json -Compress
}finally{
  if(!$p.HasExited -and $p.Path -eq $exe){[void]$p.CloseMainWindow();if(!$p.WaitForExit(5000)){Stop-Process -Id $p.Id}}
}