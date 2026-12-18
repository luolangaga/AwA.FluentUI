$ErrorActionPreference='Stop'
$exe=(Resolve-Path 'samples/AwA.FluentUI.Avalonia.Gallery/bin/Release/net10.0/AwA.FluentUI.Avalonia.Gallery.exe').Path
Add-Type -AssemblyName UIAutomationClient,UIAutomationTypes
$p=Start-Process -FilePath $exe -ArgumentList '--parity-awa-person-picture' -WindowStyle Hidden -PassThru
try{
    $root=[Windows.Automation.AutomationElement]::RootElement
    $name=[Windows.Automation.AutomationElement]::NameProperty
    $pidProp=[Windows.Automation.AutomationElement]::ProcessIdProperty
    $all=[Windows.Automation.TreeScope]::Descendants
    $known=[Windows.Automation.AndCondition]::new(
        [Windows.Automation.PropertyCondition]::new($name,'AwA Avalonia Person Picture Acceptance'),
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

    $imgs=$w.FindAll($all,[Windows.Automation.PropertyCondition]::new(
        [Windows.Automation.AutomationElement]::ControlTypeProperty,[Windows.Automation.ControlType]::Image))
    if($imgs.Count -ne 4){throw "Exactly four image peers expected; found $($imgs.Count)"}
    $names=@('Ada Lovelace','Grace Hopper','Research group','Portrait sample')
    $actual=@{}
    foreach($im in $imgs){
        $c=$im.Current
        if($c.ProcessId -ne $p.Id -or !$c.Name -or $c.IsOffscreen){throw 'Missing live named image'}
        $rect=$c.BoundingRectangle
        if($rect.Width -ne $rect.Height -or $rect.Width -le 0){throw "Expected square avatar: $($c.Name)"}
        $actual[$c.Name]=$rect
    }
    foreach($person in $names){if(!$actual.ContainsKey($person)){throw "Missing named image $person"}}
    for($i=1;$i -lt $names.Count;$i++){
        if($actual[$names[$i]].X -le $actual[$names[$i-1]].X -or $actual[$names[$i]].Y -ne $actual[$names[0]].Y){throw 'Expected four aligned portraits'}
    }
    [pscustomobject]@{Images=$names;PixelWidth=$actual[$names[0]].Width;SinglePeerPerAvatar=$true} | ConvertTo-Json -Compress
}finally{
  if(!$p.HasExited -and $p.Path -eq $exe){[void]$p.CloseMainWindow();if(!$p.WaitForExit(5000)){Stop-Process -Id $p.Id}}
}