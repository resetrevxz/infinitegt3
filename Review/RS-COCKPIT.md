# Interactive cockpit milestone

The 1.0 driving project now uses an original Blender-authored 992 GT3 RS-inspired cabin and four-selector steering wheel. The exterior, four WheelColliders, instrument canvases, first-person camera, and three live mirrors remain on the existing vehicle. The new cabin includes bucket seats, harnesses, a rear cage, Race-Tex/leather/carbon trim, physical console controls, PDK toggle, climate/vent forms, door cards, and a PCM-sized screen housing. The current compact driving readout remains in that housing; a full infotainment UI is the next update.

The physics update adds Normal/Sport/Track pedal, torque, steering and drag tuning; adjustable suspension and rear differential response; TC motor-torque intervention; individual WheelCollider braking for ESC; and ABS brake release. `K` enables a bounded lane-guidance steering request through the wheel steering angle. Indicators, hazards, headlights, aero, drive/assist selectors and the cabin switches work by keyboard and/or click. Original synthesized clicks and assistance cues are under `Assets/Art/Audio`.

Measured during Unity Editor Play mode on 2026-09-28: compilation completed with no errors; the cockpit rendered with live road, gauges and three mirror views. In a short straight-throttle run with lane guidance, the sampled speed was **179.9 km/h**, sampled lateral offset **0.008 m**, and the indicator produced **14 ticks**. This is one driving sample, not a long-run stability or native-player frame-rate claim. A separate unguided, no-steering run left the road and stopped against scenery; that is expected on the curved route and motivated the optional guidance control. No manufacturer performance matching is claimed.

The final Windows build completed successfully in the Unity Editor: `Builds/build-result.txt` records `Succeeded 327351490 bytes`, the managed game assembly was refreshed at 21:54 local time, and the Editor log recorded `INFINITE_GT_BUILD_SUCCEEDED`. This confirms packaging, not native-window handling or performance.

## 2026-09-29 cockpit refinement

The Blender source now has more dash, console, door, and bucket-seat detailing. The oversized gauge brow was removed after a Play Mode camera review showed it blocked a large part of the windshield. The cabin fill light was repositioned to reveal the lower controls without adding another real-time light. The original exterior, three live mirrors, PCM-sized housing, WheelColliders, and first-person view remain in place. The infotainment interface is still reserved for its own update.

Normal now favors a softer pedal and stronger steering/grip, Sport retains a balanced response with more medium- and high-speed steering authority, and Track has a sharper pedal and lower aero drag. The wing's visual DRS/airbrake state now feeds simplified drag and rear-downforce forces in `GTCar`; this is an original game handling model rather than a manufacturer-calibrated Porsche simulation. TC/ESC/ABS continue to act through WheelCollider torque and braking. Cockpit click detection now picks the nearest switch from a non-allocating raycast, and assist chirps are time-limited rather than tied to frame count.

Focused verification: Blender 5.2.1 exported both FBX files with auto-execution disabled; Unity recompiled with no errors and the live Editor Play camera captured [RSInterior-final.png](../InfiniteGT3/Assets/Review/RSInterior-final.png). The last Play console snapshot had zero current errors. This is a visual and compilation check, not a measured lap or performance benchmark.

The cockpit switch component now lives in its own Unity script file. Reauthoring verified **11 clickable switches** in both the Drive scene and vehicle prefab; Play mode retained four WheelColliders and the driver plus three mirror cameras. The POI placeholder component was separated for the same Unity serialization reason; its prefab loaded correctly and a debug force-spawn completed without the previous missing-script exception.

Generated model report: [rs-interior-model.json](rs-interior-model.json). Visual evidence: [RSInterior-play.png](RSInterior-play.png). The Blender procedural source and editable blend file are in `Tools/rs_interior.py` and `ArtSource/RSInterior.blend`.

Official references were used only for visual and control-layout guidance and are recorded in `ArtSource/README.md`. The mesh and sounds are original; no third-party vehicle model or audio was added.
