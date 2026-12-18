Push-Location (Split-Path -Parent $PSScriptRoot)
try {

$ErrorActionPreference='Stop'
$exe=(Resolve-Path 'samples/AwA.FluentUI.Avalonia.Gallery/bin/Release/net10.0/AwA.FluentUI.Avalonia.Gallery.exe').Path
Add-Type -AssemblyName UIAutomationClient,UIAutomationTypes
$p=Start-Process -FilePath $exe -ArgumentList '--parity-awa-theme-shadow' -WindowStyle Hidden -PassThru
try{
    $root=[Windows.Automation.AutomationElement]::RootElement
    $name=[Windows.Automation.AutomationElement]::NameProperty
    $pidProp=[Windows.Automation.AutomationElement]::ProcessIdProperty
    $all=[Windows.Automation.TreeScope]::Descendants
    $known=[Windows.Automation.AndCondition]::new(
        [Windows.Automation.PropertyCondition]::new($name,'AwA Avalonia Button Appearance Acceptance'),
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

    $buttons=@()
    foreach($depth in @(0,4,12,24)){
        $e=Find-FixtureName "$depth px"
        if(!$e -or $e.Current.ControlType -ne [Windows.Automation.ControlType]::Button){throw "Native button missing: $depth"}
        $buttons+=$e.Current.BoundingRectangle
    }
    if(@($buttons | Where-Object {$_.Width -ne $buttons[0].Width -or $_.Height -ne $buttons[0].Height -or $_.Y -ne $buttons[0].Y}).Count -ne 0){throw 'Changing shadow altered content size'}
    $capture=(Resolve-Path 'artifacts/parity-capture-tools/capture-awa-acceptance.exe').Path
    $out=Join-Path (Resolve-Path 'artifacts').Path ('avalonia-shadow-depths-'+(Get-Date -Format HHmmss-fff))
    & $capture ([string]$w.Current.NativeWindowHandle) "$($p.Id)" 40 60 1150 230 500 $out
    if($LASTEXITCODE -ne 0){throw 'Owned window crop not available'}
    Invoke-FixtureButton '24 px'
    if(!(Find-FixtureName 'Depth 24 action')){throw 'Native child command did not invoke'}
    [pscustomobject]@{Widths=@($buttons|ForEach-Object Width);FrameDirectory=$out;Action='Depth 24 action'} | ConvertTo-Json -Compress
}finally{
  if(!$p.HasExited -and $p.Path -eq $exe){[void]$p.CloseMainWindow();if(!$p.WaitForExit(5000)){Stop-Process -Id $p.Id}}
}

}finally{Pop-Location}
