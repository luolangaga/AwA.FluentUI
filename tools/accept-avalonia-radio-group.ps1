$ErrorActionPreference='Stop'
$exe=(Resolve-Path 'samples/AwA.FluentUI.Avalonia.Gallery/bin/Release/net10.0/AwA.FluentUI.Avalonia.Gallery.exe').Path
Add-Type -AssemblyName UIAutomationClient,UIAutomationTypes
$p=Start-Process -FilePath $exe -ArgumentList '--parity-awa-radio-group' -WindowStyle Hidden -PassThru
try{
  $root=[Windows.Automation.AutomationElement]::RootElement
  $nameProp=[Windows.Automation.AutomationElement]::NameProperty
  $idProp=[Windows.Automation.AutomationElement]::ProcessIdProperty
  $kindProp=[Windows.Automation.AutomationElement]::ControlTypeProperty
  $all=[Windows.Automation.TreeScope]::Descendants
  $title=[Windows.Automation.AndCondition]::new(
     [Windows.Automation.PropertyCondition]::new($nameProp,'AwA Avalonia Radio Group Acceptance'),
     [Windows.Automation.PropertyCondition]::new($idProp,$p.Id))
  $win=$null
  for($i=0; $i -lt 30 -and !$win; $i++){Start-Sleep -Milliseconds 250;$win=$root.FindFirst([Windows.Automation.TreeScope]::Children,$title)}
  if(!$win -or $p.Path -ne $exe -or $win.Current.NativeWindowHandle -eq 0){throw 'Did not find the owned radio-group fixture'}
  $groups=$win.FindAll($all,[Windows.Automation.AndCondition]::new(
    [Windows.Automation.PropertyCondition]::new($nameProp,'Sync frequency'),
    [Windows.Automation.PropertyCondition]::new($kindProp,[Windows.Automation.ControlType]::Group)))
  if($groups.Count -ne 1){throw "Expected named radio group, got $($groups.Count)"}
  $radios=$groups[0].FindAll($all,[Windows.Automation.PropertyCondition]::new($kindProp,[Windows.Automation.ControlType]::RadioButton))
  if($radios.Count -ne 4){throw "Expected four native radios, got $($radios.Count)"}
  $choices=@{}
  foreach($r in $radios){
     if($r.Current.ProcessId -ne $p.Id){throw 'Unexpected process owns a radio'}
     $sel=$null; $tog=$null
     $null=$r.TryGetCurrentPattern([Windows.Automation.SelectionItemPattern]::Pattern,[ref]$sel)
     $null=$r.TryGetCurrentPattern([Windows.Automation.TogglePattern]::Pattern,[ref]$tog)
     if(!$sel -and !$tog){throw "No selectable native pattern: $($r.Current.Name)"}
     $choices[$r.Current.Name]=@{Selection=$sel;Toggle=$tog;Bounds=$r.Current.BoundingRectangle}
  }
  function Read-Checked {
     @($choices.GetEnumerator() | Where-Object {
        if($_.Value.Selection){$_.Value.Selection.Current.IsSelected}else{$_.Value.Toggle.Current.ToggleState.ToString() -eq 'On'}
     } | Select-Object -ExpandProperty Key)
  }
  $before=@(Read-Checked)
  if($before.Count -ne 1 -or $before[0] -ne 'Hourly'){throw "Unexpected default selection: $before"}
  if($choices.Daily.Selection){$choices.Daily.Selection.Select()}else{$choices.Daily.Toggle.Toggle()}
  Start-Sleep -Milliseconds 400
  $after=@(Read-Checked)
  if($after.Count -ne 1 -or $after[0] -ne 'Daily'){throw "Radio group is not exclusive: $after"}
  if($choices.Live.Bounds.X -ne $choices.Daily.Bounds.X -or
    $choices.Hourly.Bounds.X -ne $choices.Manual.Bounds.X -or
    $choices.Live.Bounds.Y -ne $choices.Hourly.Bounds.Y -or
    $choices.Daily.Bounds.Y -le $choices.Live.Bounds.Y){throw 'Expected two equal columns and second row'}
  [pscustomobject]@{ Group=$groups[0].Current.Name; Initial=$before[0]; Selected=$after[0]; Count=$radios.Count; Daily=$choices.Daily.Bounds.ToString() } | ConvertTo-Json -Compress
}finally{
  if(!$p.HasExited -and $p.Path -eq $exe){[void]$p.CloseMainWindow();if(!$p.WaitForExit(5000)){Stop-Process -Id $p.Id}}
}