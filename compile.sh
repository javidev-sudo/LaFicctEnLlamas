#!/usr/bin/env bash
set -euo pipefail

SCRIPT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
UNITY_BIN="${UNITY_BIN:-$HOME/Unity/Hub/Editor/6000.6.7f1/Editor/Unity}"
LOG_FILE="$SCRIPT_DIR/Logs/CompilePlayer.log"

if [ ! -x "$UNITY_BIN" ]; then
    echo "Error: Unity Editor binary not found at $UNITY_BIN" >&2
    echo "Set UNITY_BIN=/path/to/Unity and retry." >&2
    exit 1
fi

if [ -e "$SCRIPT_DIR/Temp/UnityLockfile" ]; then
    echo "Error: Unity Editor is currently open (Temp/UnityLockfile exists)." >&2
    echo "Close Unity Editor first, or build from Unity menu: FICCT -> Rebuild Scene and Build Linux Player." >&2
    exit 1
fi

mkdir -p "$SCRIPT_DIR/Logs"

find_nix_fhs() {
    if command -v unityhub-fhs-env >/dev/null 2>&1; then
        command -v unityhub-fhs-env
        return 0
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

UNITY_ARGS=(
    -batchmode
    -quit
    -nographics
    -projectPath "$SCRIPT_DIR"
    -executeMethod FicctModulo236.Editor.FicctSceneGenerator.BuildSceneAndLinuxPlayer
    -logFile "$LOG_FILE"
)

echo "Compiling scene and Linux Player... (log: $LOG_FILE)"
if [ -e /etc/NIXOS ] && FHS_BIN="$(find_nix_fhs)"; then
    "$FHS_BIN" "$UNITY_BIN" "${UNITY_ARGS[@]}"
else
    "$UNITY_BIN" "${UNITY_ARGS[@]}"
fi

echo "Done! Run ./play.sh to launch the updated build."
