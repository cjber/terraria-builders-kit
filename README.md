# Builder's Kit

Builder's Kit adds five building and wiring tools to Terraria in one mod: Activation Paint, resizable logic sensors, a Lightning Rod, the Ghost Block Wand and the Lodebreaker pickaxe. Every tool has its own section and on/off switch in Settings > Mod Configuration > Builder's Kit Settings.

[![CI](https://github.com/cjber/terraria-builders-kit/actions/workflows/ci.yml/badge.svg)](https://github.com/cjber/terraria-builders-kit/actions/workflows/ci.yml)
[![Release](https://img.shields.io/github/v/release/cjber/terraria-builders-kit)](https://github.com/cjber/terraria-builders-kit/releases)

![Activation Paintbrush held beside a gold brick panel in a wooden frame, with painted columns showing the opposite light tint](docs/screenshots/activation-paint.png)

The Activation Paintbrush beside a four-column gold brick panel. Painted active bricks look dark, and painted actuated bricks look bright, while every brick behaves as before.

## Install

Requires tModLoader for Terraria 1.4.4.

From a release: download `terraria-builders-kit.tmod` from [Releases](https://github.com/cjber/terraria-builders-kit/releases), copy it into your tModLoader `Mods` folder and enable Builder's Kit under Workshop > Manage Mods.

From source (needs the .NET 8 SDK):

1. Clone this repository.
2. If tModLoader is not in the default Steam folder, set `TML_DIR` to your tModLoader install.
3. Run `scripts/gate.sh` to build `dist/terraria-builders-kit.tmod`.
4. Copy `dist/terraria-builders-kit.tmod` into your tModLoader `Mods` folder and enable Builder's Kit under Workshop > Manage Mods.

## Tools

### Activation Paint

The Painter sells Activation Paint for 25 copper and the Activation Paintbrush for 1 gold. Craft 5 Activation Paint from a Bottled Water and an Actuator at a Placed Bottle, or craft an Activation Paintbrush from a Paintbrush and 2 Actuators at a Tinkerer's Workbench.

Hold the Activation Paintbrush and left click a block to apply paint from your inventory. Active blocks turn dark like inactive blocks, and actuated blocks turn bright like active blocks. They keep their real solidity, wiring and other paint colours. Right click a painted block to scrape the paint off. Each painted block uses one Activation Paint; scraping is free. Painted blocks save with the world, sync in multiplayer and lose their paint when destroyed.

### Logic sensors

Hammer a Player Above Logic Sensor to cycle eight areas: 5x10 (vanilla default), 3x10, 1x10, 5x5, 3x5, 1x5, 7x10 and 5x15. Shift-hammer cycles back. Chat shows the new area, and hovering a sensor with a hammer draws an area outline.

Craft a Player Near Logic Sensor from one Player Above Logic Sensor and 5 Wire at a Tinkerer's Workbench. It detects players in a square centred on itself and cycles through 1x1, 3x3, 5x5, 7x7 and 9x9 areas. Wire either sensor to send a pulse when a player enters or leaves its area, and once when it is removed while active. Use a pickaxe to pick either sensor up.

![A wooden workshop with a Player Above Logic Sensor and a Player Near Logic Sensor wired along the floor, with the sensor area outlined and chat messages showing both sizes](docs/screenshots/logic-sensors.png)

The Player Above sensor outlined at 3x10 with a hammer held, and the Player Near sensor set to 5x5, shown in the chat log.

Turn area chat messages or the area outline off in the Logic Sensors section of the config.

### Lightning Rod

Craft a Lightning Rod at an Anvil from 10 Iron or Lead Bars and 5 Copper or Tin Bars. It stands four tiles tall on solid ground.

During thunderstorms, a natural lightning flash hits the nearest rod within 60 tiles of a player when the rod has open sky above it. A strike damages enemies within 8 tiles, from 100 at the centre down to 50 at the edge, and applies Electrified for 4 seconds. Wire any tile of the rod to a switch or timer to call down a strike on demand, indoors or underground.

![A Lightning Rod on a grassy hill in a thunderstorm, struck by lightning beside a zombie that takes 71 damage, with a red wire running along the ground](docs/screenshots/lightning-rod.png)

A wired rod calls down a bolt in a storm. The zombie beside it takes damage with distance falloff.

Turn the rod on or off, toggle natural attraction or wire triggering, and set damage, radius, cooldown, pull range, knockback and Electrified duration in the Lightning Rod section of the config.

### Ghost Block Wand

Craft a Ghost Block Wand at a Work Bench with 12 Stone Blocks, 5 Cobwebs and 1 Fallen Star. Hold it, aim at terrain up to 30 tiles away and left click. Solid blocks in a 6 tile circle around the cursor become semi-transparent, passable ghost blocks for 3 minutes. Each cast refreshes the timer on ghost blocks it touches. Right click to restore ghost blocks in the radius early.

Ghost blocks keep their original texture at half opacity with a pale blue tint, do not collide with players or block light, and cannot be mined, exploded or dropped by accident. A ghost block that would restore inside a player or town NPC waits until they stand clear. Casting again around existing ghost blocks refreshes their timer.

Clentaminator spray and other biome conversions still work on ghost blocks. The stored block converts and stays ghosted until the timer ends, then restores as the converted block instead of leaving a hole.

![A Ghost Block Wand held inside a stone outcrop turned into semi-transparent passable ghost blocks](docs/screenshots/ghost-block-wand.png)

A stone outcrop ghosted with the wand. The player stands inside the passable blocks, which keep their original textures.

The wand tooltip shows the current duration, radius and reach, and, while ghost blocks exist, how many there are and when the next one restores. Turn the wand on or off and change duration, radius and reach in the Ghost Block Wand section of the config. Existing ghost blocks still restore when the wand is switched off.

### Lodebreaker

Craft a Lodebreaker at a Mythril or Orichalcum Anvil from 12 Hallowed Bars and 10 Amethyst. It is a pickaxe with 200 pickaxe power, 40 melee damage and +2 tile range. Swing it like any pickaxe, or hold it to mine ore around you without swinging.

While held, the Lodebreaker finds ore in a circular radius around you and mines it nearest first at the configured rate. It targets any tile flagged as ore, including modded ores, and skips ore that needs more pickaxe power than it has. Actuated ore is left alone by default so wired builds stay intact; turn on Mine actuated ore to include it. Ore beyond the radius is left untouched. The item tooltip shows the current radius and rate, or says that automatic mining is off.

![The Lodebreaker selected beside an ore outcrop with the copper and iron mined out and actuated gold and silver ore left in place](docs/screenshots/lodebreaker.png)

The Lodebreaker mined out the copper and iron seam while leaving the actuated gold and silver ore in place.

Turn the Lodebreaker on or off, disable automatic mining, and set radius, rate and actuated ore in the Lodebreaker section of the config.

## Settings

Open Settings > Mod Configuration > Builder's Kit Settings. The config is server-side in multiplayer and syncs from the server to players. Each feature section has an `Enable` switch; turning a feature off stops its effect while its items and tiles stay registered.

- Activation Paint: on or off.
- Logic sensors: on or off, area messages, area preview.
- Lightning Rod: on or off, natural attraction, wire triggering, strike damage, radius, cooldown, attraction range, knockback, Electrified duration.
- Ghost Block Wand: on or off, duration, radius, reach.
- Lodebreaker: on or off, automatic mining, radius, rate, mine actuated ore.

## Compatibility

Requires tModLoader for Terraria 1.4.4. Works in single player and multiplayer; install Builder's Kit on the server and every client. The server owns the shared config and world state for paint, sensors, ghost blocks and lightning, and the client runs Lodebreaker auto mining. Other mods' biome conversions still run on ghost blocks. The Lodebreaker targets modded ores flagged as ore. Natural lightning needs open sky; wire triggering works anywhere a wire reaches.

## Development

```bash
dotnet run --project tests   # pure rules for every feature, no tModLoader needed
scripts/gate.sh              # format check, tests, mod build into dist/
scripts/smoke.sh             # headless server load and mod checks after the gate
scripts/capture.sh           # rebuild docs/screenshots on Xvfb with the capture helper
python3 scripts/build_icon.py    # rebuild icons from the Lodebreaker sprite
python3 scripts/make_sprites.py  # redraw the Ghost Block Wand sprites
```

The build needs tModLoader 1.4.4 (`TML_DIR` overrides the Steam path) and fails when it is missing. CI installs the pinned tModLoader from `scripts/tml-version.txt`, runs the gate and server smoke, and uploads the built `.tmod`. The capture helper under `tests/capture` is not part of the mod package.

See [CONTRIBUTING](https://github.com/cjber/.github/blob/main/CONTRIBUTING.md), [SECURITY](https://github.com/cjber/.github/blob/main/SECURITY.md), [CHANGELOG](CHANGELOG.md) and [THIRD_PARTY](THIRD_PARTY.md). Licensed under [MIT](LICENSE).
