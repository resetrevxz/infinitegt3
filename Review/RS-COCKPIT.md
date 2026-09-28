# Interactive cockpit milestone

The 1.0 driving project now uses an original Blender-authored 992 GT3 RS-inspired cabin and four-selector steering wheel. The exterior, four WheelColliders, instrument canvases, first-person camera, and three live mirrors remain on the existing vehicle. The new cabin includes bucket seats, harnesses, a rear cage, Race-Tex/leather/carbon trim, physical console controls, PDK toggle, climate/vent forms, door cards, and a PCM-sized screen housing. The current compact driving readout remains in that housing; a full infotainment UI is the next update.

The physics update adds Normal/Sport/Track pedal, torque, steering and drag tuning; adjustable suspension and rear differential response; TC motor-torque intervention; individual WheelCollider braking for ESC; and ABS brake release. `K` enables a bounded lane-guidance steering request through the wheel steering angle. Indicators, hazards, headlights, aero, drive/assist selectors and the cabin switches work by keyboard and/or click. Original synthesized clicks and assistance cues are under `Assets/Art/Audio`.

Measured during Unity Editor Play mode on 2026-09-28: compilation completed with no errors; the cockpit rendered with live road, gauges and three mirror views. In a short straight-throttle run with lane guidance, the sampled speed was **179.9 km/h**, sampled lateral offset **0.008 m**, and the indicator produced **14 ticks**. This is one driving sample, not a long-run stability or native-player frame-rate claim. A separate unguided, no-steering run left the road and stopped against scenery; that is expected on the curved route and motivated the optional guidance control. No manufacturer performance matching is claimed.

The final Windows build completed successfully in the Unity Editor: `Builds/build-result.txt` records `Succeeded 327351490 bytes`, the managed game assembly was refreshed at 21:54 local time, and the Editor log recorded `INFINITE_GT_BUILD_SUCCEEDED`. This confirms packaging, not native-window handling or performance.

Generated model report: [rs-interior-model.json](rs-interior-model.json). Visual evidence: [RSInterior-play.png](RSInterior-play.png). The Blender procedural source and editable blend file are in `Tools/rs_interior.py` and `ArtSource/RSInterior.blend`.

Official references were used only for visual and control-layout guidance and are recorded in `ArtSource/README.md`. The mesh and sounds are original; no third-party vehicle model or audio was added.
