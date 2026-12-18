[CmdletBinding()]
param([switch]$Horizontal)

Push-Location (Split-Path -Parent $PSScriptRoot)
try {

$ErrorActionPreference='Stop'
$exe=(Resolve-Path 'samples/AwA.FluentUI.Avalonia.Gallery/bin/Release/net10.0/AwA.FluentUI.Avalonia.Gallery.exe').Path
Add-Type -AssemblyName UIAutomationClient,UIAutomationTypes
$fixtureArg=if($Horizontal){'--parity-awa-pips-horizontal'}else{'--parity-awa-pips-vertical'}
$fixtureTitle=if($Horizontal){'AwA Avalonia Horizontal Pips Acceptance'}else{'AwA Avalonia Vertical Pips Acceptance'}
$p=Start-Process -FilePath $exe -ArgumentList $fixtureArg -WindowStyle Hidden -PassThru
try{
    $root=[Windows.Automation.AutomationElement]::RootElement
    $name=[Windows.Automation.AutomationElement]::NameProperty
    $pidProp=[Windows.Automation.AutomationElement]::ProcessIdProperty
    $all=[Windows.Automation.TreeScope]::Descendants
    $known=[Windows.Automation.AndCondition]::new(
        [Windows.Automation.PropertyCondition]::new($name,$fixtureTitle),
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

    $rows=@()
    foreach($label in @('Previous page','Page 1','Page 2','Page 3','Page 4','Page 5','Next page')){
        $item=Find-FixtureName $label
        if(!$item -or $item.Current.IsOffscreen){throw "Expected visible pip row: $label"}
        $rows+=$item.Current.BoundingRectangle
    }
    $page=Find-FixtureName 'Page 3'
    $selected=$null; $toggle=$null; $invoke=$null
    if($page.TryGetCurrentPattern([Windows.Automation.SelectionItemPattern]::Pattern,[ref]$selected)){$selected.Select()}
    elseif($page.TryGetCurrentPattern([Windows.Automation.TogglePattern]::Pattern,[ref]$toggle)){$toggle.Toggle()}
    elseif($page.TryGetCurrentPattern([Windows.Automation.InvokePattern]::Pattern,[ref]$invoke)){$invoke.Invoke()}
    else{throw 'Native pip selection provider unavailable'}
    Start-Sleep -Milliseconds 450
    if(!(Find-FixtureName 'Chosen page 3')){throw 'Native choice did not commit page 3'}
    if($Horizontal){
        $scale=$rows[0].Height/24
        $widths=@(24,12,12,12,12,12,24)
        $left=@(0,24,36,48,60,72,84)
        if($scale -lt 0.8 -or $scale -gt 5){throw "Invalid horizontal fixture scale $scale"}
        for($i=0;$i -lt $rows.Length;$i++){
            if([math]::Abs($rows[$i].Width/$scale-$widths[$i]) -gt 1 -or
               [math]::Abs(($rows[$i].X-$rows[0].X)/$scale-$left[$i]) -gt 1 -or
               [math]::Abs($rows[$i].Y-$rows[0].Y) -gt 1 -or
               [math]::Abs($rows[$i].Height/$scale-24) -gt 1){
                throw "Unexpected horizontal pip rect: $($rows[$i])"
            }
        }
        [pscustomobject]@{Widths=@($rows|ForEach-Object Width);Width=$rows[-1].Right-$rows[0].Left;RelativeX=@($rows|ForEach-Object {$_.X-$rows[0].X});Heights=@($rows|ForEach-Object Height);Selected=3} | ConvertTo-Json -Compress
        return
    }
    [pscustomobject]@{Widths=@($rows|ForEach-Object Width);Height=$rows[-1].Bottom-$rows[0].Top;RelativeY=@($rows | ForEach-Object {$_.Y-$rows[0].Y});Heights=@($rows|ForEach-Object Height);Selected=3} | ConvertTo-Json -Compress
}finally{
  if(!$p.HasExited -and $p.Path -eq $exe){[void]$p.CloseMainWindow();if(!$p.WaitForExit(5000)){Stop-Process -Id $p.Id}}
}

}finally{Pop-Location}
