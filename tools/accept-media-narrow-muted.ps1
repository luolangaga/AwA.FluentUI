
$ErrorActionPreference='Stop'
$repo=if($PSScriptRoot){Split-Path -Parent $PSScriptRoot}else{(Resolve-Path '.').Path}
Push-Location $repo
try {
$exe=(Resolve-Path 'artifacts/original-narrow-muted-build/AwA.FluentUI.Gallery.Desktop.exe').Path
$capture=(Resolve-Path 'artifacts/parity-capture-tools/capture-gallery-window.exe').Path
$pkg=Get-AppxPackage -Name Microsoft.WinUI3ControlsGallery | Select-Object -First 1
$clip=(Resolve-Path (Join-Path $pkg.InstallLocation 'Assets/SampleMedia/ladybug.wmv')).Path
$sha='E11F335F56D6DF371F10DFDBADA6BB55BBEB80324F0800096C2F4BAE439BDDFD'
if((Get-FileHash -LiteralPath $clip -Algorithm SHA256).Hash -ne $sha){throw 'Unapproved video sample'}
Add-Type -AssemblyName UIAutomationClient,UIAutomationTypes
Add-Type -TypeDefinition @'
using System;
using System.Runtime.InteropServices;
public static class NarrowCaptureDwm {
    [StructLayout(LayoutKind.Sequential)] public struct Rect { public int Left,Top,Right,Bottom; }
    [DllImport("dwmapi.dll")] public static extern int DwmGetWindowAttribute(IntPtr hwnd,int attribute,out Rect value,int cb);
    [DllImport("user32.dll")] public static extern uint GetDpiForWindow(IntPtr hwnd);
}
'@
$p=Start-Process -FilePath $exe -ArgumentList @('--parity-player-narrow-muted', ('"{0}"' -f $clip)) -WindowStyle Hidden -WorkingDirectory (Split-Path $exe) -PassThru
try{
   $w=$null
   for($i=0;$i -lt 40 -and !$w;$i++){
       Start-Sleep -Milliseconds 250;$p.Refresh()
       if($p.HasExited){throw 'Approved muted fixture exited before ready'}
       if($p.MainWindowHandle -ne 0 -and $p.MainWindowTitle -eq 'AwA.FluentUI Gallery' -and $p.Path -eq $exe){
           $w=[Windows.Automation.AutomationElement]::FromHandle($p.MainWindowHandle)
       }
   }
   if(!$w -or $w.Current.ProcessId -ne $p.Id){throw 'Not the owned muted fixture'}
   $all=[Windows.Automation.TreeScope]::Descendants
   $name=[Windows.Automation.AutomationElement]::NameProperty
   $section=$w.FindFirst($all,[Windows.Automation.PropertyCondition]::new($name,'Narrow muted playback diagnostic'))
   if(!$section -or $section.Current.ProcessId -ne $p.Id){throw 'Missing narrow sample'}
   $boxes=$section.FindAll($all,[Windows.Automation.PropertyCondition]::new(
       [Windows.Automation.AutomationElement]::ControlTypeProperty,[Windows.Automation.ControlType]::Group))
   $transport=$null
   foreach($item in $boxes){
       if($item.Current.ProcessId -ne $p.Id){continue}
       if($item.Current.Name -eq ([string][char]0x5A92+[char]0x4F53+[char]0x64AD+[char]0x653E+[char]0x63A7+[char]0x4EF6)){$transport=$item;break}
   }
   if(!$transport){throw 'Native transport Group unavailable'}
   $org=$section.Current.BoundingRectangle
   $panel=$transport.Current.BoundingRectangle
   $dpi=[NarrowCaptureDwm]::GetDpiForWindow($p.MainWindowHandle)
   $scale=$dpi/96.0
   if($scale -le 0 -or [math]::Abs($org.Width/$scale-168) -gt 1.1 -or [math]::Abs($org.Height/$scale-156) -gt 1.1){throw "Unexpected narrow viewport: $org"}
   $videoHeight=$panel.Y-$org.Y
   if($videoHeight -lt 77*$scale){throw "Transport consumed video: height $videoHeight"}
   $frame=[NarrowCaptureDwm+Rect]::new()
   $hr=[NarrowCaptureDwm]::DwmGetWindowAttribute($p.MainWindowHandle,9,[ref]$frame,16)
   if($hr -ne 0){throw 'DWM geometry unavailable'}
   $cropX=[int]($org.X-$frame.Left+44*$scale)
   $cropY=[int]($org.Y-$frame.Top+8*$scale)
   $cropWidth=[int](80*$scale)
   $cropHeight=[int]([math]::Min($videoHeight-16*$scale,62*$scale))
   if($cropX -lt 0 -or $cropY -lt 0 -or $cropX+$cropWidth -gt $frame.Right-$frame.Left -or $cropY+$cropHeight -gt $frame.Bottom-$frame.Top){throw 'Capture crop is not inside owned fixture'}
   $out=Join-Path (Resolve-Path 'artifacts').Path ('awa-narrow-muted-'+(Get-Date -Format HHmmss-fff))
   & $capture ([string]$p.MainWindowHandle) "$($p.Id)" "$cropX" "$cropY" "$cropWidth" "$cropHeight" 4200 $out
   if($LASTEXITCODE -ne 0){throw 'Owned video capture failed'}
   [pscustomobject]@{ DPI=$dpi;Viewport=$org.ToString();Transport=$panel.ToString();VideoHeightPx=$videoHeight;SampleSHA256=$sha;Frames=$out } | ConvertTo-Json -Compress
}finally{
   if(!$p.HasExited -and $p.Path -eq $exe){[void]$p.CloseMainWindow();if(!$p.WaitForExit(5000)){Stop-Process -Id $p.Id}}
}

}finally{Pop-Location}
