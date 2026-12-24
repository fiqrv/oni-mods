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
