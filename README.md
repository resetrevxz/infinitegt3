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
| Headlights | L | D-pad left |
| Rear wing flap | F | D-pad right |

Settings include resolution, fullscreen, graphics preset, FOV, audio levels, steering sensitivity, vibration, transmission and HUD. Settings are saved locally.

The active car now uses an original Blender approximation of the 992 Porsche 911 GT3 RS. It retains the original cockpit, animated steering wheel, gauges, three live mirrors, audio and WheelCollider drivetrain. Headlights switch with L; brake and reverse lamps follow the drivetrain. F animates the upper rear wing flap, and braking above 40 km/h raises it into an airbrake pose. Wing animation is visual only; it does not change the calibrated aerodynamic forces. The original body is retained as an inactive scene object.

Blender files: `ArtSource/GT3RS.blend` contains individually named exterior parts plus a hidden half-loft with live Mirror and Subdivision modifiers. `ArtSource/GT3RS-Assembled.blend` contains the full car with the reused cockpit and wheels in a studio preview. Reproduce them with `blender --background --factory-startup --disable-autoexec --python Tools/gt3rs.py`. Then, outside Play mode, use **Infinite GT / Install Blender GT3 RS** in Unity; this creates the HDRP materials and a reusable vehicle prefab under `Assets/GameData/GT3RS/` and updates the Drive scene.

Important limitations: this is a stylized, hand-authored approximation, not factory CAD, a licensed replica or a claim of exact Porsche proportions. The original cockpit layout is retained, doors do not open, and front/side glazing is omitted to preserve the existing clear first-person view. Engine sound blends licensed recordings with original synthesis; it is not an authentic GT3 RS recording. Traffic is deliberately basic. Physical controller hardware and haptic feel still need a hands-on pass; virtual-device verification is separate. This is a playable development slice, not a completed photorealistic commercial game.
