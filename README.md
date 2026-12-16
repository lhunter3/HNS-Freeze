# CS2 HNS Freeze

A [CounterStrikeSharp](https://github.com/roflmuffin/CounterStrikeSharp) plugin that brings back the classic freeze grenade for Hide and Seek (HNS) in CS2. It also works for Zombie Escape with a different team setup.

## Features
- **Freeze grenade (decoy).** Players on the target team inside the radius cannot move for a set time. Hitting a frozen player again extends the freeze.
- **Freeze area ring.** A beam ring shows the freeze radius while the effect lasts.
- **Frozen player tint.** Frozen players are tinted (default ice blue).
- **Optional god mode** for frozen players (the original behaviour).
- **No flash** for a chosen team.
- **No smoke** (optional).
- Freeze state is cleaned up on death, round start, disconnect, map change and plugin unload.
- Localised messages (`lang/en.json`) and an admin reload command.

## Requirements
- CounterStrikeSharp **v1.0.381** or newer (built against .NET 10).

## Installation
1. Download `HNSFreeze.zip` from the latest release.
2. Extract it into your server's `game/csgo/` directory. This creates `addons/counterstrikesharp/plugins/HNSFreeze/`.
3. Restart the server or run `css_plugins load HNSFreeze`.

## Configuration
The config file is created on first load at:

```
addons/counterstrikesharp/configs/plugins/HNSFreeze/HNSFreeze.json
```

Team values: `0` = both teams, `2` = Terrorists, `3` = Counter-Terrorists. Times are in seconds and distances in Hammer units. Colours are hex (`#1E90FF`) or named (`DodgerBlue`).

| Key | Default | Description |
|---|---|---|
| `FreezeEnabled` | `true` | Turns the decoy freeze on or off. |
| `FreezeTeam` | `3` | Team that a decoy can freeze. |
| `FreezeDuration` | `4.0` | How long a freeze lasts (0 to 60 s). |
| `FreezeRadius` | `200.0` | Freeze radius (0 to 2000 units). |
| `FreezeGodMode` | `true` | Frozen players take no damage. |
| `FreezeTintEnabled` | `true` | Tints frozen players. |
| `FreezeTintColor` | `#3FA9FF` | Tint colour. |
| `FreezeAnnounce` | `true` | Posts a chat message listing frozen players. |
| `RemoveDecoyOnDetonate` | `true` | Removes the decoy when it goes off. |
| `RingEnabled` | `true` | Draws the freeze area ring. |
| `RingColor` | `#1E90FF` | Ring colour. |
| `RingWidth` | `2.5` | Beam width (0.5 to 32). |
| `RingSegments` | `48` | Beam segments in the ring (8 to 128). |
| `NoFlashEnabled` | `true` | Turns no-flash on or off. |
| `NoFlashTeam` | `2` | Team that is immune to flashbangs. |
| `NoSmokeEnabled` | `false` | Removes smoke grenades when they go off. |

Invalid values are clamped or reset to defaults, with a warning in the server log.

### Zombie Escape preset
Set `"FreezeTeam": 2` and `"NoFlashTeam": 3`.

### Reloading
Run `css_hnsfreeze_reload` from the server console or in game (needs `@css/config`). You can also reload the whole plugin with `css_plugins reload HNSFreeze`.

### Upgrading from 0.0.x
The old `config.json` in the plugin folder is no longer read. Settings now live in the standard CounterStrikeSharp config path above, and the `Disable*` integer flags are now `*Enabled` booleans. `FreezeTime` was renamed to `FreezeDuration`.

## Development
Requires the .NET 10 SDK.

```
dotnet build HNSFreeze.sln -c Release
dotnet test HNSFreeze.sln -c Release
```

The plugin output, `HNSFreeze.dll` plus `lang/`, is written to `src/bin/Release/net10.0/`. GitHub Actions builds and tests every push and pull request. Pushing a `v*` tag publishes a release zip.

## Roadmap
- [x] Decoy freeze (configurable time, radius and target team)
- [x] Freeze area effect similar to CS:GO
- [x] No flash (configurable target team)
- [x] No smoke
- [x] Config
- [x] Frozen player tint effect
- [ ] Knife attack cooldown (HNS)

## Issues and contributions
Open an issue for any bugs you find. Pull requests and feature suggestions are welcome.
