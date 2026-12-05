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
On first load CounterStrikeSharp generates
`addons/counterstrikesharp/configs/plugins/HNSFreeze/HNSFreeze.json`.
Reload the plugin (`css_plugins reload HNSFreeze`) after editing it.
Invalid values are corrected and reported in the server log.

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
The config moved from `plugins/HNSFreeze/config.json` to the CounterStrikeSharp config directory, and
the `Disable*` integer flags were replaced by booleans:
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
| `src/HNSFreeze/FreezeService.cs` | Applies and releases the freeze on player pawns. |
| `src/HNSFreeze/FreezeTracker.cs` | Engine-independent freeze expiry tracking (unit tested). |
| `src/HNSFreeze/FreezeZone.cs` | Engine-independent zone geometry (unit tested). |
| `src/HNSFreeze/FreezeZoneRenderer.cs` | Draws the zone ring with beam entities. |
| `tests/HNSFreeze.Tests` | xUnit tests. |

CI (`.github/workflows/build.yml`) checks formatting, builds, tests and packages `HNSFreeze.zip`;
pushing a `v*` tag publishes a release.

## Issues 
Create issues with any issues you encounter!

## Contribution
I am unaware of any other HNS related plugins in the works. For now I am simply focused on delivering the essential barebones features. Please feel free to create a pull request or suggest some features I am overlooking. 
