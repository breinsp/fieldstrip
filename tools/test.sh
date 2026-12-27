#!/usr/bin/env bash
# Builds, then checks every weapon and every optic.
set -uo pipefail
cd "$(dirname "$0")/.."
dotnet build -v q -nologo || exit 1
[[ -d .godot/imported || -f .godot/global_script_class_cache.cfg ]] || tools/godot.sh --headless --path . --import > /dev/null 2>&1
tools/godot.sh --headless --audio-driver Dummy --path . res://test/Tests.tscn
