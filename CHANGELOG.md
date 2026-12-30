# Changelog

All notable changes to this project are documented here. The format follows [Keep a Changelog](https://keepachangelog.com/en/1.1.0/).

## [Unreleased]

## [1.1.0] - 2026-12-30

### Added

- Machine translations for French, German, Italian, Polish, Brazilian Portuguese, Russian, Simplified Chinese and Spanish.
- The Lodebreaker setting for mining actuated ore uses Terraria's name for the actuator in your language.

### Fixed

- Creature Logic Sensor and Player Near Logic Sensor now pulse connected wires when they turn on or off.
- The sensor area outline now appears over the sensor under your hammer at every zoom level, with reversed gravity and in multiplayer.

## [1.0.0] - 2026-12-18

### Added

- Creature Logic Sensor: a wire sensor that pulses when hostile creatures, town NPCs, critters or bosses are in its area. Right click to change the filter, hammer to change the area (3x3 to 13x13), with its own pixel art.
- Builder's Kit, one mod combining Activation Paint, resizable logic sensors, the Lightning Rod, the Ghost Block Wand and the Lodebreaker pickaxe.
- One server-side config grouped into a section per feature, each with its own switch.
- Activation Paint: Painter shop items, recipes, brush painting and scraping, world saving, multiplayer sync and light-tint flip.
- Logic sensors: hammer resize presets for the Player Above Logic Sensor, the craftable Player Near Logic Sensor, reverse cycling with Shift, area preview and chat messages, saved presets and network sync.
- Lightning Rod: craftable placeable rod, storm attraction under open sky, wire-triggered strikes, damage falloff, Electrified and server-validated config.
- Ghost Block Wand: ghosted blocks with timer, early restore, biome conversion support, player and town NPC safe restore, saved world state and network sync.
- Lodebreaker: automatic ore mining with radius, rate, actuated ore and pickaxe power rules, plus a tooltip showing current settings.
- Combined unit tests, a server smoke harness covering every feature, and a fixed-seed Xvfb capture helper for the README and store screenshots.
- Redrawn Ghost Block Wand item and tile sprites as flat-colour pixel art, and a bundle icon built from the Lodebreaker sprite on a plain background.
