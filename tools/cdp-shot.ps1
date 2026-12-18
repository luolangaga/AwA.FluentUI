# Loads a page in headless Edge, waits for real time (WebAssembly boot is not driven by virtual time),
# then captures a screenshot through the DevTools protocol.
# Usage: pwsh -File tools/cdp-shot.ps1 -Url "http://127.0.0.1:5179/" -Out artifacts/shot.png [-Seconds 30]
param(
    [Parameter(Mandatory = $true)][string]$Url,
    [Parameter(Mandatory = $true)][string]$Out,
    [int]$Seconds = 30,
    [int]$Port = 9344,
    [int]$Width = 1280,
    [int]$Height = 860
)

$edge = @(
    'C:\Program Files (x86)\Microsoft\Edge\Application\msedge.exe',
    'C:\Program Files\Microsoft\Edge\Application\msedge.exe'
) | Where-Object { Test-Path $_ } | Select-Object -First 1
if (-not $edge) { throw 'Edge not found' }

$profile = Join-Path $env:TEMP ("edge-shot-" + [guid]::NewGuid().ToString('N'))
$proc = Start-Process -FilePath $edge -PassThru -WindowStyle Hidden -ArgumentList @(
    '--headless=new', '--no-sandbox',
    "--remote-debugging-port=$Port", "--user-data-dir=$profile",
    "--window-size=$Width,$Height", $Url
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
    if (-not $target) { throw 'no devtools target' }

    $ws = [System.Net.WebSockets.ClientWebSocket]::new()
    $ws.ConnectAsync([Uri]$target.webSocketDebuggerUrl, [Threading.CancellationToken]::None).Wait()
    $id = 0
    function Send($method, $params) {
        $script:id++
        $payload = @{ id = $script:id; method = $method; params = $params } | ConvertTo-Json -Depth 8 -Compress
        $bytes = [Text.Encoding]::UTF8.GetBytes($payload)
        $ws.SendAsync([ArraySegment[byte]]::new($bytes), [System.Net.WebSockets.WebSocketMessageType]::Text, $true, [Threading.CancellationToken]::None).Wait()
    }
    function Receive([int]$milliseconds = 1000) {
        $buffer = New-Object byte[] 4194304
        $seg = [ArraySegment[byte]]::new($buffer)
        $task = $ws.ReceiveAsync($seg, [Threading.CancellationToken]::None)
        if (-not $task.Wait($milliseconds)) { return $null }
        return [Text.Encoding]::UTF8.GetString($buffer, 0, $task.Result.Count)
    }

    Send 'Page.enable' @{}
    Send 'Runtime.enable' @{}

    # Real-time wait: the browser only advances WebAssembly startup on actual frames.
    Start-Sleep -Seconds $Seconds

    Send 'Page.captureScreenshot' @{ format = 'png'; captureBeyondViewport = $false }
    $deadline = (Get-Date).AddSeconds(30)
    while ((Get-Date) -lt $deadline) {
        $message = Receive 2000
        if (-not $message) { continue }
        if ($message -match '"data":"([^"]+)"') {
            [IO.File]::WriteAllBytes((Join-Path (Get-Location) $Out), [Convert]::FromBase64String($Matches[1]))
            "saved $Out"
            break
        }
    }
    $ws.Dispose()
}
finally {
    Get-Process msedge -ErrorAction SilentlyContinue |
        Where-Object { $_.StartTime -gt (Get-Date).AddMinutes(-5) } |
        Stop-Process -Force -ErrorAction SilentlyContinue
    if (-not $proc.HasExited) { $proc.Kill() }
}
