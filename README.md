# CS2 HNS Freeze

CounterStrikeSharp plugin that brings back the classic freeze grenade for Hide and Seek (HNS) in CS2. Also usable for Zombie Escape by swapping the teams.

## Features
- Freeze grenade: a detonating decoy freezes every player of the configured team inside the radius, with a ring showing the area.
- No flash for the configured team.
- No smoke (optional).

## Preview
<img src='https://github.com/lhunter3/HNS-Freeze/assets/80433013/a33ad647-71a9-41ca-a831-e6a8779258a0' width='400'>

## Installation
1. Download the latest release (or the `HNSFreeze` artifact from the Build workflow).
2. Extract so the DLL ends up at `addons/counterstrikesharp/plugins/HNSFreeze/HNSFreeze.dll`.
3. Start the server once; the config is generated at `addons/counterstrikesharp/configs/plugins/HNSFreeze/HNSFreeze.json`.

Requires CounterStrikeSharp API 298 or newer.

## Configuration
Teams: `2` = Terrorist, `3` = Counter-Terrorist. Times in seconds, distances in game units.

| Key | Default | Description |
|---|---|---|
| `FreezeEnabled` | `true` | Decoys act as freeze grenades. When `false`, decoys behave normally. |
| `FreezeTeam` | `3` | Team frozen by the grenade. |
| `FreezeDuration` | `4` | Freeze length. A second grenade restarts the timer. |
| `FreezeRadius` | `200` | Freeze radius around the detonation point. |
| `FreezeInvulnerable` | `true` | Frozen players take no damage. |
| `FreezeAnnounce` | `true` | Announce frozen players in chat. |
| `RingSegments` | `64` | Beam segments in the freeze ring. `0` disables the ring. |
| `RingWidth` | `4` | Beam width of the ring. |
| `NoFlashEnabled` | `true` | Flashbangs do not blind `NoFlashTeam`. |
| `NoFlashTeam` | `2` | Team immune to flashbangs. |
| `NoSmokeEnabled` | `false` | Remove smoke grenades on detonation. |

Zombie Escape: set `FreezeTeam` to `2` and `NoFlashTeam` to `3`.

Reload without restarting: `css_hnsfreeze_reload` (requires `@css/config`). An invalid config is rejected and the previous one is kept.

### Migrating from 0.0.x
The old `plugins/HNSFreeze/config.json` is no longer read. Key changes:
`FreezeTime` -> `FreezeDuration`, `DisableFreeze: 0/1` -> `FreezeEnabled: true/false`, `DisableNoFlash` -> `NoFlashEnabled`, `DisableSmoke` -> `NoSmokeEnabled` (all inverted).

## Building
```
dotnet build src/HNSFreeze.csproj -c Release
```

## Roadmap
- [ ] Knife attack cooldown (HNS)
- [ ] Frozen player tint

## Issues and contributions
Open an issue or a pull request.
