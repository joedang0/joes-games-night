#!/usr/bin/env bash
# Starts Games Night on the Steam Deck and opens the TV screen. Closing the TV screen stops the game.
cd "$(dirname "$(readlink -f "$0")")" || exit 1

if pgrep -x TheHaunting > /dev/null 2>&1; then
    echo "Joe's Games Night is already running. Close it first, or restart the Deck."
    exit 1
fi

# Steam uses port 8080 for itself, so stay away from it and take the first port nobody is using.
if [ -z "$HAUNTING_PORT" ]; then
    for HAUNTING_PORT in 5050 5051 5052 5053 5054; do
        (exec 3<>"/dev/tcp/127.0.0.1/$HAUNTING_PORT") 2> /dev/null || break
    done
fi
export HAUNTING_PORT
export HAUNTING_DATA="${HAUNTING_DATA:-$HOME/.local/share/the-last-broadcast}"
mkdir -p "$HAUNTING_DATA"
url="http://localhost:$HAUNTING_PORT/tv/"

chmod +x TheHaunting
rm -f "$HAUNTING_DATA/server.log"
./TheHaunting > "$HAUNTING_DATA/server.log" 2>&1 &
server=$!

tv_screen="--user-data-dir=$HAUNTING_DATA/browser"
is_tv_open() { pgrep -f -- "$tv_screen" > /dev/null; }

# A TV screen left over from last time would take over from the new one, which then looks as if it's been closed.
close_tv() {
    pkill -f -- "$tv_screen"
    for _ in $(seq 20); do
        is_tv_open || return
        sleep 0.25
    done
    pkill -9 -f -- "$tv_screen"
}

clean_up() {
    trap '' HUP INT TERM
    close_tv
    kill "$server" 2> /dev/null
    ./TheHaunting restore-tv > /dev/null 2>&1
}
trap clean_up EXIT
trap exit HUP INT TERM

# The game writes its addresses to the log once it's ready.
for _ in $(seq 60); do
    grep -qs "^TV:" "$HAUNTING_DATA/server.log" && break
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

chrome_options=(--kiosk --no-first-run --autoplay-policy=no-user-gesture-required "$tv_screen" "$url")
browser=()
for app in chromium brave-browser brave google-chrome; do
    if command -v "$app" > /dev/null; then
        browser=("$app")
    fi
done
for app in org.chromium.Chromium com.brave.Browser com.google.Chrome; do
    if flatpak info "$app" > /dev/null 2>&1; then
        browser=(flatpak run --filesystem="$HAUNTING_DATA" "$app")
    fi
done

if [ ${#browser[@]} -gt 0 ]; then
    # Fill the TV instead of copying the Deck's taller screen. Set HAUNTING_KEEP_DISPLAY=1 to leave the screens alone.
    if [ -z "$HAUNTING_KEEP_DISPLAY" ]; then
        ./TheHaunting fill-tv
    fi
    close_tv
    "${stay_awake[@]}" "${browser[@]}" "${chrome_options[@]}"
    while is_tv_open && kill -0 "$server" 2> /dev/null; do
        sleep 1
    done
    exit
fi

echo "Chrome or Brave isn't installed. Get one from the Discover store, or open $url in another browser and press F11."
echo "Press Ctrl+C to stop the game."
"${stay_awake[@]}" tail --pid="$server" -f /dev/null
