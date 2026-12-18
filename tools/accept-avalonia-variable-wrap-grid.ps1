$ErrorActionPreference='Stop'
$exe=(Resolve-Path 'samples/AwA.FluentUI.Avalonia.Gallery/bin/Release/net10.0/AwA.FluentUI.Avalonia.Gallery.exe').Path
Add-Type -AssemblyName UIAutomationClient,UIAutomationTypes
$p=Start-Process -FilePath $exe -ArgumentList '--parity-awa-variable-wrap-grid' -WindowStyle Hidden -PassThru
try{
    $root=[Windows.Automation.AutomationElement]::RootElement
    $name=[Windows.Automation.AutomationElement]::NameProperty
    $pidProp=[Windows.Automation.AutomationElement]::ProcessIdProperty
    $all=[Windows.Automation.TreeScope]::Descendants
    $known=[Windows.Automation.AndCondition]::new(
        [Windows.Automation.PropertyCondition]::new($name,'AwA Avalonia Variable Wrap Grid Acceptance'),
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

    function Read-Button([string]$label){
        $control=Find-FixtureName $label
        if(!$control -or $control.Current.ControlType -ne [Windows.Automation.ControlType]::Button){throw "Missing native grid button $label"}
        return $control
    }
    $flights=Read-Button 'Flights'; $rail=Read-Button 'Rail'; $hotel=Read-Button 'Hotel'; $ferry=Read-Button 'Ferry'
    $wide=$flights.Current.BoundingRectangle
    $hotelBefore=$hotel.Current.BoundingRectangle
    $ferryBefore=$ferry.Current.BoundingRectangle
    $railBefore=$rail.Current.BoundingRectangle
    $beforeId=$hotel.GetRuntimeId() -join ','
    $scale=$wide.Height/48.0
    if($scale -le 0 -or [math]::Abs($wide.Width/$scale-182) -gt .7 -or
      [math]::Abs(($hotelBefore.X-$wide.X)/$scale-188) -gt .7 -or $hotelBefore.Y -ne $wide.Y -or
      [math]::Abs(($railBefore.Y-$wide.Y)/$scale-54) -gt .7 -or $railBefore.X -ne $wide.X -or
      $ferryBefore.Y -ne $railBefore.Y -or $ferryBefore.X -ne $hotelBefore.X){
        throw "Unexpected three-lane dense placement: flights $wide rail $railBefore hotel $hotelBefore ferry $ferryBefore"
    }
    Invoke-FixtureButton 'Narrow display'
    $hotelAfterControl=Read-Button 'Hotel'
    $hotelAfter=$hotelAfterControl.Current.BoundingRectangle
    if([math]::Abs(($hotelAfter.Y-$wide.Y)/$scale-108) -gt .7 -or $hotelAfter.X -ne $wide.X -or
      ($hotelAfterControl.GetRuntimeId() -join ',') -ne $beforeId){throw 'Narrowing did not preserve the native Hotel control at the new position'}
    Invoke-FixtureButton 'Hotel'
    if(!(Find-FixtureName 'Opened Hotel')){throw 'Repositioned native button did not invoke'}
    [pscustomobject]@{ConfigDip='88 x 48, spacing 6';Scale=$scale;HotelBefore="188, 0";HotelAfter="0, 108";NativeButtonIdentity=$true;Invoked=$true} | ConvertTo-Json -Compress
}finally{
  if(!$p.HasExited -and $p.Path -eq $exe){[void]$p.CloseMainWindow();if(!$p.WaitForExit(5000)){Stop-Process -Id $p.Id}}
}