#!/bin/bash
# Type-check GRAVITO C# against Unity API stubs (no Unity needed).
set -e
ROOT="$(cd "$(dirname "$0")/../.." && pwd)"
OUT="$ROOT/Tools/stubcheck/out"; mkdir -p "$OUT"
mcs -nologo -target:library -langversion:7.2 -r:System.Runtime.Serialization -warn:4 -nowarn:0108,0114 \
  -define:UNITY_6000_0_OR_NEWER\;UNITY_2023_1_OR_NEWER\;UNITY_EDITOR\;ENABLE_LEGACY_INPUT_MANAGER \
  -out:"$OUT/check.dll" "$ROOT/Tools/stubcheck/UnityStubs.cs" $(find "$ROOT/Assets" -name '*.cs')
echo "stubcheck: OK"
