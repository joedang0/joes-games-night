# Starts Games Night on Windows and opens the TV screen. Closing the TV screen stops the game.
if (Get-Process TheHaunting -ErrorAction SilentlyContinue) {
    Read-Host "Joe's Games Night is already running. Close it first, or restart the computer. Press Enter to close"
    exit 1
}
# Take the first port nobody is using.
$usedPorts = [Net.NetworkInformation.IPGlobalProperties]::GetIPGlobalProperties().GetActiveTcpListeners().Port
$port = if ($env:HAUNTING_PORT) { $env:HAUNTING_PORT } else { 5050..5054 | Where-Object { $_ -notin $usedPorts } | Select-Object -First 1 }
$data = if ($env:HAUNTING_DATA) { $env:HAUNTING_DATA } else { Join-Path $env:LOCALAPPDATA 'TheHaunting' }
$env:HAUNTING_PORT = $port
$env:HAUNTING_DATA = $data
$url = "http://localhost:$port/tv/"
New-Item -ItemType Directory -Force $data | Out-Null
$log = Join-Path $data 'server.log'

$server = Start-Process (Join-Path $PSScriptRoot 'TheHaunting.exe') -WorkingDirectory $PSScriptRoot -WindowStyle Hidden -RedirectStandardOutput $log -PassThru
try {
    $isReady = $false
    foreach ($attempt in 1..60) {
        if ($server.HasExited) { break }
        try {
            Invoke-WebRequest $url -UseBasicParsing -TimeoutSec 2 | Out-Null
            $isReady = $true
            break
        } catch {
            Start-Sleep -Milliseconds 500
        }
    }
    if (-not $isReady) {
        Write-Host "The game couldn't start. Details are in $log"
        Read-Host 'Press Enter to close'
        exit 1
    }

    $browser = @(
        "$env:ProgramFiles\Google\Chrome\Application\chrome.exe"
        "${env:ProgramFiles(x86)}\Google\Chrome\Application\chrome.exe"
        "$env:LOCALAPPDATA\Google\Chrome\Application\chrome.exe"
        "$env:ProgramFiles\BraveSoftware\Brave-Browser\Application\brave.exe"
        "${env:ProgramFiles(x86)}\Microsoft\Edge\Application\msedge.exe"
        "$env:ProgramFiles\Microsoft\Edge\Application\msedge.exe"
    ) | Where-Object { Test-Path $_ } | Select-Object -First 1

    Write-Host 'Joe''s Games Night is running. Keep this window open while you play.'
    if ($browser) {
        Write-Host 'Press Alt+F4 on the TV screen to stop.'
        $profileFolder = Join-Path $data 'browser'
        # A TV screen left over from last time would take over from the new one, which then looks as if it's been closed.
        Get-CimInstance Win32_Process -Filter "Name = '$(Split-Path $browser -Leaf)'" | Where-Object { $_.CommandLine -and $_.CommandLine.Contains($profileFolder) } |
            ForEach-Object { Stop-Process -Id $_.ProcessId -Force -ErrorAction SilentlyContinue }
        Start-Process $browser -Wait -ArgumentList '--kiosk', '--no-first-run', '--autoplay-policy=no-user-gesture-required', "--user-data-dir=`"$profileFolder`"", $url
    } else {
        Start-Process $url
        Read-Host 'Press F11 in the browser for full screen. Press Enter here to stop the game'
    }
} finally {
    if (-not $server.HasExited) {
        Stop-Process -Id $server.Id
    }
}
