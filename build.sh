#!/bin/sh
# Builds SnsMapMod.dll, SnsMapInstaller.exe and Mono.Cecil.dll (.NET Framework 4.5) on Linux.
# Deterministic: the same sources give byte-identical files, so the release can be checked
# against this build (compare the SHA-256 sums printed at the end).
#
# Needs:
#   - the .NET SDK (only for its Roslyn C# compiler, csc.dll)
#   - Mono's .NET 4.5 reference assemblies (package mono-devel: /usr/lib/mono/4.5-api)
#   - the Mono.Cecil source: git clone https://github.com/jbevain/cecil
#     (the release uses commit f07b281813008364b504e8455d7102fe50d9d4e4, MIT licence)
#   - the game's own DLLs (Salt and Sacrifice folder, "Project Mage"), only referenced, never shipped
#
# Usage: GAME="/path/to/Project Mage" CECIL_SRC=/path/to/cecil ./build.sh
set -e
: "${GAME:?set GAME to the game folder (contains ProjectMage.exe)}"
: "${CECIL_SRC:?set CECIL_SRC to a clone of https://github.com/jbevain/cecil}"
CSC=${CSC:-$(ls -d /usr/lib/dotnet/sdk/*/Roslyn/bincore/csc.dll /usr/share/dotnet/sdk/*/Roslyn/bincore/csc.dll 2>/dev/null | head -1)}
R=${REFS:-/usr/lib/mono/4.5-api}
HERE=$(cd "$(dirname "$0")" && pwd)
OUT="$HERE/out"
mkdir -p "$OUT"
BASE="-nologo -noconfig -nostdlib+ -optimize+ -deterministic -r:$R/mscorlib.dll -r:$R/System.dll -r:$R/System.Core.dll"

# 1. Mono.Cecil (MIT), used by the installer to patch the player's own ProjectMage.exe
( cd "$CECIL_SRC" && dotnet "$CSC" $BASE -target:library -unsafe -publicsign -keyfile:cecil.snk \
    -out:"$OUT/Mono.Cecil.dll" ProjectInfo.cs \
    $(find Mono Mono.Cecil Mono.Cecil.Cil Mono.Cecil.Metadata Mono.Cecil.PE Mono.Collections.Generic \
           Mono.Security.Cryptography -name '*.cs' | LC_ALL=C sort) )

# 2. the map itself
dotnet "$CSC" $BASE -target:library -out:"$OUT/SnsMapMod.dll" \
  -r:"$GAME/ProjectMage.exe" -r:"$GAME/EditorCommon.dll" -r:"$GAME/CommonMonoGame.dll" \
  -r:"$GAME/MonoGame.Framework.dll" -r:"$GAME/NetworkingCommon.dll" "$HERE/SnsMapMod/MapOverlay.cs"

# 3. the installer
dotnet "$CSC" $BASE -target:exe -out:"$OUT/SnsMapInstaller.exe" -r:"$OUT/Mono.Cecil.dll" \
  "$HERE/SnsMapInstaller/Installer.cs"

cd "$OUT" && sha256sum Mono.Cecil.dll SnsMapMod.dll SnsMapInstaller.exe
