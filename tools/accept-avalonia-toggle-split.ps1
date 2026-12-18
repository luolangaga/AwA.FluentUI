$ErrorActionPreference='Stop'
$exe=(Resolve-Path 'samples/AwA.FluentUI.Avalonia.Gallery/bin/Release/net10.0/AwA.FluentUI.Avalonia.Gallery.exe').Path
Add-Type -AssemblyName UIAutomationClient,UIAutomationTypes
$proc=Start-Process -FilePath $exe -ArgumentList '--parity-awa-toggle-split-bullets' -WindowStyle Hidden -PassThru
try {
  $title='AwA Avalonia Toggle Split Acceptance'
  $all=[Windows.Automation.TreeScope]::Descendants
  $root=[Windows.Automation.AutomationElement]::RootElement
  $filter=[Windows.Automation.AndCondition]::new(
    [Windows.Automation.PropertyCondition]::new([Windows.Automation.AutomationElement]::ProcessIdProperty,$proc.Id),
    [Windows.Automation.PropertyCondition]::new([Windows.Automation.AutomationElement]::NameProperty,$title))
  $window=$null
  for($i=0;$i -lt 32 -and $null -eq $window;$i++){ Start-Sleep -Milliseconds 250; $window=$root.FindFirst([Windows.Automation.TreeScope]::Children,$filter) }
  if(!$window -or $proc.Path -ne $exe -or $window.Current.NativeWindowHandle -eq 0){throw 'Owned acceptance fixture not found'}
  function Find-Name([string]$name) {
    $window.FindAll($all,[Windows.Automation.PropertyCondition]::new([Windows.Automation.AutomationElement]::NameProperty,$name))
  }
  $candidates=@(Find-Name 'Bullets' | Where-Object { $_.Current.ProcessId -eq $proc.Id })
  $toggle=$null
  $elt=$null
  foreach($e in $candidates) {
    $tmp=$null
    if($e.TryGetCurrentPattern([Windows.Automation.TogglePattern]::Pattern,[ref]$tmp)) {$toggle=$tmp; $elt=$e;break}
  }
  if(!$toggle){throw 'Missing native TogglePattern'}
  $primary=@($candidates | Where-Object { $_.Current.ControlType -eq [Windows.Automation.ControlType]::Button -and $_.Current.BoundingRectangle.Width -lt $elt.Current.BoundingRectangle.Width })
  $secondary=@(Find-Name 'Bullet alternatives' | Where-Object { $_.Current.ProcessId -eq $proc.Id })
  if($primary.Count -ne 1 -or $secondary.Count -ne 1){throw ('Expected independent named actions; primary {0} secondary {1}' -f $primary.Count,$secondary.Count)}
  if($toggle.Current.ToggleState.ToString() -ne 'Off'){throw 'Unexpected initial toggle state'}
  $toggle.Toggle()
  Start-Sleep -Milliseconds 300
  if($toggle.Current.ToggleState.ToString() -ne 'On'){throw 'Native toggle did not change state'}

  $expand=$null
  if($elt.TryGetCurrentPattern([Windows.Automation.ExpandCollapsePattern]::Pattern,[ref]$expand)){
      $expand.Expand()
  } else {
      $invoke=$null
      if(!$secondary[0].TryGetCurrentPattern([Windows.Automation.InvokePattern]::Pattern,[ref]$invoke)){
          throw 'Native dropdown does not expose a usable UIA action'
      }
      $invoke.Invoke()
  }
  Start-Sleep -Milliseconds 600
  $options=@($root.FindAll([Windows.Automation.TreeScope]::Children,
    [Windows.Automation.PropertyCondition]::new([Windows.Automation.AutomationElement]::ProcessIdProperty,$proc.Id)))
  $labels=@(foreach($owned in $options){
    foreach($name in @('Bulleted list','Numbered list')){
      $found=$owned.FindFirst($all,
        [Windows.Automation.PropertyCondition]::new([Windows.Automation.AutomationElement]::NameProperty,$name))
      if($found -and $found.Current.ProcessId -eq $proc.Id -and !$found.Current.IsOffscreen){$name}
    }
  })
  if(@($labels | Sort-Object -Unique).Count -ne 2){throw 'Both live alternatives expected'}
  if($toggle.Current.ToggleState.ToString() -ne 'On'){throw 'Opened menu retoggled the primary action'}

  if(!$expand){throw 'Native root ExpandCollapse provider missing'}
  if($expand.Current.ExpandCollapseState.ToString() -ne 'Expanded'){throw 'UIA did not report expanded'}
  $expand.Collapse()
  Start-Sleep -Milliseconds 400
  if($expand.Current.ExpandCollapseState.ToString() -ne 'Collapsed'){throw 'Native collapse did not complete'}
  if($toggle.Current.ToggleState.ToString() -ne 'On'){throw 'Collapse changed selected state'}

  $outer=$elt.Current.BoundingRectangle
  $left=$primary[0].Current.BoundingRectangle
  $right=$secondary[0].Current.BoundingRectangle
  if($outer.Height -le 0){throw 'Empty split bounds'}
  # UI Automation reports physical pixels; normalize with the known 33-DIP plate.
  $scale=$outer.Height / 33.0
  if([math]::Abs($outer.Width/$scale-78) -gt 0.8 -or
     [math]::Abs($left.Width/$scale-41) -gt 0.8 -or
     [math]::Abs($right.Width/$scale-36) -gt 0.8){throw 'Icon-mode dimensions changed'}
  [pscustomobject]@{

    Collapsed=$true

    Alternatives=($labels | Sort-Object -Unique) -join ', '
    NativeExpandCollapse=($null -ne $expand)

    Title=$window.Current.Name; Root=$elt.Current.BoundingRectangle.ToString();
    Primary=$primary[0].Current.BoundingRectangle.ToString(); Secondary=$secondary[0].Current.BoundingRectangle.ToString();
    State=$toggle.Current.ToggleState.ToString()
  } | ConvertTo-Json -Compress
} finally {
  if(!$proc.HasExited -and $proc.Path -eq $exe) { [void]$proc.CloseMainWindow(); if(!$proc.WaitForExit(5000)){ Stop-Process -Id $proc.Id } }
}