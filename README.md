# Infinite GT



Open `InfiniteGT3/` in Unity 6000.6.0f1. Open `Assets/Scenes/Drive.unity` and press Play. The project uses HDRP 17.7 and the Unity Input System.



Run `Builds/Windows/InfiniteGT.exe` for the standalone game, or download and extract the Windows package from the `1.0: Release` GitHub release. Keep `InfiniteGT.exe` beside `InfiniteGT_Data/` and the included runtime folders. Select **Drive** or press Enter / the controller south face button. The game runs offline.



| Action | Keyboard / mouse | Controller |

|---|---|---|

| Automatic: forward / brake into reverse | W / S or up / down arrows; Space only brakes | RT / LT |

| Steering | A / D or left / right arrows | Left stick |

| Shift down / up | Q / E | Left / right shoulder |

| Manual: select reverse / forward, below 3 km/h | R | North face button |

| Automatic / manual | M; Settings | Settings |

| Look around | Hold right mouse button and move | Right stick |

| Recover onto road | Backspace | Select / View |

| Pause | Esc | Start / Menu |

| Headlights | L | D-pad left |

| Rear wing flap | F | D-pad right |



Settings include resolution, fullscreen, graphics preset, FOV, audio levels, steering sensitivity, vibration, transmission, TAA/SMAA anti-aliasing, V-sync and optional motion blur. Settings are saved locally.



The active car now uses an original Blender approximation of the 992 Porsche 911 GT3 RS. It retains the original cockpit, animated steering wheel, gauges, three live mirrors, audio and WheelCollider drivetrain. Headlights switch with L; brake and reverse lamps follow the drivetrain. F animates the upper rear wing flap, and braking above 40 km/h raises it into an airbrake pose. Wing animation is visual only; it does not change the calibrated aerodynamic forces. The original body is retained as an inactive scene object.



Blender files: `ArtSource/GT3RS.blend` contains individually named exterior parts plus a hidden half-loft with live Mirror and Subdivision modifiers. `ArtSource/GT3RS-Assembled.blend` contains the full car with the reused cockpit and wheels in a studio preview. Reproduce them with `blender --background --factory-startup --disable-autoexec --python Tools/gt3rs.py`. Then, outside Play mode, use **Infinite GT / Install Blender GT3 RS** in Unity; this creates the HDRP materials and a reusable vehicle prefab under `Assets/GameData/GT3RS/` and updates the Drive scene.



Important limitations: this is a stylized, hand-authored approximation, not factory CAD, a licensed replica or a claim of exact Porsche proportions. The original cockpit layout is retained, doors do not open, and front/side glazing is omitted to preserve the existing clear first-person view. Engine sound blends licensed recordings with original synthesis; it is not an authentic GT3 RS recording. Traffic cars are temporarily disabled. Physical controller hardware and haptic feel still need a hands-on pass; virtual-device verification is separate. This is a playable development slice, not a completed photorealistic commercial game.

The 1.0 release includes an automatic weather transition fix and more responsive steering at medium and high speed. Holding S while driving forward brakes to a near stop, then selects reverse; holding W while reversing brakes into forward drive. Space remains brake-only. The release source version is `1.0.0`; see [CHANGELOG.md](CHANGELOG.md) for the shipped changes and measured QA limits.



## Living environment update â€” September 24



Weather now changes automatically. The first cloud front arrives after roughly 65â€“100 seconds of driving; later dry intervals last 100â€“210 seconds and rainy intervals 75â€“155 seconds. Clouds, rain, lighting and fog blend over time. Asphalt becomes darker and unevenly reflective, grip eases down as it wets, and roadside puddles linger while surfaces dry. Rain brings occasional forked lightning and delayed thunder. There are no weather keys or driving overlays; only main/pause/settings menus and the physical cockpit instruments remain.



Wind speed (metres per second) and direction change smoothly. Short/tall scanned grass bend with gusts; woody shrubs bend less and ferns remain still. Mixed pine, fir and broadleaf groves alternate with meadow openings and rocky cuttings. Rocks, tree trunks, bush stems and road furniture have contact geometry. Grass/fern fronds are soft cover rather than solid car-stopping walls.



Environment source and rebuild instructions: `Review/ENVIRONMENT-UPDATE.md`. Apply **Infinite GT / Apply living environment** to the existing Drive scene; it preserves the installed car. Do not rebuild the scene with the original foundation builder.



TAA is the default anti-aliasing mode, with moderate sharpening. Wind deformation runs on the GPU when supported, using the same foliage geometry and lighting. This optimization does not reduce density, texture resolution, shadows or rendering resolution. The diagnostic capture helper now renders extra frames only when a screenshot is requested by the environment check.


The September 27 pass adds fuller grass, leaf transmission, foliage mip coverage, softer sunlight, blended ground and irregular wet-road sheen. It also caches plant construction data, batches road furniture and skips unchanged weather-property writes. The short 1440p Editor check averaged 36.6 FPS; hitches remain and this is not a 60 FPS certification. See `Review/ENVIRONMENT-UPDATE.md` for exact scope, previous measurements and remaining work.
