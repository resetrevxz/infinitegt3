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
