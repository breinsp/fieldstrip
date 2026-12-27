#!/usr/bin/env bash
# Takes a picture of weapons: tools/shot.sh artifacts/a.png 1900x1300 --weapons=akm,p90 --turn=-22
cd "$(dirname "$0")/.." || exit 1
to=$1; size=$2; shift 2
timeout 60 tools/godot.sh --audio-driver Dummy --path . --resolution "$size" -- --shot="$to" "$@" 2>&1 | grep -iE "error|exception|\.json:"
exit "${PIPESTATUS[0]}"
