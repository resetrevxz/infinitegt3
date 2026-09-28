# Weather transitions and driving controls

September 28, 2026. Unity 6000.6.0f1 / HDRP 17.7.

## Changes

- Temporarily disable all five Touring traffic roots in the Drive scene through the live Editor. Renderers, AI and colliders are inactive. Re-enable those roots to restore traffic; no traffic assets were deleted.
- In automatic mode, S/down arrow/left trigger brake into reverse when held. W/up arrow/right trigger brake out of reverse and return to drive. Direction changes require the vehicle to slow below 0.55 m/s and reset filtered throttle. Space stays brake-only; simultaneous directional pedals brake without switching direction. Automatic mode ignores R/controller north, while manual transmission keeps its existing reverse selector. Main/pause control hints follow the selected transmission.
- Reduce steering's center compression and replace the old squared, strongly speed-dependent rack slowdown. Limit excessive wheel lock progressively at speed, preserving 32 degrees at rest and a 7-degree minimum envelope at high speed. Front tires and WheelColliders still provide turning force; there is no scripted yaw or forward acceleration and no grip multiplier increase.

## Transition lag diagnosis and fix

The old weather loop changed `PhysicallyBasedSky.aerosolDensity` every frame as clouds rolled in or cleared. The installed HDRP 17.7 source includes this property in `GetPrecomputationHashCode`; `PhysicallyBasedSkyRenderer.Update` releases/recreates its cached scattering data when that hash changes. The old `OnChanged` environment mode could also refresh sky lighting cubemaps throughout the transition.

The update keeps aerosol density at the existing dry value. Storm haze and color use the existing dense rain fog and volumetric clouds. Direct sunlight, exposure, wet-road/ground appearance, rain and wind remain smooth per-frame transitions. A release visual check caught that `OnDemand` sky updates froze the visible sky in a bright clear-weather state. The release uses `OnChanged` again while keeping the physical aerosol constant; this restores the blue storm sky without repeatedly invalidating the atmosphere lookup data. This does not lower texture dimensions, rendering resolution, model density, cloud sample settings or mirror update rate.

Source verification: installed package `com.unity.render-pipelines.high-definition@03bdf33c5697`, `Runtime/Sky/PhysicallyBasedSky/PhysicallyBasedSky.cs` and `PhysicallyBasedSkyRenderer.cs`, plus `SkyManager.UpdateEnvironment`. Unity exposes separate environment update modes. [PhysicallyBasedSky API](https://docs.unity3d.com/Packages/com.unity.render-pipelines.high-definition@17.0/api/UnityEngine.Rendering.HighDefinition.PhysicallyBasedSky.html).

## Focused verification scope

`GTWeatherTransitionQA` is opt-in only. It holds the car stationary, uses the same 2560 x 1440 Editor rendering path and saved Performant preset on a Radeon RX 7800 XT, removes screenshot readbacks from timing, and compares dry/rain plateaus with accelerated 8-second cloud ramps. Both runs have traffic disabled. Counts measure changes to HDRP's atmosphere cache key, not GPU profiler durations. Weather randomness, Editor activity and streaming warmup can still vary; this is a short development comparison, not a hardware benchmark or stable-FPS guarantee.

`GTDrivingChangesQA` is also opt-in. It uses virtual Input System devices to exercise keyboard/controller direction changes, braking, automatic/manual R behavior, and short real WheelCollider steering pulses at medium/high speed. It does not replace a human handling review.

## Measured weather result

The initial post-fix comparison completed with zero runtime errors and zero active traffic objects. Dry/rain steady phases stayed around 49-51 FPS; the transition-specific collapse disappeared in this check. Those "after" numbers were measured with the earlier `OnDemand` sky mode. The final `OnChanged` release pass is recorded separately below.

| Phase | Before average FPS | After average FPS | Before p95 frame | After p95 frame | Atmosphere cache-key changes before / after |
|---|---:|---:|---:|---:|---:|
| Dry | 51.44 | 51.03 | 20.97 ms | 20.82 ms | 0 / 0 |
| Dry to rain | 22.77 | 51.06 | 78.80 ms | 20.68 ms | 132 / 0 |
| Rain | 49.29 | 51.23 | 21.53 ms | 20.67 ms | 0 / 0 |
| Rain to dry | 23.77 | 51.12 | 68.79 ms | 20.65 ms | 143 / 0 |

The dry-to-rain worst frame fell from 86.90 ms to 21.61 ms in these short runs. This supports the specific transition fix; it does not establish stable 60 FPS during a long streamed drive. Raw data: `weather-transition-before.json` and `weather-transition-after.json`.

The final release pass restored `OnChanged` sky updates after the bright-sky regression was visible in the earlier capture. With the storm sky rendered again, the same stationary Editor check measured 49.54 FPS (21.01 ms p95) for dry-to-rain and 49.46 FPS (20.81 ms p95) for rain-to-dry, both with zero atmosphere cache-key changes and zero runtime errors. One rain-to-dry frame took 64.41 ms. Dry and rain plateaus measured 52.03 and 52.08 FPS. Raw data: `weather-transition-release.json`; the final storm image is `release-rain-final.png`. This remains a short offscreen QA run, not a long-drive performance guarantee.

## Input and steering result

The focused drive passed all 14 functional checks with zero runtime errors: S from rest, W braking reverse travel, W returning to drive, S braking forward travel, holding S through a stop into reverse, Space brake-only, simultaneous pedals, automatic R ignored, manual S braking/manual R selection, controller reverse/forward, and both steering pulses. The front wheels remained grounded during the measured pulses. At approximately 85.29 km/h and 123.33 km/h, a 20% steering request reached 4.54 and 3.90 degrees respectively after 0.18 seconds. The car accelerated through actual WheelCollider torque; the harness used steering inputs to follow the road. Raw data: `driving-changes-qa.json`.
