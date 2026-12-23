# Builds the game for the Steam Deck. Copy the resulting publish\TheLastBroadcast folder onto the Deck.
$root = Split-Path $PSScriptRoot
$target = Join-Path $root 'publish\TheLastBroadcast'
if (Test-Path $target) {
    Remove-Item $target -Recurse -Force
}
dotnet publish (Join-Path $root 'src\TheHaunting') -c Release -r linux-x64 --self-contained -o $target -v:q
if ($LASTEXITCODE -ne 0) {
    exit $LASTEXITCODE
}
Copy-Item (Join-Path $PSScriptRoot 'start-last-broadcast.sh') $target
Write-Host "Ready: $target"
