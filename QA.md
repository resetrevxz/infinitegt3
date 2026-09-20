# QA - September 14 mountain-road milestone

The Windows build is an offline development slice built with Unity 6000.6.0f1 and HDRP 17.7. The car remains an original GT-inspired model. The visual review inspected actual Editor and standalone camera renders, including cabin clearance, instruments, the center display, the rear-view camera, roadside geometry and rain.

## Corrections found during this pass

- The closed exterior shell intersected the passenger cell and hid part of the steering wheel. The authored body now has a passenger opening and a separate enclosed footwell.
- The template enabled motion blur at intensity 0.5. The scene explicitly overrides it to zero, and uses SMAA for the primary driving view.
- Floating-origin distance queries could combine the new origin with the old interpolated transform position for one frame. Route distance now reads Rigidbody position, and the rendered car is synchronized when shifted.
- A hidden player window did not render screen captures. The QA-only capture helper explicitly renders the driver camera, world-space canvases and rear-view camera. These captures exclude screen-space menu/HUD layout.
- An unsteered straight-road calibration could drift into a crash barrier. The test now uses steering input to hold its lane and rejects braking results from a car that was already stopped.

## Scope and limits

The automated drivers apply throttle, brake and steering to the real WheelCollider vehicle. They do not prescribe gameplay forward velocity or yaw. Virtual Input System devices exercise keyboard and gamepad input; this is not physical controller or haptics testing. The curved-road run disables traffic to isolate route contact, steering, wet grip and origin rebasing. Traffic avoidance and human input feel are not certified by that test.

Reported frame-rate fields are offscreen QA diagnostics with forced mirror/canvas rendering and capture overhead. They are not a native-window FPS benchmark or a guarantee of 60 FPS. Earlier hidden-window readings without rendering were discarded.

The repeated vegetation asset, simple traffic models, synthesized engine sound and incomplete branded-car fidelity remain material limitations. Visual targets in the supplied brief are not claimed as fully achieved.

## Final curved-road run

Executable build succeeded: 250,668,935 bytes of build output (launcher plus game data and runtime). The final road run completed on September 14, 2026 at 15:57 local time on the AMD Radeon RX 7800 XT machine.

| Measurement | Result |
|---|---:|
| Distance including final braking | 919.86 m |
| Completed requested 900 m route | Yes |
| Maximum lane-center error | 0.223 m |
| Mean lane-center error | 0.063 m |
| Peak speed | 83.81 km/h |
| Fixed-step samples | 2,301 |
| Samples with any wheel ungrounded | 0 |
| Floating-origin shifts | 1 |
| Streamed chunks created | 19 |
| Wet-road section entered | Yes |
| Runtime errors | 0 |

Raw evidence: `Builds/RoadQA/results.json`, `Builds/RoadQA/player.log`, and three PNG camera captures in that directory. Build and generated QA output are intentionally excluded from Git.

## Drivetrain and input regression

The lane-held standalone run completed September 14 at 15:59 local time with zero runtime errors. Keyboard throttle, virtual gamepad throttle/steering, reverse, reduced wet grip, pause, initial four-wheel contact and braking all passed. Maximum lane error during acceleration was 0.124 m.

| Measurement | Observed result |
|---|---:|
| 0-100 km/h | 4.00 s |
| 0-160 km/h | 8.10 s |
| 0-200 km/h | 12.26 s |
| Peak speed during the 55-second run | 276.59 km/h |
| Braking from run-end speed to below 1 km/h | 5.43 s |
| Peak engine speed | 8,761 rpm |
| Floating-origin shifts | 1 |
| Runtime errors | 0 |

These are the game vehicle's measured results, not claims of Porsche specification fidelity. Raw evidence is in `Builds/QA/results.json`, `telemetry.csv`, and `player.log`. The final subsequent weather edit adjusts only sun intensity/color, fog color and exposure; the tested drivetrain, input and rebasing behavior is unchanged.

The final weather pass was inspected in `Assets/Screenshots/wet-visibility-final.png`. A focused Editor play-mode check then confirmed all three conditions: the road uses an isolated runtime material, wet weather raises that instance's smoothness, and the saved asphalt asset remains dry. This prevents weather previews from changing the next session's starting material.

Selected evidence is retained in Git under `Review/`: `clear-drive.png` is a standalone camera render; `wet-drive.png` is the final Editor camera review; `road-qa.json` and `drivetrain-qa.json` preserve the measured results above. The final weather/material-isolation build was packaged after these driving runs and passed the separate Editor material-isolation check.

## September 15 cockpit and audio pass

The original cockpit was rebuilt with UV coordinates on its authored surfaces, a slimmer instrument hood and revised steering-wheel trim. Both door mirrors now have their own live road cameras (256 x 128 each); the centre mirror uses 512 x 160. These render targets and their materials are released with the car. An Editor camera capture was visually inspected at 1600 x 900: the three mirrors show road scenery and the gauges remain visible. This is not a native-window performance measurement.

The audio bank contains six RPM bands with separate load/coast layers, plus intake, wind, rolling, tire scrub, gravel, cabin rain and mechanical transients. Recording provenance and processing are in THIRD_PARTY_ASSETS.md; the Windows packager now includes that notice and the applicable license texts. The engine combines licensed recorded texture and synthesis; it does not claim authentic GT3 RS sound.

A Unity AudioRenderer signal bench captured 14.997 seconds at 48 kHz stereo. Peak magnitude was 0.247914, overall RMS 0.044802, clipped samples 0, and one requested shift produced one shift event. All six measured sections contain nonzero signal. Raw measurements and the auditionable WAV are in Review/audio-bench.json, Review/audio-segments.json and Review/audio-drive-bench.wav. This bench deliberately freezes the car and varies audio inputs; it is neither a driving test nor a listening review. Listening quality remains unverified.

The Windows build succeeded with 263,145,495 bytes of output. Unity CLI's five-second request timeout was logged while BuildPipeline continued; the later build report and INFINITE_GT_BUILD_SUCCEEDED marker confirmed completion. Compilation had no errors; existing deprecated FindObjectsByType overload warnings remain.

The subsequent standalone curved-road run completed 919.878 m with 2,301 fixed-step samples, zero ungrounded samples, zero runtime errors, one origin shift, 19 generated chunks, and a wet segment. Maximum lane error was 0.223 m. The final wet player capture was visually inspected with all three mirror views present. Raw result: Review/cockpit-audio-road-qa.json. The forced-render diagnostic averaged 57.23 FPS, down from 77.92 in the earlier pass; three cockpit cameras cost more than one. This is a performance limitation to address and is not a native-window benchmark. Rain still appears as overly dark streaks, and distant terrain and traffic remain visibly basic.

## September 15 weather rendering correction

The rain material was opaque. Rain authoring now creates a soft alpha texture, validates HDRP transparent blending, disables depth writing and shadows for drops, and uses shorter streaks with restrained opacity. The texture is original procedural artwork. Editor review confirmed 850 active particles and visible translucent drops instead of black lines.

Cloud presets existed in the scene but were disabled in the HDRP quality assets selected on entering gameplay. Cloud support is now enabled in those assets; the actual rain driving view was inspected with a grey overcast sky. Small mirror cameras omit volumetric clouds/fog, SSAO, SSR and contact shadows while keeping direct shadows and atmospheric scattering. Their sky is consequently simpler than the main view. This is a deliberate rendering approximation; it is not proof of native-window performance.

The rebuilt Windows player succeeded (267,177,263 bytes) and completed the same 919.881 m clear/rain route with zero runtime errors, zero ungrounded samples, one origin shift and 19 chunks. Maximum lane error remained 0.223 m across 2,301 fixed-step samples. The offscreen diagnostic averaged 56.97 FPS versus 57.23 in the preceding build: no meaningful measured improvement, with cloud rendering now active. This combined change does not isolate mirror optimization cost and does not prove native 60 FPS. Clear and wet standalone captures were visually inspected and retained as Review/weather-clear.png and Review/weather-rain.png; the fresh report is Review/weather-road-qa.json.

## September 15 steering and mechanical-loss calibration

Steering previously reduced maximum road-wheel angle from 32 degrees to 4.8 degrees at speed. It now retains 32-degree capability, uses a speed-dependent nonlinear input response around centre, and limits steering input rate. A static check covered 1,005 samples across five speeds for monotonicity, inverse mapping and retained full lock. The input-only road driver uses the inverse response to request wheel angles through the same contract; it does not prescribe yaw. This verifies control mapping, not human handling feel. The steering-only curved-road run completed 919.924 m with maximum lane error 0.182 m, zero ungrounded samples and zero errors (Review/steering-road-qa.json).

Wheel rotational damping was reduced from 0.35 to 0.10, retaining the explicit rolling-resistance force, engine torque curve, drivetrain loss, gear ratios and aerodynamic forces. The new Windows calibration completed with keyboard/gamepad input, braking, reverse, wet grip and pause checks passing, zero errors, and two origin shifts. ABS and TC registered 252 and 302 fixed-step samples respectively. Results: 0-100 3.86 s, 0-160 7.76 s, 0-200 11.70 s, peak 288.05 km/h during the 55-second acceleration run, braking to below 1 km/h in 5.64 s, maximum lane error 0.178 m, peak RPM 8,861. This is a limited-duration peak-speed measurement, not a proven terminal speed. Targets remain 3.2 / 6.9 / 10.6 seconds and approximately 296 km/h. Raw result: Review/steering-damping-qa.json. Physical controller and human high-speed steering feel remain unverified.

The subsequent damping/steering route completed 919.612 m with 0.178 m maximum lane error and no errors or ungrounded samples (Review/damping-road-qa.json). A final steering-rate refinement limits maximum slew to approximately 3.87 road-wheel degrees per second at 250 km/h, while retaining 80 degrees per second at parking speed. This prevents binary keyboard input from applying the newly available full lock abruptly. The calibration figures above precede that final input-rate-only refinement; drivetrain, damping, aero and torque parameters are identical.

The final input-rate build completed 919.606 m through clear/rain bends with maximum lane error 0.178 m, zero errors, zero ungrounded samples, one origin shift and 19 chunks (Review/steering-final-road-qa.json). Its moving cockpit capture exposed missing gauge/display graphics while travelling; they return in the stopped capture. The issue is retained in Review/moving-instruments-issue.png and requires separating a possible offscreen Canvas timing defect from normal-player instrument rendering. Instrument visibility in motion is not certified. The final Windows build succeeded; all calibration evidence above remains explicitly scoped.

## September 20 moving-instrument capture correction

Normal Editor gameplay was reproduced without GTReviewCapture. A camera capture at approximately 59 km/h showed the speed, tachometer, gear and centre display correctly (Review/instruments-normal-moving.png). The missing instruments in earlier automated moving frames were reproduced only with the early QA render path in this investigation.

GTReviewCapture now forces its offscreen render at WaitForEndOfFrame rather than LateUpdate, after world-space Canvas updates. A fresh standalone moving frame shows 83 km/h, the tachometer/gear and the centre display together (Review/instruments-moving-fixed.png). Gameplay dashboard code is unchanged. The Windows build succeeded at 267,177,783 bytes; the fresh curved-road report is Review/instruments-road-qa.json. Native Windows capture initialization failed twice with a trusted Node kernel exit, so this remains camera-render evidence, not native-window or physical-input certification. The earlier missing-instrument capture is retained as defect evidence, not as proof of a normal gameplay failure.
