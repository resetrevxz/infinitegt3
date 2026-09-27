# Environment update

Implemented September 24-27, 2026, in Unity 6000.6.0f1 / HDRP 17.7.

## Player-facing changes

- Automatic intermittent dry/rain fronts; gradual cloud, rain, light, fog, road wetness and grip changes. No manual weather control.
- Forked lightning, paired flashes and delayed original thunder in rain.
- Shared wind speed in m/s and direction, changing gradually and driving grass and bushes. Ferns remain static.
- Mixed pine/fir/broadleaf groves, four new rock shapes, short/tall scanned grass, shrubs, ferns and irregular soil/moss/gravel/litter/dead-grass/damp-root patches.
- Solid tree trunks, rock hulls, woody bush stems and road furniture. Soft grass and fern leaves are passable.
- Rain puddles that fade in and drain after rain. Distinct dry haze and cool, denser rain fog.
- No driving HUD. Physical cockpit instruments and main/pause/settings menus remain.
- TAA by default, optional SMAA/off, V-sync, and optional motion blur. No automatic rendering-resolution reduction.

## Optimization without reducing quality

Wind deforms the existing HDRP-lit mesh buffers with a compute shader. Root positions, blade geometry, density, material shading, shadows and per-frame animation are unchanged by this optimization. Source mesh data is cached during chunk authoring. GPU occlusion culling skips fully hidden instances using the existing depth prepass. The starting chunk is ready immediately; later environment chunks are generated ahead of the car in small frame budgets, preserving identical seeded content. Chunk-local vertex coordinates keep in-progress generation correct across origin rebases. The environment review captures only requested frames, avoiding its previous duplicate main-camera and mirror rendering every frame. Normal gameplay never creates the review helper.

## Reproduction

`Tools/fetch_environment.py` and `Tools/fetch_ground.py` download CC0 data with provenance recorded in `THIRD_PARTY_ASSETS.md`. Run `Tools/environment_art.py` and `Tools/environment_surfaces.py` through Blender with `--background --disable-autoexec`. In the live Unity Editor, outside Play mode, run `InfiniteGT.GTEnvironmentAuthoring.Apply()` on the existing Drive scene. Do not run the original foundation scene builder to update this scene.

Model source selections, materials and actual exported triangle counts are recorded in `environment-assets.json`. The storm/foliage systems live in `GTWeather`, `GTEnvironment`, `GTWindPatch` and `VegetationWind.compute`.

## Verification

The environment check accelerates weather scheduling and uses real WheelCollider input for a short drive. It measures wind mesh movement (GPU readback only for QA), static ferns, rain/wetness interpolation, pause behavior and actual rigidbody contacts against existing tree and rock colliders. This is focused smoke coverage, not a long endurance or hardware certification run. Measured results are recorded below, separately from performance targets.

## September 27 optimization and visual pass

- Cache compact submeshes, material bindings and prefab transforms once per plant prefab. Scatter no longer allocates a vertex remap or reads renderer materials for every plant. Every source triangle and vertex attribute is retained; small generated meshes use 16-bit indices where possible.
- Combine repeated posts, reflectors and sign supports by material in 40 m cells. Individual BoxColliders and the original visual geometry remain.
- Only update material, volume and particle properties when their weather input changes. Rain/wetness/cloud transitions still update every frame. Terrain layers now also darken and gain sheen as water accumulates.
- Preserve alpha coverage in foliage mipmaps, add HDRP thin-leaf transmission with the package foliage diffusion profile, soften normal strength, and widen grass tufts using the same geometry.
- Blend grass, litter and exposed stone using deterministic terrain vertex weights based on slope, verge distance and noise. Sunlight is less yellow. Wet-road roughness uses seamless irregular noise instead of the old repeated sine pattern.
- The art pass is repeatable through **Infinite GT / Polish living environment**, also called by the full environment authoring action. Scenery counts, source model detail, texture dimensions, shadow settings, view distances and game resolution were not lowered for these optimizations.

## Measured Editor results

Hardware: AMD Radeon RX 7800 XT. Unity Editor Play mode, 2560 x 1440, existing user-selected Performant preset, TAA, V-sync off. The harness drives approximately 319 m at 32 km/h using real WheelColliders, disables traffic for focus, accelerates weather scheduling, and makes four explicit offscreen captures. Main-thread times include waiting; they are not a measure of script cost alone. GPU timing and the Render Thread recorder were unavailable (zero samples), not zero-cost rendering.

| Checkpoint | Average FPS | Mean main-thread frame | Slowest recorded frame |
|---|---:|---:|---:|
| Before queued scenery generation | 34.45 | 29.02 ms | 666.20 ms |
| Queued generation / GPU occlusion | 33.29 | 30.03 ms | 131.31 ms |
| September 27 cache / batching / art pass | 36.56 | 27.35 ms | 183.50 ms |

These are short development smoke runs, not a controlled A/B benchmark: random weather, streaming state, shader warmup, Editor overhead and screenshot readbacks can affect timings. The latest average improved, but its worst frame was higher than the preceding run. This is **not a stable 60 FPS claim**, and the user's earlier approximate 10 FPS report is not a matched baseline.

The final driving check completed with **zero runtime errors**, two automatic weather changes, two lightning strikes, intermediate rain/wetness values, pause freezing weather, moving grass/bushes, unchanged fern vertices, and successful rigidbody contact probes against existing tree/rock colliders. Full data: `environment-qa.json`; earlier checkpoints: `environment-before-streaming-optimization.json` and `environment-before-polish.json`.

Visual inspection: `environment-dry.png` is the moving cockpit capture from that check. `environment-rain.png` is a stationary 1600 x 900 camera capture after the final roughness-texture correction; this texture-only correction was inspected separately and does not have a new driving benchmark. Single retargeted captures reset temporal history, so they are not a complete moving-TAA assessment. Main/pause/settings menus and physical cockpit instruments remain; the driving HUD and manual-weather hints are removed.

Remaining work: further steady-frame GPU/rendering optimization, remaining startup/capture/streaming hitches, longer highway endurance and origin-rebase coverage, native-window/controller feel, and higher-end asset/art refinement. The game remains a development slice. The new Windows build is compiled from the final assets; this pass concentrates runtime validation on the Editor path reported by the user rather than repeating a full standalone endurance suite.

Final Windows build: September 27, 2026 at 19:59 local time; `Builds/build-result.txt` reports `Succeeded 325713906 bytes`, and the Editor log contains the fresh `INFINITE_GT_BUILD_SUCCEEDED` marker. Artifact: `Builds/Windows/InfiniteGT.exe`. Builds and Editor caches remain outside Git.
