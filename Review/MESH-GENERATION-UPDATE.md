# Mesh generation and performance research

September 28, 2026. Unity 6000.6.0f1 / HDRP 17.7. Scope approved by the user: optimize the existing non-voxel generators, retaining visual quality.

## Analysis and implementation

`GTRoad` builds curved analytic strips and triangulated terrain. `GTEnvironment` transforms imported plant meshes, creates ground overlays and places tree/rock prefabs. There are no touching voxel cells or internal block faces to remove. Greedily merging curved quads would change the road/terrain silhouette, interpolation and collision surface. This pass instead removes redundant CPU work and temporary allocations.

- **GTChunkSurface:** cache 41 route frames and 1,476 terrain samples per loaded chunk. Road strips, terrain bands and scenery placement reuse them. Previously each scenery query evaluated four terrain corners, repeatedly computing route direction and terrain noise. The cache follows origin rebasing and is removed with the chunk; the analytic fallback handles unloaded positions.
- **GTMeshTopology:** share exact grid index patterns and append individual triangles/quads without temporary integer arrays. Geometry, winding and the original triangle diagonals are preserved. Road meshes use 16-bit indices where the vertex count permits, halving their index-buffer width.
- **GTEnvironment:** reuse up to four scratch batches, pre-size their lists, bind source submeshes to material batches once per scatter operation, and compute the chunk-local transform once per plant. Iterator cleanup returns scratch lists when an in-progress chunk disappears.
- **GTWindPatch:** upload wind data through disposable native arrays. The GPU path no longer reads back `mesh.vertices` or creates the old temporary managed position, influence, stem and upload arrays. CPU fallback ownership remains independent of pooled lists.
- **Extension seams:** geometry samples, grid topology, appearance weights and material choice are separate. Future biome textures can change appearance/material selection without changing geometry sampling or triangulation. This does not introduce a block-type/voxel API.

Density, source model detail, texture sizes, shadows, effects, view distances, render resolution, TAA and the three live mirrors were not reduced. Existing GPU Resident Drawer and GPU occlusion settings remain enabled.

## Focused verification

The opt-in Editor action **Infinite GT / Check mesh generation** compares the cache against analytic generation across negative and positive chunks, curved and calibration routes, both terrain banks and an origin shift. It also verifies UVs, appearance callbacks, seams and index order.

`mesh-generation-checks.json` records:

| Check | Result |
|---|---:|
| Terrain vertex/UV/appearance samples | 11,808 passed |
| Placement and origin-shift samples | 14,000 passed |
| Index-order checks | 8,640 passed |
| Chunk seam samples | 288 passed |
| Maximum placement difference before rebase | 0 m |
| Maximum difference from analytic recomputation after rebase | 0.000244 m |
| 20,000 analytic queries | 43.5048 ms |
| 20,000 cached queries | 2.3648 ms |
| Managed allocation during either timed query loop | 0 bytes |

The cached query core was approximately **18.4 times faster** in this bounded Editor microbenchmark. It excludes cache construction, dictionary routing, mesh upload, rendering and physics. It is not an FPS multiplier. The small post-rebase difference is floating-point operation order; cached results exactly follow the existing chunk transform.

The existing 40-second environment smoke drive completed in Editor Play mode at **2560 x 1440**, Radeon RX 7800 XT, saved **Performant** preset, TAA, V-sync off. It recorded **38.38 FPS average**, **26.05 ms mean main-thread frame time**, and **126.35 ms slowest frame**. The preceding September 27 run recorded 36.56 FPS and a 183.50 ms slowest frame. This is not a controlled A/B comparison: weather, streaming readiness, Editor overhead and four capture readbacks vary. In particular, this run had more chunks populated before the drive began. GPU and render-thread timing remained unavailable; zero telemetry values are not zero rendering cost.

The drive covered 319.16 m using WheelColliders, with zero reported runtime errors, two automatic weather changes, three lightning strikes, gradual rain/wetness, moving grass/bushes, static ferns, working pause and successful tree/rock contact probes. Visual inspection of the moving dry/rain cockpit captures showed continuous road and terrain, foliage, wet shading, instruments and live mirrors. Evidence: `mesh-generation-drive.json`, `mesh-generation-dry.png`, `mesh-generation-rain.png`.

After the drive, a runtime audit found 15 loaded surface caches, **131,419 cache hits / 1 fallback**, only **two scratch batches created**, and all 240 active wind patches using the GPU path. The scenery had 3,889 LOD groups with no animated cross-fading and 11,861 MeshRenderers with no property blocks. Those two compatibility checks passed; this is not proof that every draw was batched. Evidence: `mesh-runtime-audit.json`.

A separate paused runtime teleport crossed the 3,000 m origin threshold to exercise rebasing and chunk recycling. Afterward, 15 caches matched 15 loaded chunks, the scratch pool still needed only two batches, and 1,500 surface comparisons stayed within 0.000306 m of analytic recomputation. This is targeted lifecycle coverage, not a long driving endurance run. Evidence: `mesh-runtime-rebase.json`.

Compilation passed. The Windows build completed September 28 at 01:21:58 local time: `Builds/build-result.txt` reports **Succeeded 325719346 bytes**, with a fresh `INFINITE_GT_BUILD_SUCCEEDED` Editor-log marker. Artifact: `Builds/Windows/InfiniteGT.exe`. The CLI request timed out after five seconds while Unity continued building; completion was checked from the final build output. Runtime checks in this pass target Editor Play mode, where the user reported the problem; this fresh Player build was not separately driven. Build output and Editor caches are excluded from Git.

## Research and next priorities

The target is smooth frame delivery at the same visual settings. A 60 FPS target allows 16.67 ms per frame; it is not a result achieved by this pass. Prioritize measured limiting work rather than enabling more settings by name.

| Priority | Project-specific next step | Evidence and acceptance gate |
|---|---|---|
| 1 | Capture a short, fixed-route CPU/GPU timeline in Editor Play mode at the user's resolution, then the same route in a Development Player. Separate driving, streaming and screenshot readbacks. | Current smoke telemetry lacks usable GPU/render-thread timing. Inspect main camera, three mirrors, alpha-tested foliage, shadows and weather passes before choosing a rendering change. Compare median, p95/p99 and streaming spikes, not average FPS alone. |
| 2 | Verify actual GPU Resident Drawer batching for repeated tree/rock meshes. | It is already enabled. Audit material/property-block/LOD compatibility and confirm `Hybrid Batch Group` events in the Frame Debugger. Preserve cross-fading and appearance; do not disable visual behavior merely to satisfy a batching checkbox. |
| 3 | If mesh construction still dominates streaming spikes, move vertex transforms and grid fills to Jobs/Burst with batched writable MeshData. | Unity supports writable MeshData from worker threads and recommends allocating multiple mesh entries together. Snapshot route/source data, retain deterministic output and chunk cancellation/rebase handling, and schedule upload/collider attachment under a frame budget. No calls to scene objects or the current mutable caches from jobs. |
| 4 | Pool tree/rock instances and collider holders if Instantiate/Destroy dominates. | Collection reuse is implemented here; prefab-instance pooling remains separate work. Bound pools by the active window, fully reset parent/transform/LOD/collider state, and verify memory reaches a plateau across repeated chunk recycling. |
| 5 | Consider releasing CPU copies of immutable generated visual meshes after upload. | `UploadMeshData(true)` can free the readable CPU copy. Exclude wind meshes, cached source meshes and any geometry still needed by collider cooking or review readback. Measure memory benefit before applying. |

Unity's Play-mode guidance explains that other Editor windows can consume render-thread/GPU time and recommends matching target resolution. This matters because the reported low FPS occurred in the Editor. Target-device profiling is still required for realistic player performance. [Play-mode profiling](https://docs.unity3d.com/6000.0/Documentation/Manual/profiling-play-mode.html), [target-platform profiling](https://docs.unity3d.com/6000.0/Documentation/Manual/profiling-target-device.html).

GPU Resident Drawer groups compatible MeshRenderers; the documented Frame Debugger evidence is a `Hybrid Batch Group` draw. Compatibility includes DOTS-capable shaders, no MaterialPropertyBlock and no animated LOD cross-fading. These conditions must be audited before claiming a setting provides a gain. [HDRP 17.7 GPU Resident Drawer](https://docs.unity3d.com/Packages/com.unity.render-pipelines.high-definition@17.7/manual/gpu-resident-drawer.html), [compatibility requirements](https://docs.unity3d.com/Packages/com.unity.render-pipelines.high-definition@17.7/manual/make-object-compatible-gpu-rendering.html).

Unity documents reusable collection pools as main-thread facilities, and writable MeshData as a worker-accessible mesh construction API. This pass uses a bounded custom pool so ownership and cleanup remain local to the generator. The larger Jobs conversion remains a measured follow-up. [CollectionPool](https://docs.unity3d.com/6000.0/Documentation/ScriptReference/Pool.CollectionPool_2.html), [writable MeshData](https://docs.unity3d.com/kr/6000.0/ScriptReference/Mesh.AllocateWritableMeshData.html), [UploadMeshData](https://docs.unity3d.com/6000.0/Documentation/ScriptReference/Mesh.UploadMeshData.html).
