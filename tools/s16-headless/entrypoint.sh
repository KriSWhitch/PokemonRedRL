#!/bin/sh
set -eu

if [ ! -r /input/game.gb ]; then
    echo "A readable ROM must be mounted at /input/game.gb" >&2
    exit 1
fi

exec 9>/work/.s16.lock
if ! flock -n 9; then
    echo "The working directory is already in use" >&2
    exit 1
fi

if [ -e /work/game.gb ] || [ -L /work/game.gb ]; then
    if [ ! -f /work/game.gb ] || [ -L /work/game.gb ] || ! cmp -s /input/game.gb /work/game.gb; then
        echo "The existing working ROM does not match the mounted ROM" >&2
        exit 1
    fi
else
    if [ -e /work/game.sav ] || [ -L /work/game.sav ]; then
        echo "Refusing to attach an unassociated working save" >&2
        exit 1
    fi
    cp /input/game.gb /work/game.gb
fi
cd /work
stdbuf -oL -eL mgba-headless --script /bridge/scripts/mgba_socket.lua /work/game.gb &
emulator=$!
proxy=
cleanup() {
    rm -f /tmp/mgba-ready
    if [ -n "$proxy" ]; then kill "$proxy" 2>/dev/null || true; fi
    kill -INT "$emulator" 2>/dev/null || true
    for attempt in $(seq 1 50); do
        if ! kill -0 "$emulator" 2>/dev/null; then break; fi
        sleep 0.1
    done
    kill "$emulator" 2>/dev/null || true
    wait "$emulator" 2>/dev/null || true
    if [ -n "$proxy" ]; then wait "$proxy" 2>/dev/null || true; fi
}
trap cleanup EXIT
trap 'exit 0' INT TERM

ready=false
for attempt in $(seq 1 10); do
    if ! kill -0 "$emulator" 2>/dev/null; then
        echo "Headless mGBA exited before bridge readiness" >&2
        exit 1
    fi
    response=$({ printf 'ping\n'; sleep 2; } | timeout 3 socat - TCP:127.0.0.1:12345 2>/dev/null || true)
    if [ "$response" = pong ]; then
        ready=true
        break
    fi
    sleep 1
done
if [ "$ready" != true ]; then
    echo "Headless mGBA bridge did not become ready" >&2
    exit 1
fi

socat TCP-LISTEN:23456,bind=0.0.0.0,reuseaddr,fork,max-children=1 TCP:127.0.0.1:12345 &
proxy=$!
sleep 1
if ! kill -0 "$proxy" 2>/dev/null; then
    echo "Headless mGBA TCP forwarder failed to start" >&2
    exit 1
fi
touch /tmp/mgba-ready
while kill -0 "$emulator" 2>/dev/null && kill -0 "$proxy" 2>/dev/null; do
    sleep 1
done
echo "Headless mGBA or its TCP forwarder exited" >&2
exit 1
