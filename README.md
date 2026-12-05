# CS2 HNS Freeze

CounterStrikeSharp plugin that brings back the classic freeze grenade for Hide and Seek (HNS) in CS2. Also works for Zombie Escape.

## Features
- Freeze grenade (decoy) with CS:GO-style area ring
- No flash for a chosen team
- Optional smoke removal

<img src='https://github.com/lhunter3/HNS-Freeze/assets/80433013/a33ad647-71a9-41ca-a831-e6a8779258a0' width='400'>

## Installation
Extract `HNSFreeze.zip` from the latest release into `game/csgo`. Requires CounterStrikeSharp API 298+.

## Configuration
`addons/counterstrikesharp/configs/plugins/HNSFreeze/HNSFreeze.json` is created on first load and kept up to date automatically: missing settings are added with defaults, invalid values are corrected, existing values are kept. A 0.0.x `plugins/HNSFreeze/config.json` is imported once.

| Setting | Default | Description |
| --- | --- | --- |
| `FreezeEnabled` | `true` | Decoys freeze players in range. |
| `FreezeTeam` | `3` | Team frozen (2 = T, 3 = CT). |
| `FreezeTime` | `4` | Seconds. |
| `FreezeRadius` | `200` | Units, minimum 32. |
| `FreezeRingSegments` | `360` | Beams drawing the ring (8-360). Lower = fewer entities. |
| `NoFlashEnabled` | `true` | `NoFlashTeam` ignores flashbangs. |
| `NoFlashTeam` | `2` | Team immune to flashes. |
| `RemoveSmoke` | `false` | Remove smokes on detonation. |

For Zombies, swap the teams: `FreezeTeam` 2, `NoFlashTeam` 3.

### In-game
Requires `@css/config`. Changes apply immediately and are saved as the new defaults.
- `css_freeze` lists settings.
- `css_freeze <setting> <value>` changes one, e.g. `css_freeze FreezeTime 3.5`.

## Development
.NET 8 SDK: `dotnet test`, `dotnet format`. The version is `version.json` major.minor plus the git commit count, so it increments automatically. CI builds, tests and packages every push; a `v*` tag publishes a release.

## Roadmap
- [ ] Knife attack cooldown (HNS)
- [ ] Blue tint on frozen players

Issues and pull requests welcome.
