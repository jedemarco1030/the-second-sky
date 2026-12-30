# Harbor prototype provenance and rebuild

## Milestone 1.75

`python3 tools/living_art.py` (Pillow 13, repository root) reads the existing 1.5 courier, crew and paving PNGs. It articulates pixel rows around joints, draws a blink and a four-frame market cat, and builds a larger seeded, weathered paving repeat. Reimport the five PNGs in Godot. Smoke reuses the battle glow mask; wood and stone impacts use seeded noise and decaying synthesized tones. No external media, score or voice samples added.

## Milestone 1.5 additions

All ten source PNGs below are original text-prompt v0 image generations for this branch, with the project's battle sprites and courier lore used for direction. No reference game pixels, downloaded models or new fonts. Review assets, not commercial clearance; verify generation terms and visual consistency before release. Run `python3 tools/calloway_art.py` with Pillow 9.4 then reimport Godot. Source plates are in `art_src/port`; only derived files in `art/port` are used in the scene.

| Sources | Runtime output / status |
|---|---|
| `mira`, `stride` | `courier`: green key, median cleanup, palette reduction, 64×96 cells. Painted turnaround and profile strides, mirrored left, synthesized front/back leg poses. At 48×64 the face and satchel get just two thirds the vertical samples; chose 88 drawn pixels within 96. Needs hand cleanup and consistent satchel placement. |
| `crew`, `blade` | `nell`, `tovan`, `saber`: idle-only companions, one independent weapon. Retire old blade in this scene only. |
| `cargo`, `shore`, `fixtures` | Magenta-keyed `nets`, `fruit`, `radio`, `rocks`, `bush`, `flowers`, `dial`, `sign`, `gear`. Review sprite edges and replace major foreground rock and cargo cards with geometry in production. |
| `paving`, `slate`, `waves` | Separate 256-square material maps; review tiling at alternate zoom. |

Native authored mesh kit and inlet shader; no Blender dependency. Original boat, small grass, distant painted buildings, bay, barrels, glow, shadows and structural planks remain provisional. No new asset is declared final.

## Milestone 1 baseline

| Files | Origin | Status |
| --- | --- | --- |
| `art_src/port/{atlas,bay}.png` | Generated for this experiment with v0 image generation, text only. Magenta four-up plate and separate dusk panorama. | Review-only. No third-party asset pack or stated CC license. Verify applicable generation terms and clear or replace before commercial release. |
| `art/port/{bay,house,works,boat,grass}.png` | Cropped/keyed or scaled from those sources | Same review restriction. |
| `art/port/{stone,wood,blade}.png`, `shaders/tide.gdshader`, `scripts/prototypes/surf.gd` | Project-authored procedural pixels, UV motion and filtered noise | No external textures, recordings or music. |
| `art/{mira,tovan,nell}.png`, `art/battle/fx_{glow,shadow}.png`, `art/battle/prop_barrel.png` | Existing project assets; see `tools/generate_art.gd` and `tools/build_battle_art.gd` | Temporary. Confirm original battle source rights before shipping. |

From repository root, optional `python3 tools/port_art.py` (tested with Pillow 9.4) then Godot import. Keep the atlas square at 1024 with one object per quadrant in house/workshop/boat/grass order. Inspect edges and ground contact in both lenses, commit the derived PNGs and import settings, never `.godot/`. No Python needed to play. Keep captures outside the project.
