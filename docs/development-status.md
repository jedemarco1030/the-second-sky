# Milestone 1.5 · Port Calloway — visual review candidate

**Launch:** open the repository root in Godot 4.7.2 standard, select `scenes/prototypes/harbor_hd2d.tscn`, press F6. F5 remains the original 2D game. Walk with arrows/WASD or stick/D-pad. Follow the stone steps east to Nell, take the south pier to the receiver or the timber stairs east to the landing, then return west to Tovan. E/Enter/A interacts or advances; Esc/Backspace/B closes. Q/X swaps the blade, C/Y the projection, F3 the diagnostic HUD. Battle and victory return are unchanged. No gameplay milestone advancement.

## What changed

- `scripts/prototypes/harbor_kit.gd` and `quay.gd`: native mesh kit rather than Blender (not installed). Polygon terraces with matching floor collision, angled edges, inn, flowered balconies, gear workshop, awnings, signal arch, boardwalk, light pools and planted retaining walls. The two stair runs use smooth colliders. The market canopy hides on the alley side. `shaders/inlet.gdshader` layers displaced water, moving wave texture and analytic boat/pile foam over the existing panorama. Reflections are painted, not scene reflections; wakes assume fixed moorings.
- `look.gd` and `harbor.gd`: separate weapon socket, directional 64×96 courier, companion idles, contact shadows, bounds, objective, prompt, dialogue and diagnostic styles scoped to the experiment. `tools/calloway_art.py`, `art_src/port`, `art/port`: [source and temporary asset register](asset-licenses.md). No runtime service or changes to `walker.gd`, original art, main scene or shared HUD.
- `tools/port_test.gd`: retains old assertions, adds F3 and timber traversal. Capture mode stages positions in the playable scene; walking uses actual input. Compare the three paired pitch/yaw settings at the same stair mark, not an exhaustive sweep. 30°/0° flattens the road; 40°/25° exposes paving but compresses silhouettes and crops the moon. **35° down, 15° yaw, orthographic size 10** keeps the stair silhouette and reveals the moon at mid-descent. Perspective 22.62° adds convergence but less consistent scale. The close-up is a separate zoom study.

## Evidence and limitations

Baseline and revised smoke, harbor and simulation runs passed. Attack loses in 19, Guard wins in 60, Breakwater wins in 18. Revised harbor: 14 checks including interaction, ascent, equipment, developer panel and battle routing. Reproduce with the headless commands below; for rendered runs use `--resolution 1920x1080` for both methods and different output folders. 30 entrance frames under Linux Xvfb, Mesa llvmpipe, dummy audio: Compatibility 5.85 FPS, Forward+ 2.16 FPS. GL VSync unavailable. Compatibility is slower than the previous 12.90 FPS software sample. Profile repeated mesh draws, lights and overdraw before expansion. No hardware, export or physical controller certification.

The second pass corrected water striping, weapon alignment, stall duplication and eastern access. Remaining work: replace repeated housing and isolated east landing with bespoke silhouettes and connecting scenery, refine shore cards, animate companions and front/back strides by hand, test extreme corner occlusion and transitions, and tune collision around small props. No full ambient occlusion pass or dynamic reflections. Keep the review gate closed until creative approval.

---

# Archived Milestone 1 · HD-2D harbor

## Audit and launch

Started from clean `main` at ce6b40a. No AGENTS, tracked export presets or CI workflow found. Root Godot 4.7.2 Compatibility project, 640×360 canvas scaled to a 1280×720 window. README describes the original 2D walk, smoke runner and battle simulator. `ROADMAP.md` predates the working seawall fight. Original tile generator and painted battle processing are separate. `site/` is unrelated. No native project settings, existing scenes, scripts, narrative lines or battle stats changed.

Import root `project.godot` in standard Godot 4.7.2. Open `scenes/prototypes/harbor_hd2d.tscn` and press F6. F5 still runs the original. Walk right down the steps to Nell with arrows/WASD, D-pad or stick. E/Enter/A talks or advances; Escape/Backspace/B dismisses. Go south along the pier to inspect the gauge. Q/X toggles the blade; C/Y alternates lenses. Return west to Tovan to enter the original battle. Victory returns to the **2D** harbor by design. Experimental state is local until the battle handoff.

## File map and decisions

- `scripts/prototypes/quay.gd`: reusable textured mesh, collision, light and cutout builders. 16 visible treads over one continuous inclined collider to avoid snagging. Painted facades on static masses are for the locked angle only. `shaders/tide.gdshader` animates a parallax canvas, not navigable 3D water. `surf.gd` synthesizes an offline 12-second surf bed. Keep room for the small acoustic ensemble and moon synth in GAME_DESIGN; no score or voices yet.
- `walker.gd`: capsule motion, input lock and equipped flag. `look.gd`: directional atlas, breathing, shadow and independently attached weapon, not combinatorial sheets. Sprite3D frame indexing matches the existing three-column asset without a redundant animation resource. Model substitution should only replace the look node and pose adapter. Weapon is cosmetic; defer typed gear resources until items have stats.
- `harbor.gd`: damped bounded camera, points of interest, shared story constants, HUD, dialogue and GameState. Three fixed points need no plugin/quest framework. Gauge dialogue is experimental, not canon. No Pip follower in this study.
- `tools/port_art.py`, `art_src/port`, `art/port`: see [asset inventory](asset-licenses.md). Only offline rebuild needs Pillow. Standard engine only at runtime. Xvfb, Mesa, formatters and Python used on development host, not shipped dependencies.
- [Design pillars](game-design.md), [reference library](creative-references.md), [proposed slice](vertical-slice.md). Canon and character motivations remain in `GAME_DESIGN.md`.

## Tools and mechanics review

Reviewed [game-mechanics-skill](https://github.com/luisMDev/game-mechanics-skill) as design prompts only. Its README credits Gogna and reserves rights; no content or executable skill imported. The dock uses surprise reward: follow the unusual light or head back to Tovan. A readable prompt, untimed text and enlarged crystal reward a short detour without gating progress. Replay gives the clue again, not farmable loot. Test access, collision, lock, release and objective independence. Blade and lens switches are reversible comparison controls, not progression. Preserve the existing telegraphed Surge, Rally/Breakwater synergy and instant retry; no timing gate.

Godot CLI and built-in Input simulation already cover this small scene. No benefit yet from a privileged MCP bridge, GUT dependency or second dialogue authoring format. Revisit when fixture duplication or branching warrants it; require maintained 4.7 support, pinned version, security and commercial license review before adoption.

## Reproduction and evidence

From the root with Godot on PATH:

```sh
godot --headless --import
godot --headless tools/smoke_test.tscn
godot --headless --script tools/battle_sim.gd
godot --headless --fixed-fps 60 tools/port_test.tscn
godot --resolution 1280x720 tools/port_test.tscn -- --out=/tmp/harbor/gl
godot --resolution 1920x1080 tools/port_test.tscn -- --out=/tmp/harbor/gl1080
godot --rendering-method forward_plus --resolution 1280x720 tools/port_test.tscn -- --out=/tmp/harbor/forward
```

Original smoke passed before and after. Simulation unchanged: attack loss 19 turns, Guard win 60, Breakwater win 18. New suite passed descent and ascent, waterfront, injected pad interaction, lock, objective, equipment/lens, gauge and house collision, discovery and Tovan scene request. Screen captures use staged positions and real rendering, not a continuous performance run. `Port-Calloway.zip` contains `Review.png` and `harbor/{gl,gl1080,forward}/` with entrance, architecture, top, middle, dock, nell, blade, perspective and dialogue PNGs in each.

Linux x86_64 Xvfb, Mesa llvmpipe software rendering, Godot 4.7.2, dummy audio. 30 drawn frames at entrance after intro: Compatibility 720p 20.85 FPS, 1080p 12.90; Forward+ 720p 8.53. GL driver cannot change VSync. Short software samples are not device benchmarks. M3 60 FPS, Steam Deck, sustained motion, physical controllers, sound quality and exported builds are unverified.

## Review gate

Replaced washed-out stair tops with separated textured treads, shortened wall faces, moved a foreground lantern off Mira and raised the gauge prompt. Orthographic keeps steps and blade legible; 24.8° perspective gives stronger dock depth and longer visible shadows but tilts the facade edges. Forward+ darkens the paving and emphasizes lamp glow; prefer Compatibility and ortho pending hardware tests. Both resolutions retain the HUD. Dock framing clips distant roofs. Edge barriers, repeated masonry, floating-looking boat contact, static foliage, blocky radio and placeholder actors need another art pass. Ground shadows and prop overlap need manual scrutiny at extreme angles and corners.

Next, after approval only: match one polished directional Mira sheet and modular pier kit to the selected view, add shoreline contact and profile on target devices before expanding the slice. No later acts implemented here.
