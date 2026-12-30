# Harbor prototype provenance and rebuild

| Files | Origin | Status |
| --- | --- | --- |
| `art_src/port/{atlas,bay}.png` | Generated for this experiment with v0 image generation, text only. Magenta four-up plate and separate dusk panorama. | Review-only. No third-party asset pack or stated CC license. Verify applicable generation terms and clear or replace before commercial release. |
| `art/port/{bay,house,works,boat,grass}.png` | Cropped/keyed or scaled from those sources | Same review restriction. |
| `art/port/{stone,wood,blade}.png`, `shaders/tide.gdshader`, `scripts/prototypes/surf.gd` | Project-authored procedural pixels, UV motion and filtered noise | No external textures, recordings or music. |
| `art/{mira,tovan,nell}.png`, `art/battle/fx_{glow,shadow}.png`, `art/battle/prop_barrel.png` | Existing project assets; see `tools/generate_art.gd` and `tools/build_battle_art.gd` | Temporary. Confirm original battle source rights before shipping. |

From repository root, optional `python3 tools/port_art.py` (tested with Pillow 9.4) then Godot import. Keep the atlas square at 1024 with one object per quadrant in house/workshop/boat/grass order. Inspect edges and ground contact in both lenses, commit the derived PNGs and import settings, never `.godot/`. No Python needed to play. Keep captures outside the project.
