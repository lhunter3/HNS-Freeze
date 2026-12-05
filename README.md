# CS2 HNS Freeze

HNS Freeze is a C# plugin for CounterStrikeSharp that brings back the classic Grenade Freeze for Hide and Seek (HNS) in CS2.

It's designed for HNS gameplay but can be easily set up for Zombie Escape mode.

## Features
- Freeze Grenade (Decoy)
- No Flash
- No Smoke


## Preview 
<img src='https://github.com/lhunter3/HNS-Freeze/assets/80433013/a33ad647-71a9-41ca-a831-e6a8779258a0' width='400'>


## Progress
- [x] Decoy Freeze (Configurable time,radius and targetted team)
- [X] Freeze Area Effect Similar to CSGO
- [x] No Flash (Configurable targetted team)
- [x] No Smoke
- [x] Config 
- [ ] Knife Attack Cooldown (HNS)
- [ ] Decoy Freeze Player Tint Effect (ie blue player when frozen)



## Installation
Download `HNSFreeze.zip` from the latest release and extract it into your server's `game/csgo` directory.
The plugin is installed to `addons/counterstrikesharp/plugins/HNSFreeze/`.

Requires CounterStrikeSharp API version 298 or newer.

## Configuration
Settings live in `addons/counterstrikesharp/configs/plugins/HNSFreeze/HNSFreeze.json`. The file is managed automatically:

- Created with defaults on first load.
- On every load, settings missing from the file are added with their defaults and `ConfigVersion` is upgraded. Values already in the file are kept.
- A 0.0.x `plugins/HNSFreeze/config.json` is imported once and renamed to `config.json.migrated`.
- Invalid values are corrected, reported in the server log and written back.

Values in the file are the defaults the plugin starts with. Changes made in game with the commands below apply immediately and are saved to the file, so they become the new defaults.

### Commands
All commands require the `@css/config` permission and work from the server console or in game.

| Command | Description |
| --- | --- |
| `css_freeze_config` | List all settings and current values. |
| `css_freeze_set <setting> <value>` | Change a setting live and save it as the default. Example: `css_freeze_set FreezeTime 3.5`. |
| `css_freeze_reset <setting\|all>` | Restore a setting, or all settings, to the built-in default and save. |
| `css_freeze_reload` | Re-read the config file after editing it by hand. |

Setting names are case-insensitive. Booleans accept `true/false`, `1/0`, `on/off`. Teams accept `2`/`T` or `3`/`CT`.

| Key | Type | Default | Description |
| --- | --- | --- | --- |
| `FreezeEnabled` | bool | `true` | Decoys freeze players inside the radius. |
| `FreezeTeam` | int | `3` | Team frozen by decoys (2 = T, 3 = CT). |
| `FreezeTime` | float | `4` | Freeze duration in seconds. |
| `FreezeRadius` | float | `200` | Freeze radius in units (minimum 32). |
| `FreezeRingSegments` | int | `360` | Beams used to draw the zone (8-360). Lower values use fewer entities. |
| `NoFlashEnabled` | bool | `true` | `NoFlashTeam` is immune to flashbangs. |
| `NoFlashTeam` | int | `2` | Team immune to flashbangs (2 = T, 3 = CT). |
| `RemoveSmoke` | bool | `false` | Remove smoke grenades on detonation. |
| `ConfigVersion` | int | `2` | Managed by the plugin. |

#### Config for HNS (default)
```json
{
  "FreezeEnabled": true,
  "FreezeTeam": 3,
  "FreezeTime": 4,
  "FreezeRadius": 200,
  "FreezeRingSegments": 360,
  "NoFlashEnabled": true,
  "NoFlashTeam": 2,
  "RemoveSmoke": false,
  "ConfigVersion": 2
}
```

#### Config for Zombies
Swap the teams: `"FreezeTeam": 2` and `"NoFlashTeam": 3`.

#### Migrating from 0.0.x
Automatic. The old `config.json` is imported on first load:
`DisableFreeze: 1` -> `FreezeEnabled: false`, `DisableNoFlash: 1` -> `NoFlashEnabled: false`,
`DisableSmoke: 1` -> `RemoveSmoke: true`. `FreezeTime` now accepts fractional seconds.

## Development
Requires the .NET 8 SDK.

```
dotnet build -c Release
dotnet test
dotnet format --verify-no-changes
```

| Path | Purpose |
| --- | --- |
| `src/HNSFreeze/HNSFreezePlugin.cs` | Plugin entry point; registers listeners and game events. |
| `src/HNSFreeze/PluginConfig.cs` | Configuration schema and validation. |
| `src/HNSFreeze/ConfigStore.cs` | Config file upgrade, legacy import and atomic save (unit tested). |
| `src/HNSFreeze/ConfigEditor.cs` | Get/set/reset settings by key for in-game commands (unit tested). |
| `src/HNSFreeze/FreezeService.cs` | Applies and releases the freeze on player pawns. |
| `src/HNSFreeze/FreezeTracker.cs` | Engine-independent freeze expiry tracking (unit tested). |
| `src/HNSFreeze/FreezeZone.cs` | Engine-independent zone geometry (unit tested). |
| `src/HNSFreeze/FreezeZoneRenderer.cs` | Draws the zone ring with beam entities. |
| `tests/HNSFreeze.Tests` | xUnit tests. |

### Versioning
The version is computed automatically by [Nerdbank.GitVersioning](https://github.com/dotnet/Nerdbank.GitVersioning):
`version.json` holds `major.minor`, and the patch number is the git commit height, so it increments on every commit.
To start a new minor or major version, edit `version.json`. Builds need full git history (CI uses `fetch-depth: 0`).
Builds from branches other than `master` or `v*` tags get a `-g<commit>` suffix in the informational version.

CI (`.github/workflows/build.yml`) checks formatting, builds, tests and packages `HNSFreeze.zip`;
pushing a `v*` tag publishes a release.

## Issues 
Create issues with any issues you encounter!

## Contribution
I am unaware of any other HNS related plugins in the works. For now I am simply focused on delivering the essential barebones features. Please feel free to create a pull request or suggest some features I am overlooking. 
