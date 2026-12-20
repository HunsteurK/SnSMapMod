# SnsMapMod

In-game map for **Salt and Sacrifice** (Ska Studios): minimap and full map with your position,
bosses, NPCs, doors, mages, chests, mage clues and your lost salt. Nexus Mods page:
https://www.nexusmods.com/saltandsacrifice/mods/50

Since version 2.0 it is a **BepInEx 6 plugin** and needs
[Sacrificed BepInEx](https://www.nexusmods.com/saltandsacrifice/mods/43). No game file is modified
or included.

## Files

| File | What it does |
|---|---|
| `SnsMapMod/Plugin.cs` | BepInEx entry point. Adds a Harmony postfix to `ProjectMage.GameVersion.Draw()` (called once per frame inside the HUD sprite batch) that calls `MapOverlay.Draw()`. |
| `SnsMapMod/MapOverlay.cs` | The map: reads the loaded level and the game state, draws the minimap / full map, reads the keys M, N and 1-8. |
| `tools/strings.py` | Source of the translated texts (12 languages) that are in `MapOverlay.cs`. |

The plugin makes no network access and writes only in `%LOCALAPPDATA%\SnsMapMod`
(explored map, filters, error log).

## Build

Deterministic: the same sources give a byte-identical `SnsMapMod.dll`.

Requirements (Linux): the .NET SDK (only its Roslyn compiler is used), Mono's .NET 4.5 reference
assemblies (`mono-devel`), the game's DLLs (only referenced) and `BepInEx/core` from Sacrificed BepInEx.

```
GAME="/path/to/Project Mage" BEPINEX="/path/to/BepInEx/core" ./build.sh
```

Release 2.0:

```
fefb971f01a7065d1ff309446ccde9c9c414d1a2eee5b665892d34bad127b558  SnsMapMod.dll
```

Version 1.x (standalone installer that patched `ProjectMage.exe` with Mono.Cecil) is in the git
history.
