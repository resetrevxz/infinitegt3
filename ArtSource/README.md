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
