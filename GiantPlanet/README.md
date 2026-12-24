# Giant Planet

An Oxygen Not Included mod that makes planets bigger in new colonies, adds a start with 29 planets, and stops empty planets from slowing the game down.

| Planet | Normal size | With this mod |
| --- | --- | --- |
| Starting planet, Classic style | 240 x 380 | unchanged |
| Starting planet, Spaced Out! style (Ceres, Relica, Marinea, Terra and so on) | 160 x 274 | 240 x 380 |
| Starting planet, small moonlet starts | 128 x 153 | 240 x 380 |
| DLC fragment planets (Ceres, Relica, Marinea in Asteroid Remix) | 64 x 128 | 128 x 256 |
| Every other planet on the star map | 64 x 96 to 160 x 176 | 1.5 times as wide and tall |

Bigger planets also roll more optional geysers and more world trait features. The number of planets and their places on the star map don't change.

Sizes are fixed when a colony is created, so existing colonies keep theirs. A colony made with the mod keeps its big planets if the mod is removed. Starts in The Lab and base game starts (256 x 384) are left alone.

## Marinea Grand Tour

A Classic style start with 29 planets: Marinea (240 x 380) plus every planet that is not itself a start, at normal sizes. The star map has 14 rings instead of 12 and one of each of the 29 harvestable space POIs a new map can have. Demolior is on its way, with its usual difficulty setting. Needs Spaced Out! and the Frosty, Prehistoric and Aquatic planet packs.

- Keep the mod on to play a Grand Tour colony.
- Every planet has the Geoactive trait on top of the traits it rolls by itself, up to 4 more geysers each where there is room. The game normally allows it on the start only. Geodormant, which only the start can roll, is dropped because the two are opposites. Set `GrandTourGeoactive` to false to turn this off.
- No planet is Metal Poor. A planet that rolls it gets another trait from its own list instead. Set `GrandTourNoMetalPoor` to false to turn this off.
- Only Marinea and one other planet have teleporters, as on normal maps, because a teleporter picks its destination from whatever receivers exist.
- If a planet can't be generated, the mod tries that planet again with another seed. Without this about half of all seeds failed. The same colony seed still gives the same map.
- The DLC fragment and DLC biome options are locked, since all three DLCs are already on the map. Databanks use the Ceres look.

## Empty planets are paused

The game runs liquid, gas and heat physics on every discovered planet. The mod skips planets with no duplicants, robots or player-made buildings, except the starting planet and the one on screen. They carry on as soon as someone arrives, something is built or you look at them. While paused, geysers there add nothing and temperatures stay still. This works in existing colonies.

## Settings

`config.json` appears in the mod's folder after the first run. Restart the game after changing it.

- `StartingPlanetScale` (1 to 1.5, default 1): extra multiplier for the starting planet, Classic style included
- `DlcFragmentScale` (1 to 3, default 2)
- `OtherPlanetScale` (1 to 2, default 1.5)
- `PauseEmptyPlanets` (default true)
- `GrandTourGeoactive` (default true)
- `GrandTourNoMetalPoor` (default true)

Only the default sizes have been tested.

## Build and install

```
dotnet build -c Release -t:Install
```

Installs to `Documents\Klei\OxygenNotIncluded\mods\Local\GiantPlanet`. Pass `-p:GameDir=...` if the game is not in the default Steam folder.

## Check against the game

After a game update, this runs the installed game's own world generator with the mod's sizes, without starting the game. It works on a patched copy of the game's files in a scratch folder (use a new one after each update) and doesn't touch saves.

```
dotnet build tests -c Release
copy bin\Release\GiantPlanet.dll tests\bin\Release\net10.0\
tests\bin\Release\net10.0\WorldGenCheck.exe "C:\Program Files (x86)\Steam\steamapps\common\OxygenNotIncluded" %TEMP%\giantplanet mod 4 AquaticSpacedOut mix,fast
```

`GrandTour stories,load,pause` checks the 29 planet start and the pause.

Use `vanilla` instead of `mod` to compare: the game itself fails on some seeds too.
