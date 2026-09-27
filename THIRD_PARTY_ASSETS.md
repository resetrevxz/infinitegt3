# Third-party assets

All listed assets are from Poly Haven and licensed CC0 1.0. Attribution is not required; credits are retained here. The original downloads and API metadata are in AssetDownloads/ (excluded from Git). Included, processed assets are in InfiniteGT3/Assets/Art/.

| Asset | Creator | Source | Modifications and use |
|---|---|---|---|
| Asphalt 02 | Rob Tuytel | https://polyhaven.com/a/asphalt_02 | 2K albedo/normal/roughness/AO; HDRP mask packing and wetness response; road surface. |
| Forest Floor | eye-candy.xyz | https://polyhaven.com/a/forest_floor | 2K maps, HDRP mask, tint; road shoulders. |
| Leafy Grass | Charlotte Baglioni | https://polyhaven.com/a/leafy_grass | 2K maps, HDRP mask, tint; terrain. |
| Rock Face | Greg Zaal, Dario Barresi | https://polyhaven.com/a/rock_face | 2K maps, HDRP mask; rock material library referenced by the route. |
| Pine Tree 01 | Rico Cilliers, Rob Tuytel | https://polyhaven.com/a/pine_tree_01 | Selected tree B, normalized base pivot, three decimated LODs, HDRP material conversion, foliage tint; forest trees. |
| Fern 02 | Rico Cilliers, Rob Tuytel | https://polyhaven.com/a/fern_02 | Selected fern A, normalized pivot, separate alpha packed into RGBA, normal conversion, geometry batched per chunk; verge undergrowth. |
| Rock Moss Set 01 | Kless Gyzen | https://polyhaven.com/a/rock_moss_set_01 | Selected rock 01, normalized pivot, texture conversion and scaling; roadside rocks. |

License policy: https://polyhaven.com/license
CC0 deed: https://creativecommons.org/publicdomain/zero/1.0/
Legal text: Licenses/CC0-1.0.txt

The vehicle body, cockpit, wheels, instruments, road geometry, roadside furniture, carbon/alcantara microtextures, and synthesized audio are original work created for this project. The vehicle is an unbranded GT-inspired surrogate, not a licensed or exact Porsche model. No models or audio ripped from commercial games or videos are included.

Unity and its packages retain their own package licenses; they are not covered by the asset CC0 declaration.

## Vehicle and weather audio - September 14

- **Car Go Fast!** - Beetlemuse. Source: https://freesound.org/people/Beetlemuse/sounds/678961/ . CC0 1.0; no attribution required (credit retained voluntarily). Included as processed engine texture using the site's public high-quality MP3 preview. Trimmed into distinct rev regions, filtered, loop-crossfaded, normalized, and blended with original six-cylinder firing-pulse synthesis. Used for the player's loaded/coasting engine bank. The recorded vehicle and RPM are not documented; these are designed layers, not authentic Porsche recordings.
- **Car tire squeal skid loop** - audible-edge / Tom Haigh; loop edit by qubodup. Source: https://opengameart.org/content/car-tire-squeal-skid-loop . CC BY 3.0: https://creativecommons.org/licenses/by/3.0/ . Attribution required; this notice is distributed with the Windows build. Resampled from 96 kHz to 48 kHz, downmixed, filtered, loop-crossfaded and level-adjusted. Used for slip-dependent tire scrub.
- **Rain From Inside a Car Loop (1)** - OwlStorm / Ashe Kirk / Owlish Media. Source: https://freesound.org/people/OwlStorm/sounds/541291/ . CC0 1.0 per the creator's explicit license notice; no attribution required (credit retained voluntarily). A 24-second section of the public high-quality MP3 preview was trimmed, loop-crossfaded and normalized. Used for rain heard inside the cockpit.

Wind, rolling noise, gravel texture, firing pulses, shift, suspension and impact transients are original procedural audio authored in `Tools/audio_workshop.py`. No copyrighted video audio or game rips were used. The bank combines recordings and designed layers; it is not claimed to reproduce an exact GT3 RS sound signature.
# Original Blender GT3 RS model — September 2026

`Tools/gt3rs.py`, `ArtSource/GT3RS.blend`, `ArtSource/GT3RS-Assembled.blend` and `Assets/Art/Models/GT3RS.fbx` are original procedural modelling work for this project. No third-party car mesh, badge image, texture or Blender script was downloaded. The assembled source reuses this repository's original cockpit, steering and wheel meshes.

Visual reference: Porsche Newsroom, [Purpose-built for performance: the new Porsche 911 GT3 RS](https://newsroom.porsche.com/en_US/2022/products/porsche-911-gt3-rs-world-premiere-29439.html). Used to identify design features (bonnet outlets, swan-neck rear wing, roof fins); the reference media is not redistributed. Model dimensions and detailing are approximate. Porsche and its model names are third-party trademarks; no manufacturer endorsement is claimed. Authoring commands disable Blender automatic script execution.

## Living environment — September 24

All new sourced model and surface data below are CC0 1.0 under https://polyhaven.com/license . Source Blender files are opened with automatic script execution disabled. Models are normalized, decimated into LODs and converted to FBX; color/alpha, normals and HDRP masks are repacked. Raw downloads stay outside Git.

| Asset | Creator | Source | Use |
|---|---|---|---|
| Fir Tree 01 | Rob Tuytel, Rico Cilliers | https://polyhaven.com/a/fir_tree_01 | Fir C, three LODs |
| Tree Small 02 | Rico Cilliers | https://polyhaven.com/a/tree_small_02 | Broadleaf tree, three LODs |
| Rock 09 | Jenelle van Heerden | https://polyhaven.com/a/rock_09 | Small granite stone |
| Rock Moss Set 02 | Kless Gyzen | https://polyhaven.com/a/rock_moss_set_02 | Three distinct mossy boulders |
| Wild Rooibos Bush | James Ray Cock, Jenelle van Heerden | https://polyhaven.com/a/wild_rooibos_bush | Low shrub, stylized foothill use |
| Grass Medium 01 | Rob Tuytel, Rico Cilliers | https://polyhaven.com/a/grass_medium_01 | Separate short and tall scanned tufts |
| Brown Mud Dry | Rob Tuytel | https://polyhaven.com/a/brown_mud_dry | Exposed and damp soil patches |
| Forest Ground 04 | Rob Tuytel, Rico Cilliers | https://polyhaven.com/a/forest_ground_04 | Moss/forest floor patches |
| Gravel Ground 01 | Rob Tuytel | https://polyhaven.com/a/gravel_ground_01 | Gravel patches |

Wetness distribution, water ripple/edge textures, lightning geometry and thunder synthesis are original procedural work in `Tools/environment_surfaces.py` and `GTWeather.cs`. Existing CC0 Forest Floor and Leafy Grass textures supply leaf-litter and dead-grass patches. No downloaded code is executed.
