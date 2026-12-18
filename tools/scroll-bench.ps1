# Measures scroll cost of the docs page through the DevTools protocol.
# Usage: pwsh -File tools/scroll-bench.ps1 -Url "http://127.0.0.1:5178/?page=controls" [-Port 9222]
param(
    [Parameter(Mandatory = $true)][string]$Url,
    [int]$Port = 9222,
    [int]$WheelEvents = 60,
    [int]$SpacingMs = 40
)

$edge = @(
    'C:\Program Files (x86)\Microsoft\Edge\Application\msedge.exe',
    'C:\Program Files\Microsoft\Edge\Application\msedge.exe'
) | Where-Object { Test-Path $_ } | Select-Object -First 1
if (-not $edge) { throw 'Edge not found' }

$profile = Join-Path $env:TEMP ("edge-scroll-" + [guid]::NewGuid().ToString('N'))
$proc = Start-Process -FilePath $edge -PassThru -WindowStyle Hidden -ArgumentList @(
    '--headless=new', '--no-sandbox', '--hide-scrollbars',
    "--remote-debugging-port=$Port", "--user-data-dir=$profile",
    '--window-size=1280,900', $Url
)

try {
    $target = $null
    for ($i = 0; $i -lt 40 -and -not $target; $i++) {
        Start-Sleep -Milliseconds 500
        try {
            $json = Invoke-RestMethod "http://127.0.0.1:$Port/json" -TimeoutSec 2
            $target = $json | Where-Object { $_.type -eq 'page' -and $_.webSocketDebuggerUrl } | Select-Object -First 1
        } catch { }
    }
    if (-not $target) { throw 'no devtools page target' }

    # Let the wasm app finish booting and settle.
    Start-Sleep -Seconds 14

    $ws = [System.Net.WebSockets.ClientWebSocket]::new()
    $ws.ConnectAsync([Uri]$target.webSocketDebuggerUrl, [Threading.CancellationToken]::None).Wait()
    $id = 0
    function Send($method, $params) {
        $script:id++
        $payload = @{ id = $script:id; method = $method; params = $params } | ConvertTo-Json -Depth 6 -Compress
        $bytes = [Text.Encoding]::UTF8.GetBytes($payload)
        $ws.SendAsync([ArraySegment[byte]]::new($bytes), [System.Net.WebSockets.WebSocketMessageType]::Text, $true, [Threading.CancellationToken]::None).Wait()
    }

    Send 'Runtime.enable' @{}
    Send 'Input.dispatchMouseEvent' @{ type = 'mouseMoved'; x = 640; y = 500 }

    $cpuBefore = ($proc | ForEach-Object { $_.Refresh(); $_.CPU } | Measure-Object -Sum).Sum
    $children = Get-Process msedge -ErrorAction SilentlyContinue
    $childrenBefore = ($children | Measure-Object -Property CPU -Sum).Sum
    $watch = [Diagnostics.Stopwatch]::StartNew()

    for ($i = 0; $i -lt $WheelEvents; $i++) {
        Send 'Input.dispatchMouseEvent' @{ type = 'mouseWheel'; x = 640; y = 500; deltaX = 0; deltaY = 120; modifiers = 0 }
        Start-Sleep -Milliseconds $SpacingMs
    }

    $watch.Stop()
    Start-Sleep -Milliseconds 400
    $childrenAfter = (Get-Process msedge -ErrorAction SilentlyContinue | Measure-Object -Property CPU -Sum).Sum
    $elapsed = $watch.Elapsed.TotalSeconds
    $cpu = $childrenAfter - $childrenBefore
    "scrolled {0} wheel events in {1:0.00}s" -f $WheelEvents, $elapsed
    "edge cpu {0:0.00}s => {1:0.0}% of one core during scroll" -f $cpu, (100 * $cpu / $elapsed)
    $ws.Dispose()
}
finally {
    Get-Process msedge -ErrorAction SilentlyContinue |
        Where-Object { $_.StartTime -gt (Get-Date).AddMinutes(-5) } |
        Stop-Process -Force -ErrorAction SilentlyContinue
    if (-not $proc.HasExited) { $proc.Kill() }
}
