# ONI mods

My own Oxygen Not Included mods. Made for game build 766861.

| Folder | Mod | Version |
| --- | --- | --- |
| [BlueprintMod](BlueprintMod) | Save an area as a blueprint and paste it as build orders | 1.3.1 (rewritten, not built or tested yet) |
| [BiggerZoomOut](BiggerZoomOut) | Zoom the camera out further | 1.0.0 |
| [BetterPrintingPod](BetterPrintingPod) | Choose what the Printing Pod prints | 1.4.0 |
| [GiantPlanet](GiantPlanet) | Bigger planets, a 29 planet start, paused empty planets | 1.3.0 |

## Install on a new computer

Needs the game (Steam) and the .NET SDK. In each mod's folder:

```
dotnet build -c Release -t:Install
```

Then turn the mods on in the game's Mods menu and restart. If the game is not in the default Steam folder, add `-p:GameDir="D:\...\OxygenNotIncluded"`. If Documents is somewhere else (OneDrive, for example), add `-p:ModInstallDir="...\mods\Local\<mod folder name>"`.

The game's own files are not part of this repository.

## Status and known gaps

As of the first backup, nothing here has been compiled against the game since it was recovered.

- **BiggerZoomOut, BetterPrintingPod, GiantPlanet**: recovered by replaying the original edits. They should build as they are. `BiggerZoomOut/BiggerZoomOut.csproj` has one new step: it installs `config.json` (zoom 120) if none is there yet.
- **BlueprintMod**: `src/PastePanel.cs`, the first part of `src/Patches.cs` (up to `Game_DestroyInstances_Patch`), the project file and the icons are original. `README.md` and the project file have small edits. Everything else is a rewrite, made without the game's DLLs, so expect compile errors. `tests` (material choice only) passes.

Check these in BlueprintMod against the game's code (decompile `Assembly-CSharp.dll` and `Assembly-CSharp-firstpass.dll`, for example with ilspycmd):

- `BlueprintOps.cs`: `BuildingDef.IsValidPlaceLocation` and `TryPlace` signatures, and whether passing `BuildingPreview` as the source object gives right answers for rotated buildings and ports; the default skin id; `Techs.IsTechItemComplete`; how pipe, wire and rail connections are read and applied to build orders.
- `MaterialPlan.cs`: `MaterialSelector.GetValidMaterials`, including categories that join several with `&`; `WorldInventory.GetAmount`.
- `ToolButtons.cs`: `ToolMenu.CreateToolCollection`, the fallback icon names, and that tools are found by object name.
- `Patches.cs`: `KButtonEvent.IsAction` is the check that crashes on buttons without a hotkey.
- `Tools.cs`: `FileNameDialog` use, and that typing in it doesn't trigger game hotkeys.
- `PasteTool.cs`: position and size of the blue box, and that closing right after opening with no blueprints works.

The original 1.3.0 source and the blueprints saved with it are on another computer. The JSON field names in `Blueprint.cs` are new and may not match those files.

Checks that run without starting the game are described in the BetterPrintingPod and GiantPlanet READMEs. After installing, start the game once and look for `[BlueprintMod]`, `[BiggerZoomOut]`, `[BetterPrintingPod]` and `[GiantPlanet]` lines in `Player.log`.
