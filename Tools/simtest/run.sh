#!/bin/bash
# Build and run the headless simulator tools: run.sh tests | verify | search <stageId> ...
set -e
ROOT="$(cd "$(dirname "$0")/../.." && pwd)"
OUT="$ROOT/Tools/simtest/out"; mkdir -p "$OUT"
mcs -nologo -optimize+ -langversion:7.2 -r:System.Runtime.Serialization -out:"$OUT/simtest.exe" \
  "$ROOT/Assets/GRAVITO/Scripts/Core/CampaignSave.cs" \
  "$ROOT/Assets/GRAVITO/Scripts/Core/FlightReplay.cs" \
  "$ROOT"/Tools/simtest/*.cs "$ROOT"/Assets/GRAVITO/Scripts/Sim/*.cs "$ROOT"/Assets/GRAVITO/Scripts/Data/*.cs
mono "$OUT/simtest.exe" "$@"
