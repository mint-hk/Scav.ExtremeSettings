# Scav.ExtremeSettings

Release `0.2.0`.

`Scav.ExtremeSettings` is a BepInEx 5 preloader patcher for the Casualties Unknown Demo. It expands 29 configured vanilla float run-setting ranges in memory before the game assembly loads; the installed game assembly is not modified.

## Settings

| Key | Vanilla type/range/default | Expanded range | Meaning |
| --- | --- | --- | --- |
| `baselootdensity` | float, `0..2`, default `1` | `0..10` | Base loot density |
| `lootmultiplier` | float, `0..1`, default `1` | `0..10` | Loot multiplier |
| `basetrapdensity` | float, `0..3`, default `1` | `0..10` | Base trap multiplier (`10x` = 1000% of normal) |
| `trapincrease` | float, `0..1`, default `0` | `0..10` | Trap increase |
| `timelimit` | float, `5..300`, default `60` | `1..1440` | Run time limit (minutes) |
| `xpgain` | float, `0..5`, default `1` | `0..20` | XP gain |
| `metabolismrate` | float, `0.1..2`, default `1` | `0.01..10` | Metabolism rate |
| `healingrate` | float, `0.1..3`, default `1` | `0.01..10` | Healing rate |
| `fracturepain` | float, `0..1.5`, default `1` | `0..10` | Fracture pain |
| `bleedrate` | float, `0.2..2`, default `1` | `0.01..10` | Bleed rate |
| `infectionspeed` | float, `0.1..3`, default `1` | `0.01..10` | Infection speed |
| `infectionchance` | float, `0..3`, default `1` | `0..10` | Infection chance |
| `fibrillationrate` | float, `0.1..3`, default `1` | `0.01..10` | Fibrillation rate |
| `moodnormalizationrate` | float, `0..3`, default `1` | `0..10` | Mood normalization rate |
| `bonuslimbarmor` | float, `0..4`, default `0` | `0..20` | Bonus limb armor |
| `staminaregen` | float, `0.5..2`, default `1` | `0.01..10` | Stamina regeneration |
| `attackdamage` | float, `0.2..3`, default `1` | `0.01..20` | Attack damage |
| `minigamehandshake` | float, `0..2`, default `1` | `0..10` | Minigame handshake |
| `sleepcyclespeed` | float, `0.1..2`, default `1` | `0.01..10` | Sleep cycle speed |
| `encumbrancecap` | float, `0.5..3`, default `1` | `0.01..20` | Encumbrance cap |
| `traderchance` | float, `0..100`, default `33` | `0..100` | Trader chance (%) |
| `traderitemamount` | float, `0.2..3`, default `1` | `0.01..10` | Trader item amount |
| `traderrepoffset` | float, `-100..100`, default `0` | `-500..500` | Trader reputation offset |
| `itemdecayrate` | float, `0..3`, default `1` | `0..10` | Item decay rate |
| `lockpickprecision` | float, `0.5..3`, default `1` | `0.01..10` | Lockpick precision |
| `layermodifierchance` | float, `0..100`, default `40` | `0..100` | Layer modifier chance (%) |
| `timebetweenearthquakes` | float, `0.1..5`, default `1` | `0.01..20` | Time between earthquakes |
| `temperatureoffset` | float, `-80..50`, default `0` | `-200..200` | Ambient biome temperature offset (`'C`) |
| `oreamount` | float, `0..3`, default `1` | `0..10` | Ore amount |

The expanded sliders were runtime tested in the current Demo build. Static IL verification also covers all 29 configured definitions.

## Install

For an automatic install, extract the release and run `install-extreme-settings.cmd`. It detects common Steam locations (or prompts for the game folder), installs BepInEx 5 x64 if needed, preserves an existing config, and removes the superseded runtime DLL.

For a manual install, remove the superseded runtime file, if present:

```text
<Game>\BepInEx\plugins\Scav.ExtremeSettings.dll
```

Install exactly:

```text
<Game>\BepInEx\patchers\Scav.ExtremeSettings.Patcher.dll
<Game>\BepInEx\config\Scav.ExtremeSettings.json
```

Restart the game after changing the JSON configuration. If the config is missing, the patcher writes the default document before patching.

## Uninstall

Delete the installed patcher and config files shown above, plus any superseded runtime DLL.

## Configuration

The config uses schema version 1. Each entry names a vanilla float setting:

```json
"baselootdensity": {
  "type": "float",
  "minimum": 0.0,
  "maximum": 10.0,
  "displayName": "Base loot density",
  "unit": "x"
}
```

Configured ranges are unioned with vanilla limits and cannot narrow them. Invalid configuration prevents changes and logs the reason. `displayName` and `unit` are documentation only; `enabled: false` disables patching.

## Build and package

Requirements: .NET SDK/MSBuild, .NET Framework 4.8 Developer Pack, and the installed BepInEx 5 game.

```powershell
dotnet build Scav.ExtremeSettings.csproj -c Release /p:GameDir="C:\Path\To\Casualties Unknown Demo"
powershell -ExecutionPolicy Bypass -File .\package-release.ps1 -GameDir "C:\Path\To\Casualties Unknown Demo" -Version 0.2.0
```

Output:

```text
bin\Release\Scav.ExtremeSettings.Patcher.dll
dist\Scav.ExtremeSettings-0.2.0.zip
```

The archive contains the patcher DLL, default config, installer, README, changelog, and release notes. Game and dependency assemblies are not bundled.
