# Infinite GT 1.0 release check

September 28, 2026. Unity 6000.6.0f1 / HDRP 17.7.0.

The Windows build completed successfully after the 1.0.0 version change and the final weather fix: `Builds/build-result.txt` reported `Succeeded 325729954 bytes` at 21:08 local time. The Windows player launched on an AMD Radeon RX 7800 XT with Direct3D 12, initialized PhysX and input, and remained responsive for a brief startup smoke check. That check did not measure standalone driving performance or controller feel.

The packaged archive is `Builds/InfiniteGT-1.0.0-Windows.zip` (171236677 bytes; SHA-256 `1C0A8E5B611994C3AD1BCC4168F8CFF10077BBB3E75CAC7050BCCA4CC8F18D56`). Its 196 entries include the player, data, runtime dependencies, third-party notices and licenses. The Unity backup folder, project `Library`, logs and temporary files are excluded.

The short stationary 2560 x 1440 Editor weather check completed with zero runtime errors and no active traffic. The final dry-to-rain phase averaged 49.54 FPS with 21.01 ms p95 frame time; rain-to-dry averaged 49.46 FPS with 20.81 ms p95. Neither changed HDRP's atmosphere precomputation hash. One rain-to-dry frame reached 64.41 ms. The rain capture `release-rain-final.png` was inspected after the sky fix; the blue storm sky, rain, wet road, scenery and cockpit were visible. See `WEATHER-AND-DRIVING-UPDATE.md` and `weather-transition-release.json` for scope and comparisons.

Limit: the Editor run was stationary and the standalone run was a startup smoke check. Neither proves long-session frame stability, human handling quality or controller haptics.
