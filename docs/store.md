# Builder's Kit

Five building and wiring tools for Terraria in one mod: Activation Paint, resizable logic sensors, a Lightning Rod, the Ghost Block Wand and the Lodebreaker pickaxe. Each tool has its own section and on/off switch in Mod Configuration.

![Activation Paintbrush held beside a gold brick panel in a wooden frame, with painted columns showing the opposite light tint](https://raw.githubusercontent.com/cjber/terraria-builders-kit/main/docs/screenshots/activation-paint.png)

## Activation Paint

The Painter sells Activation Paint for 25 copper and the Activation Paintbrush for 1 gold. Craft 5 Activation Paint from a Bottled Water and an Actuator at a Placed Bottle, or craft an Activation Paintbrush from a Paintbrush and 2 Actuators at a Tinkerer's Workbench.

Hold the brush and left click a block to apply paint. Active blocks look dark like inactive blocks, and actuated blocks look bright like active blocks, without changing whether they are solid or how wiring affects them. Right click a painted block to scrape it off. Each painted block uses one Activation Paint. Paint saves with the world, syncs in multiplayer and clears when the block is destroyed.

## Logic sensors

Hammer a Player Above Logic Sensor to cycle eight areas from the vanilla 5x10 through 3x10, 1x10, 5x5, 3x5, 1x5, 7x10 and 5x15. Hold Shift to cycle back. Hover with a hammer selected to outline the area.

Craft a Player Near Logic Sensor from one Player Above Logic Sensor and 5 Wire at a Tinkerer's Workbench. It detects players in a centred square from 1x1 up to 9x9 and cycles through 1x1, 3x3, 5x5, 7x7 and 9x9. Both sensors pulse wire on state changes and when removed while active, save presets with the world and sync hammer changes in multiplayer. Turn the area chat messages and the area outline off in the config.

![A wooden workshop with a Player Above Logic Sensor and a Player Near Logic Sensor wired along the floor, with the sensor area outlined and chat messages showing both sizes](https://raw.githubusercontent.com/cjber/terraria-builders-kit/main/docs/screenshots/logic-sensors.png)

## Lightning Rod

Craft a Lightning Rod at an Anvil from 10 Iron or Lead Bars and 5 Copper or Tin Bars. Place it on solid ground under open sky to catch natural lightning during storms. Each strike damages enemies within 8 tiles from 100 at the centre down to 50 at the edge and applies Electrified for 4 seconds. Wire any tile of the rod to a switch or timer to call down a strike on demand, indoors or underground.

![A Lightning Rod on a grassy hill in a thunderstorm, struck by lightning beside a zombie that takes 71 damage, with a red wire running along the ground](https://raw.githubusercontent.com/cjber/terraria-builders-kit/main/docs/screenshots/lightning-rod.png)

Turn natural attraction and wire triggering on or off, and set strike damage, radius, cooldown, attraction range, knockback and Electrified duration in the config.

## Ghost Block Wand

Craft a Ghost Block Wand at a Work Bench with 12 Stone Blocks, 5 Cobwebs and 1 Fallen Star. Aim up to 30 tiles away and left click to turn solid blocks in a 6 tile circle into semi-transparent, passable ghost blocks for 3 minutes. Casting again refreshes the timer, and right click restores nearby ghost blocks early.

Ghost blocks do not collide or block light, keep their paint and coating, and cannot be mined, exploded or dropped by accident. A block that would restore inside a player or town NPC waits until they move clear. Clentaminator spray and other biome conversions still work: the stored block converts and restores as the converted block when the timer ends. The tooltip shows the settings in use, how many ghost blocks are active and when the next one restores.

![A Ghost Block Wand held inside a stone outcrop turned into semi-transparent passable ghost blocks](https://raw.githubusercontent.com/cjber/terraria-builders-kit/main/docs/screenshots/ghost-block-wand.png)

## Lodebreaker

Craft a Lodebreaker at a Mythril or Orichalcum Anvil from 12 Hallowed Bars and 10 Amethyst. This pickaxe has 200 pickaxe power, 40 melee damage and +2 tile range. Hold it and it mines ore around you, nearest first, at the configured rate. It targets any tile flagged as ore, including modded ores, skips ore above its pickaxe power, and leaves actuated ore alone by default so wired builds stay intact. It still works as a normal pickaxe when swung.

![The Lodebreaker selected beside an ore outcrop with the copper and iron mined out and actuated gold and silver ore left in place](https://raw.githubusercontent.com/cjber/terraria-builders-kit/main/docs/screenshots/lodebreaker.png)

Settings cover automatic mining, excavation radius from 3 to 16 tiles, blocks mined per second from 1 to 20, and actuated ore. The item tooltip shows the current radius and rate.

## Compatibility

Requires tModLoader for Terraria 1.4.4. Works in single player and multiplayer; install Builder's Kit on the server and every client. The config is server-side in multiplayer and each feature can be switched off in its own section. The server owns shared paint, sensor, ghost block and lightning state, and saves it with the world.

Source, issues and changelog: https://github.com/cjber/terraria-builders-kit
