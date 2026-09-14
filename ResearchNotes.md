# Research notes

- Existing project: Unity 6000.6.0f1, HDRP 17.7.0, Input System 1.20.0. Kept installed versions. Actual Blender executable reports 5.2.1 LTS.
- Porsche baseline: https://newsroom.porsche.com/dam/jcr%3A1d390f77-93c3-49c0-89c7-634f5f02b26a/S22_3515_en.pdf and https://newsroom.porsche.com/en/2022/products/porsche-911-gt3-rs-world-premiere-29177.html . The original brief's mass, wheelbase, torque curve targets and ratios guide the WheelCollider car; target figures are not measured results.
- WheelCollider setup reference: https://docs.unity3d.com/6000.0/Documentation/Manual/WheelColliderTutorial.html . Four real contacts with suspension, rear drive, slip friction and custom torque/ABS/TC/aero; no forward velocity or yaw injection in gameplay.
- Downforce uses 1.30*v^2 newtons split 38/62 front/rear, about 409 kg equivalent at 200 km/h. CdA is 0.862 m2; rolling resistance is 0.013.
- HDRP APIs verified against the installed package source. Unity 6.6 uses Light.lightUnit and rejects obsolete Object.GetInstanceID(). Volume components created in code must be added as asset subobjects for reload/build persistence.
- Poly Haven license checked at https://polyhaven.com/license . Downloaded Blender files are opened with --disable-autoexec and use_scripts=False. Controlled scripts normalize meshes and export FBX.
- Suitable branded car downloads did not provide a quick, straightforward licensed acquisition path. Chose original unbranded geometry, prioritizing the visible cockpit. No trademark artwork or unverified source car mesh is included.
- Reproducible art scripts: Tools/cockpit.py, gt_body.py, pine_optimize.py, process_art.py, fern_alpha.py. Authoring entry point: Unity menu Infinite GT > Build drive scene. The scene builder applies the visual refinement and saves Drive.unity.
- QA mode (--qa) uses virtual Input System devices and actual runtime WheelCollider simulation on a straight route, plus streaming, rain, reverse and pause checks. It does not establish physical gamepad/haptics compatibility or human driving feel.

The September 14 route pass replaces isolated interpolated offsets with an analytic, continuous centreline. Three lateral wavelengths produce linked bends; two vertical wavelengths produce gradual crests. Near terrain follows the road, while distant cross-sections align to world X to reduce mesh folding around bends. Vegetation density, cuttings and valley openings vary continuously with route distance. The road streams generated chunks; it is not yet an object pool.

Car authoring remains original Blender geometry. The passenger-cell boolean is part of `Tools/gt_body.py`, and cockpit/wheel/trim edits are in `Tools/cockpit.py`. No additional third-party source or license was introduced in this pass. The existing Poly Haven CC0 textures, pine, fern and moss-rock sources remain documented in THIRD_PARTY_ASSETS.md.
