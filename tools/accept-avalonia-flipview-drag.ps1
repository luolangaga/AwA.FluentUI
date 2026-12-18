[CmdletBinding()]
param()
Push-Location (Split-Path -Parent $PSScriptRoot)
try {
    $ErrorActionPreference='Stop'
    $exe=(Resolve-Path 'samples/AwA.FluentUI.Avalonia.Gallery/bin/Release/net10.0/AwA.FluentUI.Avalonia.Gallery.exe').Path
    Add-Type -AssemblyName UIAutomationClient,UIAutomationTypes
    $p=Start-Process -FilePath $exe -ArgumentList '--parity-awa-flipview-vertical-replay' -WindowStyle Hidden -PassThru
    try {
        $w=$null
        for($i=0;$i -lt 45 -and !$w;$i++){
            Start-Sleep -Milliseconds 200
            $p.Refresh()
            if($p.HasExited){throw 'Owned fixture exited'}
            if($p.MainWindowTitle -ceq 'AwA Avalonia FlipView Appearance Acceptance' -and $p.MainWindowHandle -ne 0 -and $p.Path -eq $exe){
                $w=[Windows.Automation.AutomationElement]::FromHandle($p.MainWindowHandle)
            }
        }
        if(!$w -or $w.Current.ProcessId -ne $p.Id){throw 'Owned FlipView fixture not found'}
        function Find-Fixture([string]$label){
            $w.FindFirst([Windows.Automation.TreeScope]::Descendants,[Windows.Automation.AndCondition]::new(
                [Windows.Automation.PropertyCondition]::new([Windows.Automation.AutomationElement]::NameProperty,$label),
                [Windows.Automation.PropertyCondition]::new([Windows.Automation.AutomationElement]::ProcessIdProperty,$p.Id)))
        }
        function Invoke-Gesture([string]$name,[string]$expected){
            $b=Find-Fixture $name
            if(!$b){throw "Missing owned fixture action $name"}
            ([Windows.Automation.InvokePattern]$b.GetCurrentPattern([Windows.Automation.InvokePattern]::Pattern)).Invoke()
            for($i=0;$i -lt 40;$i++){
                Start-Sleep -Milliseconds 125
                if(Find-Fixture $expected){return}
            }
            throw "No expected gesture result: $expected"
        }
        if(!(Find-Fixture 'Selected page: 1') -or !(Find-Fixture 'Vertical FlipView diagnostic')){throw 'Wrong initial fixture'}
        Invoke-Gesture 'Replay 45 DIP drag' 'Gesture 45, page 1'
        Invoke-Gesture 'Replay 75 DIP drag' 'Gesture 75, page 2'
        $realPage=$null
        for($i=0;$i -lt 25 -and !$realPage;$i++){
            Start-Sleep -Milliseconds 150
            $el=Find-Fixture 'Page two'
            if($el -and !$el.Current.IsOffscreen -and !$el.Current.BoundingRectangle.IsEmpty){$realPage=$el}
        }
        if(!$realPage){throw 'FlipView did not present Page two on Windows'}
        [pscustomobject]@{ShortDip=45;ShortPage=1;LongDip=75;LongPage=2;Page2Visible=$true;ScopedRoutedInput=$true}|ConvertTo-Json -Compress
    } finally {
        if(!$p.HasExited -and $p.Path -eq $exe){[void]$p.CloseMainWindow();if(!$p.WaitForExit(5000)){Stop-Process -Id $p.Id}}
    }
} finally { Pop-Location }
