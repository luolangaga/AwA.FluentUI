$ErrorActionPreference='Stop'
$exe=(Resolve-Path 'samples/AwA.FluentUI.Avalonia.Gallery/bin/Release/net10.0/AwA.FluentUI.Avalonia.Gallery.exe').Path
Add-Type -AssemblyName UIAutomationClient,UIAutomationTypes
$p=Start-Process -FilePath $exe -ArgumentList '--parity-awa-parallax' -WindowStyle Hidden -PassThru
try{
    $root=[Windows.Automation.AutomationElement]::RootElement
    $name=[Windows.Automation.AutomationElement]::NameProperty
    $pidProp=[Windows.Automation.AutomationElement]::ProcessIdProperty
    $all=[Windows.Automation.TreeScope]::Descendants
    $known=[Windows.Automation.AndCondition]::new(
        [Windows.Automation.PropertyCondition]::new($name,'AwA Avalonia Parallax Acceptance'),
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

    $source=Find-FixtureName 'Railway scroll source'
    if(!$source){throw 'Actual scroll source is not named'}
    $scroll=$null; $range=$null
    $nativeScroll=$source.TryGetCurrentPattern([Windows.Automation.ScrollPattern]::Pattern,[ref]$scroll) -and $scroll.Current.VerticallyScrollable
    if(!$nativeScroll){
        $candidates=$source.FindAll($all,[Windows.Automation.PropertyCondition]::new(
              [Windows.Automation.AutomationElement]::ControlTypeProperty,[Windows.Automation.ControlType]::ScrollBar))
        foreach($candidate in $candidates){
            if($candidate.Current.ProcessId -eq $p.Id -and $candidate.Current.BoundingRectangle.Height -gt $candidate.Current.BoundingRectangle.Width) {
                if($candidate.TryGetCurrentPattern([Windows.Automation.RangeValuePattern]::Pattern,[ref]$range) -and $range.Current.Maximum -gt 0){break}
                $range=$null
            }
        }
        if(!$range){throw 'No native scroll or vertical range provider'}
    }
    function Go-Fraction([double]$fraction) {
        if($nativeScroll) { $scroll.SetScrollPercent(-1, $fraction*100) }
        else { $r=$range.Current; $range.SetValue($r.Minimum + ($r.Maximum-$r.Minimum)*$fraction) }
        Start-Sleep -Milliseconds 500
    }
    function Assert-Offset([int]$expected) {
        if(!(Find-FixtureName "Parallax Y $expected; window 64")) {
            $actual=@($w.FindAll($all,[Windows.Automation.Condition]::TrueCondition) |
                Where-Object { $_.Current.ProcessId -eq $p.Id -and $_.Current.Name -like 'Parallax Y*' } |
                ForEach-Object { $_.Current.Name }) -join ', '
            throw "Actual panel was $actual, wanted Y $expected"
        }
    }
    Assert-Offset 0
    Go-Fraction .5
    Assert-Offset -46
    Go-Fraction 1
    Assert-Offset -92
    Go-Fraction 0
    Assert-Offset 0
    [pscustomobject]@{Input=if($nativeScroll){'Native ScrollPattern'}else{'Native scrollbar RangeValuePattern'};Y=@(0,-46,-92,0);ViewportDip=64} | ConvertTo-Json -Compress
}finally{
  if(!$p.HasExited -and $p.Path -eq $exe){[void]$p.CloseMainWindow();if(!$p.WaitForExit(5000)){Stop-Process -Id $p.Id}}
}