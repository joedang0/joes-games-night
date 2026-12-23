# Builds Games Night for the Steam Deck and for Windows. Each gets a folder and a zip in publish.
$root = Split-Path $PSScriptRoot
$packages = @(
    @{ Name = 'GamesNight-SteamDeck'; Runtime = 'linux-x64'; Launchers = @('start-games-night.sh') }
    @{ Name = 'GamesNight-Windows'; Runtime = 'win-x64'; Launchers = @('Play Games Night.bat', 'start-games-night.ps1') }
)
foreach ($package in $packages) {
    $target = Join-Path $root "publish\$($package.Name)"
    $zip = "$target.zip"
    if (Test-Path $target) {
        Remove-Item $target -Recurse -Force
    }
    if (Test-Path $zip) {
        Remove-Item $zip -Force
    }
    dotnet publish (Join-Path $root 'src\TheHaunting') -c Release -r $package.Runtime --self-contained -o $target -v:q
    if ($LASTEXITCODE -ne 0) {
        exit $LASTEXITCODE
    }
    foreach ($launcher in $package.Launchers) {
        Copy-Item (Join-Path $PSScriptRoot $launcher) $target
    }
    & "$env:SystemRoot\System32\tar.exe" -a -c -f $zip -C (Join-Path $root 'publish') $package.Name
    if ($LASTEXITCODE -ne 0) {
        exit $LASTEXITCODE
    }
    Write-Host "Ready: $zip"
}
