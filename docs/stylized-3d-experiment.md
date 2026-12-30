# Milestone 1.9 — Stylized 3D Graphics Experiment

Branch: `v0/stylized-3d-experiment`, based on the verified Milestone 1.75 commit.
Status: complete for creative review.

**Follow-up (`v0/adopt-enhanced-hd2d`):** Variant B is now the default look for all of Port Calloway,
including the waterfront, pier front, lower houses and roofs. The 1.75 look is still available with `-- --A`.
Variant C remains opt-in (`-- --C`).

## How to launch (macOS)

All three variants use the same playable harbor scene, controller, camera
(orthographic, 35° pitch, 15° yaw, size 10), collisions, dialogue, story flags
and battle entry. Variants are selected with user arguments after `--`.

```sh
GODOT=/Applications/Godot.app/Contents/MacOS/Godot
cd the-second-sky

# A — Milestone 1.75 HD-2D (unchanged baseline)
$GODOT --path . scenes/prototypes/harbor_hd2d.tscn -- --A
# B — Enhanced HD-2D environment, sprite Mira (default; --B also works)
$GODOT --path . scenes/prototypes/harbor_hd2d.tscn
# C — Enhanced environment, modeled 3D Mira
$GODOT --path . scenes/prototypes/harbor_hd2d.tscn -- --C

# Advanced lighting (glow, SSAO, reflection probe) — SSAO needs Forward+:
$GODOT --path . --rendering-method forward_plus scenes/prototypes/harbor_hd2d.tscn -- --C --advanced --probe
```

Developer switches (debug builds only):

| Key / flag | Effect |
| --- | --- |
| `F6` (B or C) | Toggle sprite Mira and 3D Mira |
| `F7` (3D Mira) | Swap sword and rapier on the same hand socket |
| `--rapier` | Start with the rapier |
| `--no-shadow` | Disable the sun's shadows |
| `--old-light` | Enhanced geometry with 1.75 lighting |
| `--advanced` | Glow and a wider sun disc; SSAO under Forward+ |
| `--no-ao` | With `--advanced`, keep SSAO off |
| `--probe` | Add a reflection probe over the marketplace |
| `--matte` | Use flat materials (material-library comparison) |

Benchmark and comparison captures:

```sh
# Ten fixed-camera screenshots plus a sample of frame time, draws and memory
$GODOT --path . --resolution 1920x1080 tools/study.tscn -- --out=/tmp/study/C --bench --C
# Longer 180-frame benchmark for hardware measurements
$GODOT --path . --resolution 1920x1080 tools/study.tscn -- --out=/tmp/study/C --bench --long --single --C
# Scripted 20-second gameplay route recorded from the playable scene
$GODOT --path . --resolution 1920x1080 --fixed-fps 30 --write-movie /tmp/C.avi tools/study.tscn -- --tour --C
```

## Capability audit

| Capability | Result in this sandbox |
| --- | --- |
| Blender | No standalone application. Blender 5.3.1 is available as the `bpy` Python module, which works headless. |
| Blender Python, glTF/GLB export | Works. `tools/mira.py` builds, rigs, skins, animates and exports Mira to GLB. Draco compression is unavailable, but it isn't needed. |
| Image/texture generation | Generative image tools exist. Materials are procedural instead, so they can be reproduced locally. |
| Skeletal rig, skinning, animation import | Works: `Skeleton3D` + `BoneAttachment3D` imported from GLB. |
| Godot Compatibility (GL 4.5) | Works through Mesa llvmpipe software rendering. All captures use this renderer. |
| Godot Forward+ (Vulkan) | Starts through llvmpipe software Vulkan but is too slow to capture usefully. SSAO and reflection probes are only enabled on Forward+ and are **not visually verified**. |
| GPU | None. All numbers below are CPU software rendering. |
| LightmapGI | Needs the editor and a GPU bake. Not baked here (see Lighting). |

To run `tools/mira.py` locally on macOS: `uv venv && uv pip install bpy==5.3.* && .venv/bin/python tools/mira.py`.
It can also run inside Blender: `blender -b -P tools/mira.py`.

## What was built

- **Variant A** — unchanged 1.75 code path. Every new feature is opt-in through flags.
- **Variant B** — `scripts/prototypes/diorama.gd` adds to the existing batched kit. It adds beveled paving with
  per-stone tint, rounded edge geometry, thicker roof tiles and ridges, chimneys, framed windows,
  shutters, paneled doors, beams, balcony rails, a modeled market stall with posts and goods,
  barrels, crates, flower boxes, oval foliage clusters, lanterns, and contact shadows. The geometry
  goes through the same `batch_blocks` path, so draw calls *drop* (445 → 284).
- **Material library** — `diorama.gd` `FINISH` covers stone, wood, roof ceramic, metal, glass, cloth, leather,
  plaster, foliage, crystal and water. Each one sets roughness, metallic, rim, and controlled emission.
  Mira's skin, hair, cloth and leather are built the same way in `tools/mira.py`. Normal and AO maps were
  evaluated but not used: at gameplay scale, geometry bevels read better and cost less.
- **Lighting** — The sun is lower and warmer, with softer shadows (blur 2.2, bias 0.045 and normal bias 0.72 to stop acne on
  bevels). Sky ambient light is cooler, and contrast and saturation are slightly higher. The existing emissive windows
  and lantern glass are reused. `--advanced` adds glow and a wider sun disc; under Forward+ it also adds SSAO.
  `--probe` adds a reflection probe. Neither advanced option appears in the captures or benchmarks.
- **Variant C** — Mira is now a Blender-generated, 9,156-triangle skinned mesh. She is about 3.3 heads tall, with sculpted
  hair, large eyes with a blink, a red scarf and cape, a layered tunic, a belt and satchel, and boots. She uses a
  20-bone reusable humanoid rig. `scripts/prototypes/courier.gd` drives her
  from the existing `Look.pose()` interface. Movement direction rotates the model with eased turns, and the
  stride phase comes from distance traveled, which prevents foot sliding. A `BoneAttachment3D` hand socket holds a sword or rapier,
  built separately, so new weapons don't need extra character models.

## Validation

- Original suites pass unchanged: `port_test` A/B/C (`PORT PASSED`), `smoke_test`
  (`SMOKE TEST PASSED`), and `battle_sim` with the same three outcomes as 1.75.
- The study suite also checks facing in four directions, camera tracking of the 3D model, that the weapon
  socket follows the hand bone, the sword-to-rapier swap, and restoring the sprite.
- Rendered review covered floating, normals, shadow acne and mesh intersections across the ten views.

## Performance (software rendering — NOT hardware)

1920×1080, Compatibility renderer, Mesa llvmpipe on CPU, marketplace camera, 24 frames.

| Variant | Median ms | p95 ms | Draws | Primitives | Objects | GPU est. MiB |
| --- | --- | --- | --- | --- | --- | --- |
| A — 1.75 | 121.0 | 125.4 | 445 | 23,796 | 488 | 33.9 |
| B — Enhanced | 181.5 | 187.0 | 284 | 272,108 | 327 | 51.9 |
| C — 3D Mira | 185.0 | 193.8 | 312 | 280,856 | 355 | 52.0 |
| B, 1.75 lighting | 175.4 | 184.0 | 360 | 272,712 | 403 | 36.1 |

On a software rasterizer, frame time grows with primitive count, so these numbers can't predict
M3 performance. Variant C adds about 2% over B: the 3D character itself is cheap. The cost of B is
the roughly 11× primitive increase from bevels and paving. **The 60 FPS on M3 target is untested.** Use the
`--long --single` command above on the M3 for each variant, and again with `--rendering-method forward_plus`.

## Remaining limitations

- Mira is a solid technical prototype, not finished production art. Her face is a painted texture on a
  rounded head, her hands are mitten-like, her cloth has no secondary motion, and the animation is procedural
  (idle, walk, turn, blink) rather than keyframed by an animator. Tovan, Nell and the other NPCs are still sprites. Next to
  3D Mira, that difference shows in Variant C.
- After the adoption follow-up, B covers the whole harbor. Its primitive count rose from 272k to 394k,
  and software-rendered median frame time at the marketplace camera rose from 181.5 ms to 210.3 ms
  (draws 259). The relative cost still needs an M3 measurement. Distant backdrop cutouts and the boats remain sprites by design.
- LightmapGI, light probes, SSAO and the reflection probe are untested on real hardware. A lightmap
  bake needs the generated kit geometry saved as `.tres` meshes with UV2 (`Mesh.lightmap_unwrap`).
  This should be an editor tool, not runtime generation.
- Depth of field and fog were not added. With an orthographic camera, distance-based DoF blurs the whole
  plane evenly, and the playable diorama is too shallow for fog to separate layers.

## Estimated effort to expand

| Approach | To finish Port Calloway | Notes |
| --- | --- | --- |
| B — Enhanced HD-2D | Small–medium | Extend `diorama.gd` to the waterfront and Lower Calloway, using the same kit. Low risk. |
| C — 3D cast | Large | Needs a character artist for faces, hands, cloth, and keyframed or mocap animation in Blender. The rig, socket and controller here can be reused. Each extra character costs about as much as Mira again. |
| Forward+ + baked GI | Medium | Requires a hardware check first, then an editor bake workflow. |

## Recommendation

Adopt **Variant B as the environment direction now**. It keeps the 1.75 composition and gives clearly better
depth and material response, and it uses fewer draw calls. Keep **Variant C as an option** until a hardware run on M3 is
done and an artist produces one production-quality Mira from this rig. If that Mira meets the bar,
convert the cast one character at a time. Until then, the enhanced HD-2D sprites remain the more consistent
look, because the 3D Mira doesn't match the sprite NPCs.
