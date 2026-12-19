# SnsMapMod

In-game map for **Salt and Sacrifice** (Ska Studios): minimap and full map with your position,
bosses, NPCs, doors, mages, chests, mage clues and your lost salt. Nexus Mods page:
https://www.nexusmods.com/saltandsacrifice/mods/50

No game file is included anywhere. The installer patches the player's own `ProjectMage.exe`.

## What is in the release

| File | Built from | What it does |
|---|---|---|
| `SnsMapMod.dll` | `SnsMapMod/MapOverlay.cs` | Draws the map. Called once per frame by the game after the patch. |
| `SnsMapInstaller.exe` | `SnsMapInstaller/Installer.cs` | Console program. Copies `ProjectMage.exe` to `original.exe`, then adds one call to `SnsMapMod.MapOverlay.Draw()` right after `ProjectMage.GameVersion.Draw()` in `ProjectMage.director.GameDraw.DrawGame()`. Uninstall copies `original.exe` back and deletes the mod files. |
| `Mono.Cecil.dll` | https://github.com/jbevain/cecil, commit `f07b281813008364b504e8455d7102fe50d9d4e4` (MIT) | Library the installer uses to read and write the .NET executable. |

What the programs do **not** do: no network access, no registry writes (the installer only *reads*
Steam's install path from `HKCU\Software\Valve\Steam`), no other process started, no file touched
outside the game folder except the mod's own settings in `%LOCALAPPDATA%\SnsMapMod`
(explored map, filters, error log).

`tools/strings.py` is the source of the translated map texts (12 languages) that are in `MapOverlay.cs`.

## Build

The build is deterministic: the same sources give byte-identical files, so the files on Nexus can
be checked against your own build.

Requirements (Linux):
- .NET SDK (only its Roslyn compiler `csc.dll` is used)
- Mono's .NET 4.5 reference assemblies (`mono-devel`, folder `/usr/lib/mono/4.5-api`)
- a clone of Mono.Cecil: `git clone https://github.com/jbevain/cecil && git -C cecil checkout f07b281813008364b504e8455d7102fe50d9d4e4`
- the game's DLLs (only referenced, never copied): `ProjectMage.exe`, `EditorCommon.dll`,
  `CommonMonoGame.dll`, `MonoGame.Framework.dll`, `NetworkingCommon.dll`

```
GAME="/path/to/Project Mage" CECIL_SRC=/path/to/cecil ./build.sh
```

The three files are written to `out/` and their SHA-256 sums are printed. Release 6.2:

```
1374f519aa11a3eaeeb7b3bbf40983c57273817c2a9ef88ba48e5fa02bea7d8b  Mono.Cecil.dll
472c2a94c5b3e9876ee3fc4128fd51170c635e0f49d155ea2580e6838fe770ac  SnsMapMod.dll
158b3bf6ab4155fdb1436d41cc9de4b8516be345bc3813279ef8aaeb705e34ba  SnsMapInstaller.exe
```

`SnsMapMod.dll` also depends on the game version it was compiled against (Steam build of
December 2026); `Mono.Cecil.dll` and `SnsMapInstaller.exe` do not.
