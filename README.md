# SnsMapMod

In-game map for **Salt and Sacrifice** (Ska Studios): minimap and full map with your position,
bosses, NPCs, doors, mages, chests, mage clues, Tomes of Fates and your lost salt. Nexus Mods page:
https://www.nexusmods.com/saltandsacrifice/mods/50

Since version 2.0 it is a **BepInEx 6 plugin** and needs
[Sacrificed BepInEx](https://www.nexusmods.com/saltandsacrifice/mods/43). No game file is modified
or included.

## Files

| File | What it does |
|---|---|
| `SnsMapMod/Plugin.cs` | BepInEx entry point. Adds a Harmony postfix to `ProjectMage.GameVersion.Draw()` (called once per frame inside the HUD sprite batch) that calls `MapOverlay.Draw()`. |
| `SnsMapMod/MapOverlay.cs` | The map: reads the loaded level and the game state, draws the minimap / full map, zoom and panning. |
| `SnsMapMod/MapConfig.cs` | Settings and key bindings (`BepInEx/config/hunsteur.snsmapmod.cfg`). When [SaS2ModOptions](https://www.nexusmods.com/saltandsacrifice/mods/40) is installed, they are also registered in its in-game menu (keyboard and gamepad bindings). Optional: without it the map reads the .cfg file itself. |
| `tools/strings.py` | Source of the translated texts (12 languages) that are in `MapOverlay.cs`. |

The plugin makes no network access and writes only its BepInEx config file and `%LOCALAPPDATA%\SnsMapMod`
(explored map, filters, error log).

## Build

Deterministic: the same sources give a byte-identical `SnsMapMod.dll`.

Requirements (Linux): the .NET SDK (only its Roslyn compiler is used), Mono's .NET 4.5 reference
assemblies (`mono-devel`), the game's DLLs (only referenced), `BepInEx/core` from Sacrificed BepInEx and
`amione.SaS2ModOptions.dll` (only referenced).

```
GAME="/path/to/Project Mage" BEPINEX="/path/to/BepInEx/core" MODOPTIONS="/path/to/amione.SaS2ModOptions.dll" ./build.sh
```

Release 2.2:

```
0e1fe30010e427f0170a343ec6ab5307148ef896c84fc8e8e73ebdfb0d7a4ded  SnsMapMod.dll
```

Version 1.x (standalone installer that patched `ProjectMage.exe` with Mono.Cecil) is in the git
history.
