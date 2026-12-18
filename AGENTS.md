# AGENTS.md

tModLoader (Terraria) mod. Builder's Kit bundles Activation Paint, resizable logic sensors, the Creature Logic Sensor, the Lightning Rod, the Ghost Block Wand and the Lodebreaker pickaxe with one config section and on/off switch per feature. Mod sources live in `BuildersKit/`; pure rules for every feature in `BuildersKit/Common/` have no Terraria types so `tests/` runs without tModLoader.

## Commands

- Setup: .NET 8 SDK and tModLoader 1.4.4 (`TML_DIR` overrides the Steam path).
- Gate: `scripts/gate.sh` (whitespace format check, `dotnet run --project tests`, mod build into `.tml-save/`, package to `dist/terraria-builders-kit.tmod`). Fails when tModLoader is missing.
- Tests only: `dotnet run --project tests`.
- Load smoke: `scripts/smoke.sh` after the gate (headless server on a small world, running the `BUILDERS_KIT_TEST=1` checks in `BuildersKitTestSystem`).
- Capture: `scripts/capture.sh` after the gate (client on Xvfb in a repo-local profile; `BUILDERS_KIT_CAPTURE=1` stages six scenes in a fresh fixed-seed world and writes `docs/screenshots/`). Needs a running local Steam client or starts a temporary one.
- Icons and sprites: `python3 scripts/build_icon.py` rebuilds the icons from the Lodebreaker sprite; `python3 scripts/make_sprites.py` redraws the Ghost Block Wand item and tile sprites; `python3 scripts/make_creature_sprites.py` redraws the Creature Logic Sensor sprites.
- Release: push a signed `vX.Y.Z` tag on `main` matching `BuildersKit/build.txt` and a `## [X.Y.Z]` section in `CHANGELOG.md`; `release.yml` builds with the pinned tModLoader and attaches the `.tmod` and CHANGELOG notes to the GitHub release. Publish to the Steam Workshop from tModLoader's Mod Sources menu.

## Conventions

- Keep Terraria-free rules in `BuildersKit/Common/` and test them in `tests/`. Shared circular tile helpers live in `BuildersKit/Common/TileCircle.cs`.
- Feature switches, display options and tunables live in `BuildersKit/Common/BuildersKitConfig.cs` under one `[Header]` per feature; item, tile, message and config text lives in `BuildersKit/Localization/*.hjson`. New settings need a harness check in `BuildersKitTestSystem`.
- The mod build writes to the repo-local `.tml-save/`, never to your own tModLoader data.
- `tests/capture/BuildersKitCapture/` is a test-only capture helper mod loaded by `scripts/capture.sh`; it must stay out of the release package.
- No em or en dashes in prose; record player-facing changes under `## [Unreleased]` in `CHANGELOG.md`.

## Standards

- `repo-standards`
- `game-mod`
- `terraria-mod`

## Waivers

None.
