# Bigger Zoom Out

An Oxygen Not Included mod that lets the camera zoom out further than the game's limit (orthographic size 20).

## Settings

`config.json` in the installed mod folder:

```json
{ "MaxZoomOut": 120.0 }
```

The install copies the `config.json` saved here (120) unless one is already there. Without the file the mod uses 60.

Allowed range 20 to 400. Restart the game after changing it.

## Build and install

```
dotnet build -c Release -t:Install
```

Installs to `Documents\Klei\OxygenNotIncluded\mods\Local\BiggerZoomOut`. Pass `-p:GameDir=...` if the game is not in the default Steam folder.

## How it works

Two Harmony patches on `CameraController`: a postfix on `OnPrefabInit` raises the zoom limit before the saved zoom is restored, and a prefix on `SetMaxOrthographicSize` turns the game's resets back to 20 (after story cinematics) into the configured limit. Smaller limits that cinematics set on purpose are left alone.
