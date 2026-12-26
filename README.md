# ONI mods

My own Oxygen Not Included mods. Made for game build 766861.

| Folder | Mod | Version |
| --- | --- | --- |
| [BlueprintMod](BlueprintMod) | Save an area as a blueprint and paste it as build orders | 1.3.1 (rewritten, not tried in the game yet) |
| [BiggerZoomOut](BiggerZoomOut) | Zoom the camera out further | 1.0.0 |
| [BetterPrintingPod](BetterPrintingPod) | Choose what the Printing Pod prints | 1.4.0 |
| [GiantPlanet](GiantPlanet) | Bigger planets, a 29 planet start, paused empty planets | 1.3.0 |

## Also here

- [Blueprints](Blueprints): blueprints saved with Blueprint Mod 1.3.0. They go in `Documents\Klei\OxygenNotIncluded\Blueprints`.
- [BlueprintSite](BlueprintSite): a picture book of builds. Open `index.html` in a browser; `starter-backup.json` is its backup file.

## Install on a new computer

Needs the game (Steam) and the .NET SDK. In each mod's folder:

```
dotnet build -c Release -t:Install
```

Then turn the mods on in the game's Mods menu and restart. If the game is not in the default Steam folder, add `-p:GameDir="D:\...\OxygenNotIncluded"`. If Documents is somewhere else (OneDrive, for example), add `-p:ModInstallDir="...\mods\Local\<mod folder name>"`.

The game's own files are not part of this repository.

## Status and known gaps

All four mods build without warnings against game build 766861, and all their patches apply to it (see below). None of these builds has been tried in the running game yet.

- **BiggerZoomOut, BetterPrintingPod, GiantPlanet**: recovered by replaying the original edits. The GiantPlanet world generation check has not been run again since.
- **BlueprintMod**: `src/PastePanel.cs`, the first part of `src/Patches.cs` (up to `Game_DestroyInstances_Patch`), the project file and the icons are original. Everything else is a rewrite, checked against the decompiled game.

Try these in BlueprintMod in the game: the tool bar icons, the size and position of the blue box, typing a name, pasting rotated buildings, buildings with automation ports, and pipes and wires. A pipe or wire cut by the edge of the saved box keeps its connection to the outside.

The blueprints in [Blueprints](Blueprints) were saved with the original 1.3.0, whose source is on another computer. The rewrite here (1.3.1) cannot read them: the JSON fields in `Blueprint.cs` differ.

## Check against the game

Do this after a game update. It applies a mod's patches to the installed game's code without starting the game, for example:

```
dotnet run --project PatchCheck -c Release -- "C:\Program Files (x86)\Steam\steamapps\common\OxygenNotIncluded\OxygenNotIncluded_Data\Managed" BlueprintMod\bin\Release\BlueprintMod.dll
```

BetterPrintingPod and GiantPlanet have more checks, described in their READMEs. After installing, start the game once and look for `[BlueprintMod]`, `[BiggerZoomOut]`, `[BetterPrintingPod]` and `[GiantPlanet]` lines in `Player.log`.
