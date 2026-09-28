# Infinite GT releases

## 1.0.0 — Release

First offline Windows release of the Infinite GT driving slice: a single endless road, first-person GT-inspired cockpit, WheelCollider drivetrain, live mirrors, automatic dry/rain weather with lightning and wind, varied collidable scenery, and main/pause/settings menus.

- Rain transitions no longer rebuild HDRP's physical atmosphere lookup data every frame. The blue storm sky remains visible. In a short 2560 x 1440 Editor comparison, dry-to-rain improved from 22.77 to 49.54 average FPS, with p95 frame time falling from 78.80 to 21.01 ms. The comparison is stationary and does not guarantee this rate during a long drive.
- Automatic W/S and controller triggers brake to a near stop before selecting forward/reverse. Space remains brake-only; manual R remains available. Steering reacts more readily at road speeds while real wheel forces determine the turn.
- Temporarily disabled all five traffic cars. Their scene objects and assets remain available for a later traffic update.
- Earlier work introduced automatic weather, wind-blown vegetation, foliage and ground variety, solid roadside obstacles, GPU wind, road streaming and 3D vehicle-art refinement without lowering scenery density or render resolution.

Known limits: this is a playable development slice. Performance still varies during streaming and on other hardware; long-session stability, native-window handling and physical controller feel need further hands-on verification. The vehicle art is an original stylized approximation, not a licensed manufacturer model. Third-party data and licenses are recorded in `THIRD_PARTY_ASSETS.md` and included in the Windows package.
