$ErrorActionPreference='Stop'
$exe=(Resolve-Path 'samples/AwA.FluentUI.Avalonia.Gallery/bin/Release/net10.0/AwA.FluentUI.Avalonia.Gallery.exe').Path
Add-Type -AssemblyName UIAutomationClient,UIAutomationTypes
$p=Start-Process -FilePath $exe -ArgumentList '--parity-awa-annotated-scroll' -WindowStyle Hidden -PassThru
try{
    $root=[Windows.Automation.AutomationElement]::RootElement
    $name=[Windows.Automation.AutomationElement]::NameProperty
    $pidProp=[Windows.Automation.AutomationElement]::ProcessIdProperty
    $all=[Windows.Automation.TreeScope]::Descendants
    $known=[Windows.Automation.AndCondition]::new(
        [Windows.Automation.PropertyCondition]::new($name,'AwA Avalonia Annotated Scroll Acceptance'),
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

    $bar=Find-FixtureName 'Season timeline'
    if(!$bar -or $bar.Current.ControlType -ne [Windows.Automation.ControlType]::ScrollBar){throw 'No named native annotated scrollbar'}
    $r=[Windows.Automation.RangeValuePattern]$bar.GetCurrentPattern([Windows.Automation.RangeValuePattern]::Pattern)
    if($r.Current.Minimum -ne 0 -or $r.Current.Maximum -ne 100){throw "Unexpected real source range: $($r.Current.Minimum)..$($r.Current.Maximum)"}
    function Check([int]$value) {
        if([math]::Abs($r.Current.Value-$value) -gt .01 -or !(Find-FixtureName "Season scroll offset $value")){
            throw "Range or source disagrees at $value (bar $($r.Current.Value))"
        }
    }
    $summer=Find-FixtureName 'Summer details'
    $autumn=Find-FixtureName 'Autumn details'
    $winter=Find-FixtureName 'Winter details'
    if(!$summer -or !$autumn -or !$winter -or $summer.Current.BoundingRectangle.Y -ge $autumn.Current.BoundingRectangle.Y -or
        $autumn.Current.BoundingRectangle.Y -ge $winter.Current.BoundingRectangle.Y){throw 'Visible annotations not ordered by offset'}
    Check 0
    Invoke-FixtureButton 'Summer details'
    Check 33
    Invoke-FixtureButton 'Autumn details'
    Check 66
    $r.SetValue(40)
    Start-Sleep -Milliseconds 400
    Check 40
    Invoke-FixtureButton 'Winter details'
    Check 100
    [pscustomobject]@{SelectedOffsets=@(0,33,66,40,100);Provider='Native RangeValue with per-label Invoke';Range='0..100';OrderedLabels=$true} | ConvertTo-Json -Compress
}finally{
  if(!$p.HasExited -and $p.Path -eq $exe){[void]$p.CloseMainWindow();if(!$p.WaitForExit(5000)){Stop-Process -Id $p.Id}}
}