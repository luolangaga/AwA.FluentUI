[CmdletBinding()]
param()

Push-Location (Split-Path -Parent $PSScriptRoot)
try {
    $ErrorActionPreference='Stop'
    $exe=(Resolve-Path 'samples/AwA.FluentUI.Avalonia.Gallery/bin/Release/net10.0/AwA.FluentUI.Avalonia.Gallery.exe').Path
    Add-Type -AssemblyName UIAutomationClient,UIAutomationTypes
    $p=Start-Process -FilePath $exe -ArgumentList '--parity-awa-tooltip-placement' -WindowStyle Hidden -PassThru
    try {
        $w=$null
        for($i=0;$i -lt 40 -and !$w;$i++){
            Start-Sleep -Milliseconds 250
            $p.Refresh()
            if($p.HasExited){throw 'Tooltip fixture exited unexpectedly'}
            if($p.MainWindowHandle -ne 0 -and $p.MainWindowTitle -eq 'AwA Avalonia Tooltip Placement Acceptance' -and $p.Path -eq $exe){
                $w=[Windows.Automation.AutomationElement]::FromHandle($p.MainWindowHandle)
            }
        }
        if(!$w -or $w.Current.ProcessId -ne $p.Id){throw 'Owned Tooltip fixture not found'}
        function Find-FixtureItem([string]$label){
            $w.FindFirst([Windows.Automation.TreeScope]::Descendants,[Windows.Automation.AndCondition]::new(
                [Windows.Automation.PropertyCondition]::new([Windows.Automation.AutomationElement]::NameProperty,$label),
                [Windows.Automation.PropertyCondition]::new([Windows.Automation.AutomationElement]::ProcessIdProperty,$p.Id)))
        }
        function Get-NativeTip {
            $item=Find-FixtureItem 'Placed tooltip'
            if(!$item){
                $process=[Windows.Automation.PropertyCondition]::new([Windows.Automation.AutomationElement]::ProcessIdProperty,$p.Id)
                $tipName=[Windows.Automation.PropertyCondition]::new([Windows.Automation.AutomationElement]::NameProperty,'Placed tooltip')
                $owned=[Windows.Automation.AutomationElement]::RootElement.FindAll([Windows.Automation.TreeScope]::Children,$process)
                foreach($top in $owned){
                    if($top.Current.ProcessId -ne $p.Id){continue}
                    $item=$top.FindFirst([Windows.Automation.TreeScope]::Descendants,[Windows.Automation.AndCondition]::new($process,$tipName))
                    if($item){break}
                }
            }
            if(!$item){return $null}
            $walker=[Windows.Automation.TreeWalker]::RawViewWalker
            $node=$item
            for($j=0;$node -and $j -lt 8;$j++){
                if($node.Current.ProcessId -ne $p.Id){break}
                if($node.Current.ControlType -eq [Windows.Automation.ControlType]::ToolTip){return $node}
                $node=$walker.GetParent($node)
            }
            return $null
        }
        function Test-TipVisible {
            $item=Get-NativeTip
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
            if(Test-TipVisible){$rect=(Get-NativeTip).Current.BoundingRectangle}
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
        $visibleTip=Get-NativeTip
        $beforeId=$visibleTip.GetRuntimeId() -join ','
        $move=Find-FixtureItem 'Move tooltip target'
        ([Windows.Automation.InvokePattern]$move.GetCurrentPattern([Windows.Automation.InvokePattern]::Pattern)).Invoke()
        $movedRect=$null
        for($i=0;$i -lt 25 -and !$movedRect;$i++){
            Start-Sleep -Milliseconds 125
            if(!(Test-TipVisible)){throw "Tooltip closed while its target moved"}
            $tipNow=Get-NativeTip
            if(($tipNow.GetRuntimeId() -join ',') -ne $beforeId){throw "Tooltip instance changed"}
            $bounds=$tipNow.Current.BoundingRectangle
            if([math]::Abs(($bounds.X-$rect.X)/$scale-55) -lt 1.25 -and
               [math]::Abs(($bounds.Y-$rect.Y)/$scale-12) -lt 1.25){$movedRect=$bounds}
        }
        if(!$movedRect -or !(Find-FixtureItem 'Moved target; tooltip opens 1')){throw "Existing tooltip did not follow the move exactly once"}
        $invoke.Invoke()
        for($i=0;$i -lt 25 -and (Test-TipVisible);$i++){Start-Sleep -Milliseconds 125}
        if(Test-TipVisible){throw 'Tooltip remained visible after closing'}
        [pscustomobject]@{Scale=$scale; CenterFromTargetLeftDip=$x; TopFromTargetTopDip=$y;
            TargetWidthPx=$ref.Width; TooltipWidthPx=$rect.Width; ShiftX=($movedRect.X-$rect.X); ShiftY=($movedRect.Y-$rect.Y); SameRuntimeId=$true; Closed=$true}|ConvertTo-Json -Compress
    } finally {
        if(!$p.HasExited -and $p.Path -eq $exe){
            [void]$p.CloseMainWindow()
            if(!$p.WaitForExit(5000)){Stop-Process -Id $p.Id}
        }
    }
} finally { Pop-Location }
