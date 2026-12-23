#!/usr/bin/env bash
# Starts Games Night on the Steam Deck and opens the TV screen. Closing the TV screen stops the game.
cd "$(dirname "$(readlink -f "$0")")" || exit 1

export HAUNTING_PORT="${HAUNTING_PORT:-8080}"
export HAUNTING_DATA="${HAUNTING_DATA:-$HOME/.local/share/the-last-broadcast}"
mkdir -p "$HAUNTING_DATA"
url="http://localhost:$HAUNTING_PORT/tv/"

chmod +x TheHaunting
./TheHaunting > "$HAUNTING_DATA/server.log" 2>&1 &
server=$!
trap 'kill "$server" 2>/dev/null' EXIT

for _ in $(seq 60); do
    (exec 3<>"/dev/tcp/127.0.0.1/$HAUNTING_PORT") 2> /dev/null && break
    if ! kill -0 "$server" 2>/dev/null; then
        echo "The game couldn't start. Details are in $HAUNTING_DATA/server.log"
        exit 1
    fi
    sleep 0.5
done

stay_awake=()
if command -v systemd-inhibit > /dev/null; then
    stay_awake=(systemd-inhibit --what=idle:sleep --who="Joe's Games Night" --why="A game is running")
fi

chrome_options=(--kiosk --no-first-run --autoplay-policy=no-user-gesture-required --user-data-dir="$HAUNTING_DATA/browser" "$url")
for app in com.google.Chrome org.chromium.Chromium; do
    if flatpak info "$app" > /dev/null 2>&1; then
        "${stay_awake[@]}" flatpak run --filesystem="$HAUNTING_DATA" "$app" "${chrome_options[@]}"
        exit
    fi
done
for browser in google-chrome chromium; do
    if command -v "$browser" > /dev/null; then
        "${stay_awake[@]}" "$browser" "${chrome_options[@]}"
        exit
    fi
done

echo "Chrome isn't installed. Get it from the Discover store, or open $url in another browser and press F11."
echo "Press Ctrl+C to stop the game."
"${stay_awake[@]}" tail --pid="$server" -f /dev/null
