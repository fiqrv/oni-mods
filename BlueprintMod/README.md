# Blueprint Mod (Oxygen Not Included)

Copy an area of your base into a named blueprint file, then paste it as build orders in any colony.

## In game

Two buttons are added to the tool bar at the bottom right (after Dig, Cancel, Deconstruct...):

| Button | Hotkey | What it does |
| --- | --- | --- |
| **Save Blueprint** | Ctrl+Shift+C | Drag a box over buildings, release, type a name, press Enter |
| **Paste Blueprint** | Ctrl+Shift+V | A blue box follows the cursor; left-click places build orders |

While pasting, a panel on the left shows (drag its title bar to move it):
- the blueprint name with **<** / **>** to switch blueprints (or **[** / **]**),
- every material the blueprint uses, with **<** / **>** to swap it for another valid material.
  Each line shows how much of the chosen material this world has. Red means not enough.

If the saved material isn't plentiful enough on the current world (common in Spaced Out),
the mod picks the most plentiful valid material for that slot automatically. Your manual
picks are remembered per blueprint until you quit the game.

**Rename** and **Delete** sit under the blueprint name. Delete asks for a second click
("CONFIRM DELETE?", 3 seconds) and moves the file to `Blueprints\_deleted`, so it can be
restored by moving it back.

**Esc** or right-click leaves either tool.

- Saves every player building whose origin cell is inside the box: its type, rotation, materials,
  skin, and how its pipes, wires and rails connect.
- Pasting uses the build priority currently selected in the build menu.
- Buildings that are blocked (solid tiles, other buildings, or nothing to stand on yet) are skipped;
  the popup says how many. Once the tiles are built, paste again on the same spot to fill in the rest.
  Anything already placed is just skipped.
- Buildings you haven't researched yet are skipped.

Blueprints are saved as JSON in `Documents\Klei\OxygenNotIncluded\Blueprints`.

## Build

Needs the .NET SDK and the game installed through Steam.

```
dotnet build -c Release
```

Install into the game's local mods folder (pass `-p:ModInstallDir=...` if Documents is somewhere else):

```
dotnet build -c Release -t:Install
```

If the game is somewhere else, add `-p:GameDir="D:\...\OxygenNotIncluded"`.

## Custom icons

Put `save_blueprint.png` and `paste_blueprint.png` (square, transparent background, any size)
in the mod's `icons` folder and restart the game. Without them the built-in icons are used.
On load the mod writes the size of the game's own tool icons to Player.log
(`[BlueprintMod] Native tool icon sprites: ...`).

## Tests

```
dotnet run --project tests
```
