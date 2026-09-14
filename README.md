# Infinite GT

Open `InfiniteGT3/` in Unity 6000.6.0f1. Open `Assets/Scenes/Drive.unity` and press Play. The project uses HDRP 17.7 and the Unity Input System.

Run `Builds/Windows/InfiniteGT.exe` for the standalone game. Select **Drive** or press Enter / the controller south face button. The game runs offline.

| Action | Keyboard / mouse | Controller |
|---|---|---|
| Accelerate / brake | W / S or arrow keys; Space brakes | RT / LT |
| Steering | A / D or left / right arrows | Left stick |
| Shift down / up | Q / E | Left / right shoulder |
| Select reverse / forward, below 3 km/h | R | North face button |
| Automatic / manual | M; Settings | Settings |
| Look around | Hold right mouse button and move | Right stick |
| Rain / clear | T | D-pad up |
| Recover onto road | Backspace | Select / View |
| Pause | Esc | Start / Menu |
| HUD | H; Settings | Settings |

Settings include resolution, fullscreen, graphics preset, FOV, audio levels, steering sensitivity, vibration, transmission and HUD. Settings are saved locally.

Important limitations: the car is an original GT-inspired surrogate, not an exact licensed Porsche. Engine sound is synthesized rather than recorded from a real flat-six. Traffic is deliberately basic. Side mirrors have static reflective surfaces; the centre rear-view mirror is live. Physical controller hardware and haptic feel still need a hands-on pass; virtual-device verification is separate. This is a playable development slice, not a completed photorealistic commercial game.

September 14 visual and road milestone:
- The route now links continuous bends and crests through wooded sections, exposed cuttings and valley views. Roadside detail includes corrugated steel crash barriers with collision, delineators, and bend chevrons.
- The original car model has an open passenger cell, enclosed footwell, steering column, fuller wheel controls, revised roof framing and a live center display. This fixes the exterior shell intersecting the steering wheel.
- Lighting, exposure, texture scale and pine LOD/shadow distances have been revised. The primary camera uses SMAA, with motion blur explicitly disabled to keep the close cockpit geometry clear.
- `Infinite GT > Apply mountain road pass` reapplies the authored scene pass through the Editor. `Infinite GT > Build drive scene` also includes it.

Developer QA modes: launch the executable with `--qa` for straight-road drivetrain/input checks or `--road-qa` for a bounded curved-road run with throttle/brake/steering control. Both explicitly render a 1280x720 camera target and write results beside the build, under `Builds/QA` and `Builds/RoadQA`. Camera captures exclude the screen-space menu/HUD. These modes are not active in normal gameplay. Measurements and limitations are recorded in `QA.md`.
