# Infinite GT

A quiet, premium first-person drive through European forested foothills. One road, a rear-engined flat-six sports car, clear late afternoon and rain. No race structure.

Implementation sequence: physical car and driver view on a test surface; composed finite hero road with sourced vegetation and materials; responsive sound; reuse the road in deterministic streamed chunks with origin rebasing; light traffic, weather, menus; standalone verification.

Modules: vehicle/drivetrain and input; cockpit/camera; road sampling and streamed environment; atmosphere/audio; session UI. Serialized scene references hold imported assets. Road sampling uses global double route distance; rendering stays local. Telemetry records wheel contact/slip and acceleration milestones.

Visual priorities: 6.2 m asphalt, low driver eye, detailed dark cockpit, cool distant ridges, irregular forest edges, muted markings and credible exposure. Legal surrogate car geometry is acceptable; unverified Porsche assets are not.

## September 20: Blender GT3 RS integration

Author an original approximation of the 992 GT3 RS in Blender, using Porsche's public visual references without downloading third-party vehicle geometry. Preserve the existing GTCar root, four WheelColliders, wheel visuals, cockpit, animated steering, dashboard, three live mirrors, audio, rain, input, menus and road streaming. Build an independently replaceable exterior with curved fenders, radiator outlets, roof/rear cabin, aero surfaces and a separately pivoted rear wing flap. Add headlight switching and visual wing actuation; these are presentation controls and do not alter the calibrated vehicle forces. Unity creates and saves materials, scene bindings and the vehicle prefab through the live Editor. Retain the reproducible Blender source and editable blend file. Validate import structure, feature references, actual driving and native-window presentation; report observations separately from real-Porsche dimensions or performance targets.

## September 24: living environment

GTWeather owns automatic dry/rain scheduling, precipitation, surface wetness, fog, sunlight, clouds, lightning and wind. The public WindSpeed, WindDirection and WindVelocity properties use SI units; `_GTWind` and `_GTWetness` globals are available to future shaders. No weather or HUD input is exposed. Weather and vegetation stop advancing during pause. Review-only API calls support the existing calibration harness.

GTEnvironment decorates deterministic 160 m route chunks with mixed species, collidable trunks/rocks/stems, static ferns, grass and six irregular ground covers. GTWindPatch batches foliage by material in 40 m cells, pins roots and uses a compute shader to bend the existing HDRP-lit mesh vertex buffer with shared wind; close vegetation animates and distant grass is culled. Generated meshes follow chunk lifetime and origin shifts. Puddles share one runtime material and drain more slowly than the rain stops. Terrain overlays sample the actual terrain triangle surface. Ground materials and the asphalt are runtime copies; gameplay never dirties project assets.

Performance follow-up: preserve density, models, texture resolution, shadows and effects. Enable GPU occlusion culling for fully hidden instances; schedule scenery generation ahead of the car in small frame budgets and cache source mesh data. The initial occupied chunk is built before play begins. TAA defaults on; SMAA/off, V-sync and motion blur are menu-only preferences. Diagnostic screenshots no longer double-render every frame.


## September 27: same-detail optimization and foliage shading

Cache plant prefab submeshes after compacting indices and resolving material/transform bindings; per-instance scatter only transforms cached attributes and appends indices. Submit static road furniture in 40 m material groups while retaining individual contact boxes. Skip unchanged weather property writes, retaining per-frame transitions. Preserve alpha coverage through foliage mip levels and use thin-leaf transmission. A three-layer HDRP ground surface blends from verge litter to meadow and slope-dependent rock using deterministic vertex weights; runtime material copies respond to wetness.

## September 28: shared surface samples and reusable mesh buffers

This world uses curved surfaces, not a voxel grid. GTChunkSurface stores the exact 4 m terrain samples for a loaded 160 m chunk. Road strips, terrain and scenery placement share that data. Its appearance callback supplies vertex blend weights independently of geometry; GTRoad still owns material selection. GTMeshTopology generates reusable grid index patterns independently of materials. Preserve all vertices, triangle diagonals, UVs, blend weights and collision geometry; do not merge curved quads as if they were coplanar blocks.

GTRoad owns and removes the surface cache with each chunk. Queries use global route coordinates and adjust cached positions by the origin shift; queries outside loaded chunks use the analytic fallback. GTEnvironment owns a bounded main-thread scratch-buffer pool. Uploaded meshes and wind buffers own their data before scratch lists return to the pool. GPU wind initialization uses temporary native upload arrays; its CPU fallback retains separate arrays. These caches are main-thread code, not a thread-safe Jobs interface. Future worker generation must operate on immutable snapshots and reject stale chunk results before uploading or attaching colliders.

## September 28: weather transition and driving controls

The five Touring traffic roots in Drive are temporarily inactive, including their renderers, colliders and AI. Their assets/components remain available for restoration through the Editor.

Automatic pedals request travel direction: S/down/left trigger brake forward travel to a near stop, then select reverse and apply reverse torque; W/up/right trigger brake reverse travel before selecting drive. Space is always brake-only, and simultaneous directional pedals brake without selecting a new direction. R/controller north remains a manual-transmission control. Direction changes reset filtered throttle and use the gearbox's short shift delay. Steering responds faster at medium/high speed, with less compression around center and a speed-dependent wheel-angle envelope; tire contact forces still determine acceleration and yaw.

GTWeather keeps physical atmosphere scattering constants stable. HDRP 17.7 hashes aerosol density into the atmosphere precomputation cache, so interpolating it every frame was rebuilding expensive lookup data throughout each cloud transition. Rain haze now uses the existing volumetric fog plus sky horizon/zenith tint; clouds, direct light, precipitation and wet materials still interpolate every frame. Ambient/reflection sky cubemaps update on demand at most twice per second during a transition, plus its final state. Geometry, texture sizes, rendering resolution, cloud quality and mirror cadence remain unchanged.
## Interactive cockpit milestone (after 1.0)

The car remains an offline, first-person, single-road experience. The original Blender exterior, three live mirrors, dashboard Canvas, and four WheelColliders stay attached to the same vehicle. `Tools/rs_interior.py` supplies a new original cabin and four-selector wheel as replaceable visual components. `RSCockpitAuthoring.Apply` installs those parts in the live Unity Editor; the old cockpit retains only the live mirror surfaces. `GTCockpitControls` owns cabin input, indicator timing, lens state and synthesized switch sounds. The future infotainment update should build its UI inside the PCM-sized screen housing, using `GTCar` and `GTCockpitControls` state instead of another overlay HUD.

Normal softens the accelerator and allows more high-speed wheel angle. Sport provides the default torque response and improved high-speed steering. Track sharpens the accelerator and prioritizes acceleration and top speed. The independent suspension selector changes spring/damper settings; the differential selector changes the rear torque transfer response. Traction control trims driven-wheel motor torque by forward slip, ESC applies individual WheelCollider brake torque when yaw and lateral motion diverge, and ABS releases brake torque during lock-up. They do not inject forward velocity or rotate the Rigidbody directly. The implementation is a game approximation of these systems, not a physical reconstruction of Porsche's control software.

While driving, use `1`/`2`/`3` for Normal/Sport/Track, `P` for suspension, `O` for differential, `T` for TC, `Y` for ESC, and `B` for ABS. `Z`/`X` switch left/right indicators; `C` switches hazards. `L` and `F` retain lights and aero. `Tab` reveals a cursor so the driver can click cabin switches; otherwise the central view ray can activate them. The four steering selectors map to drive mode, suspension, differential and combined TC/ESC; the center display and dashboard show status. Normal, Sport and Track select matching suspension presets, and the suspension selector can then override the preset.

`K` toggles optional lane guidance. It samples the existing analytic road centreline and adds a bounded steering request through the same WheelCollider input path, fading out as the driver steers. It never rotates or accelerates the Rigidbody. This is a game driving aid, not a claim that the production GT3 RS has autonomous lane keeping.
