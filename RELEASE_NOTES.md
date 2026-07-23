# Scav.ExtremeSettings 0.2.0

## Summary

Scav.ExtremeSettings is a BepInEx 5 preloader patcher that expands 29 configured vanilla float run-setting ranges before the game assembly loads. The installed game assembly is not modified.

The expanded sliders were runtime tested, and static IL verification passes for all 29 definitions. See `README.md` for the full vanilla/default and expanded ranges.

## Installation

Extract the release and run `install-extreme-settings.cmd` for automatic installation.

For manual installation, copy these files into the game directory:

```text
BepInEx/patchers/Scav.ExtremeSettings.Patcher.dll
BepInEx/config/Scav.ExtremeSettings.json
```

Remove any superseded `BepInEx/plugins/Scav.ExtremeSettings.dll`, if present. Restart the game after changing the JSON configuration.
