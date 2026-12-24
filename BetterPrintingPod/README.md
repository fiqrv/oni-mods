# Better Printing Pod

An Oxygen Not Included mod for choosing what the Printing Pod prints:

- Every recurring Printing Pod selection offers **1 duplicant and 1 item** (the game normally offers 4 choices).
- The item card has a **gear button** that lists every care package the game could print at that moment, in its normal amount. The game's own cycle, discovery and DLC conditions still apply. Click one to put it on the card.
- Duplicant cards, on the Printing Pod and on the new-colony screen, have a **gear button** next to the rename pencil. It opens a window where you can edit interests, traits, the stress reaction and the overjoyed response. Changes apply at once.

The new-colony screen still offers 3 duplicants. Rerolling one there replaces it, edits included. If care packages are switched off in the colony's settings, the game's normal 3 duplicants are offered.

## Rules

The duplicant editor only offers what the game itself could roll: traits for the DLC in use that don't clash with the duplicant's other traits or interests, up to 4 traits. The traits a duplicant was rolled with stay on offer too, unless they now clash. On the new-colony screen the list leaves out the traits that stop a duplicant digging or building, as the game does. Bionic duplicants always keep one bug and one booster, so theirs can be swapped but not added or removed.

A duplicant has 1 to 3 interests. Skill points follow the game's own bonus (7 for one interest, 3 each for two, 1 each for three), and any extra points the duplicant rolled are carried over. Changing traits doesn't change skill points.

Bionic duplicants have no interests and a fixed stress reaction, so for them only traits and the overjoyed response can be edited.

On the Printing Pod, the window can also switch between a standard and a bionic duplicant (with the Bionic Booster Pack). The new-colony screen has the game's own dropdown for that. Switching swaps in a different duplicant, because each one in the game is either standard or bionic. Switching back returns the earlier duplicant with its edits.

Don't run it together with Duplicant Stat Selector (DSS), which changes the same screen.

## Build and install

```
dotnet build -c Release -t:Install
```

Installs to `Documents\Klei\OxygenNotIncluded\mods\Local\BetterPrintingPod`. Pass `-p:GameDir=...` if the game is not in the default Steam folder.

## Check against the game

After a game update, this applies the patches to the installed game's code without starting it:

```
dotnet run --project tests -- "C:\Program Files (x86)\Steam\steamapps\common\OxygenNotIncluded\OxygenNotIncluded_Data\Managed" bin\Release\BetterPrintingPod.dll
```
