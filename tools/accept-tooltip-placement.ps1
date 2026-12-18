[CmdletBinding()]
param([ValidateSet("tooltip-live-placement-build","tooltip-pointer-build")][string]$Build="tooltip-live-placement-build")

Push-Location (Split-Path -Parent $PSScriptRoot)
try {
    $ErrorActionPreference='Stop'
    $exe=(Resolve-Path "artifacts/$Build/AwA.FluentUI.Gallery.Desktop.exe").Path
    Add-Type -AssemblyName UIAutomationClient,UIAutomationTypes
    $p=Start-Process -FilePath $exe -ArgumentList '--parity-tooltip-placement' -WindowStyle Hidden -PassThru
    try {
        $w=$null
        for($i=0;$i -lt 40 -and !$w;$i++){
            Start-Sleep -Milliseconds 250
            $p.Refresh()
            if($p.HasExited){throw 'Tooltip fixture exited unexpectedly'}
            if($p.MainWindowHandle -ne 0 -and $p.MainWindowTitle -eq 'AwA.FluentUI Gallery' -and $p.Path -eq $exe){
                $w=[Windows.Automation.AutomationElement]::FromHandle($p.MainWindowHandle)
            }
        }
        if(!$w -or $w.Current.ProcessId -ne $p.Id){throw 'Owned Tooltip fixture not found'}
        function Find-FixtureItem([string]$label){
            $w.FindFirst([Windows.Automation.TreeScope]::Descendants,[Windows.Automation.AndCondition]::new(
                [Windows.Automation.PropertyCondition]::new([Windows.Automation.AutomationElement]::NameProperty,$label),
                [Windows.Automation.PropertyCondition]::new([Windows.Automation.AutomationElement]::ProcessIdProperty,$p.Id)))
        }
        function Test-TipVisible {
            $item=Find-FixtureItem 'Placed tooltip'
            return $item -and !$item.Current.IsOffscreen -and !$item.Current.BoundingRectangle.IsEmpty
        }
        $toggle=Find-FixtureItem 'Toggle tooltip placement'
        if(!$toggle){throw 'Fixture toggle not found'}
        if(Test-TipVisible){throw 'Expected closed initial tooltip'}
        $invoke=[Windows.Automation.InvokePattern]$toggle.GetCurrentPattern([Windows.Automation.InvokePattern]::Pattern)
        $invoke.Invoke()
        $rect=$null
        for($i=0;$i -lt 25 -and !$rect;$i++){
            Start-Sleep -Milliseconds 125
            if(Test-TipVisible){$rect=(Find-FixtureItem 'Placed tooltip').Current.BoundingRectangle}
        }
        if(!$rect){throw 'Expected visible tooltip after opening'}
        $ref=(Find-FixtureItem 'Tooltip position target').Current.BoundingRectangle
        $scale=$ref.Width/180
        if($scale -lt 0.8 -or $scale -gt 5){throw "Invalid client scale: $scale"}
        $x=($rect.Left+$rect.Width/2-$ref.Left)/$scale
        $y=($rect.Top-$ref.Top)/$scale
        if([math]::Abs($x-70) -gt 1.25 -or [math]::Abs($y-106) -gt 1.25){
            throw "Tooltip missed target-relative rect and offset; actual center/top=$x/$y DIP"
        }
        $invoke.Invoke()
        for($i=0;$i -lt 25 -and (Test-TipVisible);$i++){Start-Sleep -Milliseconds 125}
        if(Test-TipVisible){throw 'Tooltip remained visible after closing'}
        [pscustomobject]@{Scale=$scale; CenterFromTargetLeftDip=$x; TopFromTargetTopDip=$y;
            TargetWidthPx=$ref.Width; TooltipWidthPx=$rect.Width; Closed=$true}|ConvertTo-Json -Compress
    } finally {
        if(!$p.HasExited -and $p.Path -eq $exe){
            [void]$p.CloseMainWindow()
            if(!$p.WaitForExit(5000)){Stop-Process -Id $p.Id}
        }
    }
} finally { Pop-Location }
