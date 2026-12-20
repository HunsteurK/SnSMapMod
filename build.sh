#!/bin/sh
# Builds SnsMapMod.dll, a BepInEx 6 plugin for Salt and Sacrifice (.NET Framework 4.5, deterministic).
# Needs:
#   - the .NET SDK (only for its Roslyn C# compiler, csc.dll)
#   - Mono's .NET 4.5 reference assemblies (package mono-devel: /usr/lib/mono/4.5-api)
#   - the game's own DLLs (folder "Project Mage"; use the unmodified ProjectMage.exe, which is
#     ProjectMage1.exe once Sacrificed BepInEx is installed), only referenced, never shipped
#   - BepInEx\core from Sacrificed BepInEx: https://www.nexusmods.com/saltandsacrifice/mods/43
#   - amione.SaS2ModOptions.dll from SaS2ModOptions: https://www.nexusmods.com/saltandsacrifice/mods/40
#     (only referenced: the map works without it, it is used for the in-game key binding menu)
# Usage: GAME="/path/to/Project Mage" BEPINEX="/path/to/BepInEx/core" MODOPTIONS="/path/to/amione.SaS2ModOptions.dll" ./build.sh
set -e
: "${GAME:?set GAME to the game folder}"
: "${BEPINEX:?set BEPINEX to the BepInEx/core folder}"
: "${MODOPTIONS:?set MODOPTIONS to amione.SaS2ModOptions.dll}"
EXE="$GAME/ProjectMage1.exe"; [ -f "$EXE" ] || EXE="$GAME/ProjectMage.exe"
CSC=${CSC:-$(ls -d /usr/lib/dotnet/sdk/*/Roslyn/bincore/csc.dll /usr/share/dotnet/sdk/*/Roslyn/bincore/csc.dll 2>/dev/null | head -1)}
R=${REFS:-/usr/lib/mono/4.5-api}
HERE=$(cd "$(dirname "$0")" && pwd)
mkdir -p "$HERE/out"
dotnet "$CSC" -nologo -noconfig -nostdlib+ -optimize+ -deterministic -target:library -out:"$HERE/out/SnsMapMod.dll" \
  -r:"$R/mscorlib.dll" -r:"$R/System.dll" -r:"$R/System.Core.dll" \
  -r:"$EXE" -r:"$GAME/EditorCommon.dll" -r:"$GAME/CommonMonoGame.dll" -r:"$GAME/MonoGame.Framework.dll" \
  -r:"$GAME/NetworkingCommon.dll" -r:"$BEPINEX/BepInEx.Core.dll" -r:"$BEPINEX/BepInEx.NET.Common.dll" -r:"$BEPINEX/0Harmony.dll" -r:"$MODOPTIONS" \
  "$HERE/SnsMapMod/MapOverlay.cs" "$HERE/SnsMapMod/MapConfig.cs" "$HERE/SnsMapMod/Plugin.cs"
cd "$HERE/out" && sha256sum SnsMapMod.dll
