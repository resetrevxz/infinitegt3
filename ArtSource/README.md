# GT3 RS Blender source

- **GT3RS.blend**: editable exterior parts, seats/harnesses/cage, lamps and rear aero. `SOURCE half loft - Mirror and Subdivision` is a hidden, non-rendering copy of the original half-body loft, with live symmetry and subdivision modifiers. Reveal it when editing the underlying silhouette. Visible coachwork has the wheel-arch and cabin boolean cuts applied.
- **GT3RS-Assembled.blend**: complete car assembled with the repository's original cockpit, steering and wheels, plus a studio floor, three lights and a review camera. These presentation objects are not exported to the game. The reused parts have `Preview` parent objects.

Rebuild from the repository root:

```powershell
blender --background --factory-startup --disable-autoexec --python Tools/gt3rs.py
```

The generator writes both Blender files, `InfiniteGT3/Assets/Art/Models/GT3RS.fbx`, two rendered previews and a triangle-count report. Static exported geometry is grouped by material; `RS_WingFlap` and `Reverse LED` remain separate. Rebuilding overwrites generated files; preserve manual modelling changes in another file before regenerating.

The Python modelling coordinates use metres with Y up and Z forward. The export follows the original project's Blender-to-Unity convention; the model instance uses a (-1, 1, 1) scale in Unity. The gameplay car root and physics colliders retain positive unit scale. Unity's **Infinite GT / Install Blender GT3 RS** menu command installs the model, assigns HDRP materials and saves the reusable vehicle prefab and Drive scene.

This is an original stylized approximation using public visual references, with the working game cockpit retained. It is not manufacturer CAD. Doors are static and front/side glazing is open. Gameplay interaction lives in Unity: steering/wheels, drivetrain and instruments use the original car code; lights and rear-wing animation use `GTRSFeatures`. The Blender file does not simulate those gameplay systems.

## Interactive RS cockpit update

`RSInterior.blend` is the editable original 992 GT3 RS-inspired cabin source. `Tools/rs_interior.py` regenerates it and exports `RSInterior.fbx` plus `RSSteering.fbx`. The interior contains a lowered five-dial instrument surround, Race-Tex/leather/carbon trim, central PCM-sized display housing, compact PDK selector, machined vents and climate dials, door cards, bucket seats, harnesses, a rear cage, and a four-selector steering wheel. The screen housing deliberately leaves the existing driving readout visible; the full infotainment interface belongs to the following update. `Tools/rs_cabin_audio.py` synthesizes the original indicator, switch and assistance sounds. No downloaded geometry, samples, scripts or Porsche logos are used.

Rebuild from the repository root:

```powershell
& 'C:/Program Files/Blender Foundation/Blender 5.2/blender.exe' --background --factory-startup --disable-autoexec --python Tools/rs_interior.py
python Tools/rs_cabin_audio.py
```

With the Unity Editor open, run **Infinite GT / Install RS interactive cockpit**. This leaves the original three render-texture mirror surfaces, gauges, exterior, cameras, transmission and WheelColliders in service. It installs the new shell and wheel, makes visible controls clickable, creates indicator lenses and assigns the synthesized sound clips. `Review/rs-interior-model.json` records the generated mesh counts. This is an artistic approximation guided by official manufacturer references, not exact CAD or a licensed asset.

Visual and feature references, accessed 2026-09-28:

- Porsche Newsroom, [Purpose-built for performance: the new Porsche 911 GT3 RS](https://newsroom.porsche.com/en/2022/products/porsche-911-gt3-rs-world-premiere-29177.html), for Normal/Sport/Track, the four rotary controls, instrument cluster and cockpit material direction.
- Porsche, [The Porsche 911 GT3 RS: your questions answered](https://www.porsche.com/stories/innovation/eight-things-you-need-to-know-about-the-911-gt3/), for Race-Tex, carbon bucket seat, harness/cage and selector layout.
- Porsche Newsroom, [911 GT3 RS technical data](https://newsroom.porsche.com/dam/jcr:1d390f77-93c3-49c0-89c7-634f5f02b26a/S22_3515_en.pdf), for seven-speed PDK, ESC/TC/ABS and steering dimensions. Gameplay calibration remains bespoke rather than manufacturer-certified.
