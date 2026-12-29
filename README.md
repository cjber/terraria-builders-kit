[![CI](https://github.com/cjber/terraria-builders-kit/actions/workflows/ci.yml/badge.svg)](https://github.com/cjber/terraria-builders-kit/actions/workflows/ci.yml) [![Release](https://img.shields.io/github/v/release/cjber/terraria-builders-kit)](https://github.com/cjber/terraria-builders-kit/releases) [![Source on GitHub](https://img.shields.io/badge/source-GitHub-181717?logo=github)](https://github.com/cjber/terraria-builders-kit) [![Discord](https://img.shields.io/badge/help-Discord-5865F2?logo=discord&logoColor=white)](https://discord.gg/FpHugGxRJY)

# Builder's Kit

Six building and wiring tools for Terraria in one mod: Activation Paint, resizable logic sensors, a Creature Logic Sensor, a Lightning Rod, the Ghost Block Wand and the Lodebreaker pickaxe. Craft what you need, and switch any tool off in Mod Configuration.

![A Lightning Rod striking a zombie in a thunderstorm.](docs/screenshots/lightning-rod.png)

A wired rod calls down a bolt in a storm. The zombie beside it takes damage that falls off with distance.

## Lightning Rod

Craft a Lightning Rod at an Anvil from 10 Iron or Lead Bars and 5 Copper or Tin Bars. It stands four tiles tall on solid ground.

During thunderstorms a natural flash hits the nearest rod within 60 tiles of a player when the rod has open sky above it. A strike damages enemies within 8 tiles, from 100 at the centre down to 50 at the edge, and applies Electrified for 4 seconds. Wire any tile of the rod to a switch or timer to call down a strike on demand, indoors or underground. The config sets damage, radius, cooldown, pull range, knockback and Electrified time.

## Ghost Block Wand

Craft a Ghost Block Wand at a Work Bench with 12 Stone Blocks, 5 Cobwebs and 1 Fallen Star. Aim up to 30 tiles away and left click to turn solid blocks in a 6 tile circle into semi-transparent, passable ghost blocks for 3 minutes. Casting again refreshes the timer, and right click restores nearby ghost blocks early.

Ghost blocks do not collide or block light, keep their paint and coating, and cannot be mined, exploded or dropped by accident. A block that would restore inside a player or town NPC waits until they move clear. Clentaminator spray and other biome conversions still work: the stored block converts and restores as the converted block when the timer ends. The tooltip shows the settings in use, how many ghost blocks are active and when the next one restores.

![A brick wall with a see-through section of ghost blocks the player stands inside.](docs/screenshots/ghost-block-wand.png)

A brick wall ghosted with the wand. The player stands inside the lower, see-through section, whose blocks keep their original textures.

## Creature Logic Sensor

Craft a Creature Logic Sensor from a Player Near Logic Sensor, 5 Wire and a Lens at a Tinkerer's Workbench. Wire it like any logic sensor: it pulses when a creature of the chosen kind enters or leaves its square area, and once more when it is removed while active.

Right click the sensor to choose what it detects: hostile creatures, town NPCs, critters or bosses. Hammer it to cycle the area through 3x3, 5x5, 7x7, 9x9 and 13x13, or hold Shift to cycle back, and hover with a hammer to outline the area. Use it to open a kill chamber door when a mob arrives, shut a house when a zombie walks past, or count critters in a cage. Filter and area save with the world and sync in multiplayer.

![A zombie inside the outlined area of a Creature Logic Sensor, with a Guide outside it.](docs/screenshots/creature-sensor.png)

A Creature Logic Sensor with its area outlined. The zombie inside has lit it; the Guide outside the area is ignored.

## Logic sensors

Hammer a Player Above Logic Sensor to cycle eight areas: 5x10 (the vanilla default), 3x10, 1x10, 5x5, 3x5, 1x5, 7x10 and 5x15. Shift-hammer cycles back. Chat shows the new area, and hovering a sensor with a hammer draws an outline.

Craft a Player Near Logic Sensor from one Player Above Logic Sensor and 5 Wire at a Tinkerer's Workbench. It detects players in a square centred on itself and cycles through 1x1, 3x3, 5x5, 7x7 and 9x9. Wire either sensor to send a pulse when a player enters or leaves its area. Turn the area chat messages or the outline off in the config.

![The player standing in the outlined detection area of a Player Above sensor, with a Player Near sensor to the right.](docs/screenshots/logic-sensors.png)

The Player Above sensor with its area outlined around the player, and a Player Near sensor to the right.

## Activation Paint

The Painter sells Activation Paint for 25 copper and the Activation Paintbrush for 1 gold. You can also craft 5 Activation Paint from a Bottled Water and an Actuator at a Placed Bottle, or a brush from a Paintbrush and 2 Actuators at a Tinkerer's Workbench.

Hold the brush and left click a block to apply paint. Active blocks look dark like inactive blocks, and actuated blocks look bright like active blocks, while keeping their real solidity, wiring and other paint colours. Right click a painted block to scrape the paint off. Each painted block uses one paint; scraping is free. Paint saves with the world, syncs in multiplayer and clears when the block is destroyed.

![A gold brick panel: in the painted lower rows the active half looks dark and the actuated half bright, the reverse of the unpainted rows above.](docs/screenshots/activation-paint.png)

A gold brick panel, active on the left and actuated on the right. The top three rows are unpainted; the painted rows below swap, so active bricks look dark and actuated bricks look bright.

## Lodebreaker

Craft a Lodebreaker at a Mythril or Orichalcum Anvil from 12 Hallowed Bars and 10 Amethyst. It is a pickaxe with 200 pickaxe power, 40 melee damage and +2 tile range, and it still works when swung.

Hold it and it mines ore around you without swinging, nearest first, at the configured rate. It targets any tile flagged as ore, including modded ores, skips ore above its pickaxe power, and leaves actuated ore alone by default so wired builds stay intact. Settings cover the radius (3 to 16 tiles), blocks per second (1 to 20) and actuated ore.

![Copper and iron ore breaking apart on one side of the player, with actuated gold and silver ore on the other side left in place.](docs/screenshots/lodebreaker.png)

The Lodebreaker breaking up the copper and iron seam on the left while the actuated gold and silver ore on the right stays in place.

## Languages

The mod is available in English, French, German, Italian, Polish, Brazilian Portuguese, Russian, Simplified Chinese and Spanish. All languages except English are machine translated. Corrections are welcome.

## Compatibility

Requires tModLoader for Terraria 1.4.4. Works in single player and multiplayer; install Builder's Kit on the server and every client. The config is server-side in multiplayer, with one section and switch per tool. The server owns the shared paint, sensor, ghost block and lightning state and saves it with the world. Other mods' biome conversions still run on ghost blocks, and the Lodebreaker mines modded ores flagged as ore. Natural lightning needs open sky; wire triggering works anywhere a wire reaches.

## Install

Requires tModLoader for Terraria 1.4.4. From a release, download `terraria-builders-kit.tmod` from [Releases](https://github.com/cjber/terraria-builders-kit/releases), copy it into your tModLoader `Mods` folder and enable Builder's Kit under Workshop > Manage Mods. From source (needs the .NET 8 SDK), run `scripts/gate.sh` and copy `dist/terraria-builders-kit.tmod` the same way. If tModLoader is not in the default Steam folder, set `TML_DIR` first.

## Settings

Open Settings > Mod Configuration > Builder's Kit Settings. Each tool has an `Enable` switch; turning one off stops its effect while its items and tiles stay registered.

- Activation Paint: on or off.
- Logic sensors and Creature Logic Sensor: on or off, area messages, area preview.
- Lightning Rod: on or off, natural attraction, wire triggering, damage, radius, cooldown, attraction range, knockback, Electrified duration.
- Ghost Block Wand: on or off, duration, radius, reach.
- Lodebreaker: on or off, automatic mining, radius, rate, mine actuated ore.

## Development

```bash
dotnet run --project tests   # pure rules for every tool, no tModLoader needed
scripts/gate.sh              # format check, tests, mod build into dist/
scripts/smoke.sh             # headless server load and mod checks after the gate
scripts/capture.sh           # rebuild docs/screenshots on Xvfb with the capture helper
python3 scripts/build_icon.py            # rebuild icons from the Lodebreaker sprite
python3 scripts/make_sprites.py          # redraw the Ghost Block Wand sprites
python3 scripts/make_creature_sprites.py # redraw the Creature Logic Sensor sprites
```

The build needs tModLoader 1.4.4 (`TML_DIR` overrides the Steam path) and fails when it is missing. CI installs the pinned tModLoader from `scripts/tml-version.txt`, runs the gate and server smoke, and uploads the built `.tmod`. The capture helper under `tests/capture` is not part of the mod package.

See [CONTRIBUTING](https://github.com/cjber/.github/blob/main/CONTRIBUTING.md), [SECURITY](https://github.com/cjber/.github/blob/main/SECURITY.md), [CHANGELOG](CHANGELOG.md) and [THIRD_PARTY](THIRD_PARTY.md). Licensed under [MIT](LICENSE).


## Support

Free, with nothing locked behind it. If it saves you time, you can [sponsor me on GitHub](https://github.com/sponsors/cjber), which takes no fees, or [buy me a coffee on Ko-fi](https://ko-fi.com/cjber). For help or bug reports, [join me on Discord](https://discord.gg/FpHugGxRJY) or [open an issue](https://github.com/cjber/terraria-builders-kit/issues).

[![Join me on Discord](https://raw.githubusercontent.com/cjber/forever-core/main/docs/discord-button.png)](https://discord.gg/FpHugGxRJY) [![Sponsor me on GitHub](https://raw.githubusercontent.com/cjber/forever-core/main/docs/github-sponsors-button.png)](https://github.com/sponsors/cjber) [![Support me on Ko-fi](https://raw.githubusercontent.com/cjber/forever-core/main/docs/kofi-button.png)](https://ko-fi.com/cjber)

Made by Cillian Berragan · [cillian.dev](https://cillian.dev/) · [GitHub](https://github.com/cjber)
