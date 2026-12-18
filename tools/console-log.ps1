# Loads a page in headless Edge and prints console output plus uncaught errors.
# Usage: pwsh -File tools/console-log.ps1 -Url "http://127.0.0.1:5179/" [-Seconds 25]
param(
    [Parameter(Mandatory = $true)][string]$Url,
    [int]$Seconds = 25,
    [int]$Port = 9333
)

$edge = @(
    'C:\Program Files (x86)\Microsoft\Edge\Application\msedge.exe',
    'C:\Program Files\Microsoft\Edge\Application\msedge.exe'
) | Where-Object { Test-Path $_ } | Select-Object -First 1
if (-not $edge) { throw 'Edge not found' }

$profile = Join-Path $env:TEMP ("edge-log-" + [guid]::NewGuid().ToString('N'))
$proc = Start-Process -FilePath $edge -PassThru -WindowStyle Hidden -ArgumentList @(
    '--headless=new', '--no-sandbox',
    "--remote-debugging-port=$Port", "--user-data-dir=$profile",
    '--window-size=1280,860', $Url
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
        $payload = @{ id = $script:id; method = $method; params = $params } | ConvertTo-Json -Depth 6 -Compress
        $bytes = [Text.Encoding]::UTF8.GetBytes($payload)
        $ws.SendAsync([ArraySegment[byte]]::new($bytes), [System.Net.WebSockets.WebSocketMessageType]::Text, $true, [Threading.CancellationToken]::None).Wait()
    }
    Send 'Runtime.enable' @{}
    Send 'Log.enable' @{}

    $buffer = New-Object byte[] 262144
    $deadline = (Get-Date).AddSeconds($Seconds)
    $seen = 0
    while ((Get-Date) -lt $deadline) {
        $seg = [ArraySegment[byte]]::new($buffer)
        $task = $ws.ReceiveAsync($seg, [Threading.CancellationToken]::None)
        if (-not $task.Wait(1000)) { continue }
        $text = [Text.Encoding]::UTF8.GetString($buffer, 0, $task.Result.Count)
        foreach ($line in ($text -split "`n")) {
            if ($line -match '"method":"(Runtime\.consoleAPICalled|Log\.entryAdded|Runtime\.exceptionThrown)"') {
                $seen++
                $line
            }
        }
    }
    "--- collected $seen entries"
    $ws.Dispose()
}
finally {
    Get-Process msedge -ErrorAction SilentlyContinue |
        Where-Object { $_.StartTime -gt (Get-Date).AddMinutes(-3) } |
        Stop-Process -Force -ErrorAction SilentlyContinue
    if (-not $proc.HasExited) { $proc.Kill() }
}
