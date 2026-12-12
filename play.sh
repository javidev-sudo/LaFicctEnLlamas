#!/usr/bin/env bash
set -euo pipefail

SCRIPT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
PLAYER_BIN="$SCRIPT_DIR/Builds/FICCT_Modulo236.x86_64"

if [ ! -x "$PLAYER_BIN" ]; then
    echo "Error: $PLAYER_BIN not found or not executable." >&2
    echo "Build it first from Unity Editor (FICCT -> Rebuild Scene and Build Linux Player)." >&2
    exit 1
fi

DEFAULT_ARGS=(-screen-fullscreen 0 -screen-width 1280 -screen-height 720)

find_nix_fhs() {
    if command -v unityhub-fhs-env >/dev/null 2>&1; then
        command -v unityhub-fhs-env
        return 0
    fi
    if command -v unityhub >/dev/null 2>&1; then
        local resolved
        resolved="$(grep -o '/nix/store/[^ "]*unityhub-fhs-env[^ "]*/bin/unityhub-fhs-env' "$(command -v unityhub)" 2>/dev/null | head -n1 || true)"
        if [ -n "$resolved" ] && [ -x "$resolved" ]; then
            echo "$resolved"
            return 0
        fi
    fi
    local store_candidate
    store_candidate="$(ls -d /nix/store/*unityhub-fhs-env*/bin/unityhub-fhs-env 2>/dev/null | head -n1 || true)"
    if [ -n "$store_candidate" ] && [ -x "$store_candidate" ]; then
        echo "$store_candidate"
        return 0
    fi
    if command -v steam-run >/dev/null 2>&1; then
        command -v steam-run
        return 0
    fi
    return 1
}

if [ -e /etc/NIXOS ]; then
    if FHS_BIN="$(find_nix_fhs)"; then
        exec "$FHS_BIN" "$PLAYER_BIN" "${DEFAULT_ARGS[@]}" "$@"
    fi
    echo "Warning: Running on NixOS without unityhub-fhs-env or steam-run; SDL Wayland/X11 may fail." >&2
fi

exec "$PLAYER_BIN" "${DEFAULT_ARGS[@]}" "$@"
