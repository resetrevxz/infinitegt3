# Road POI system

The drive meter is an abstract progress score. `GTDriveMeter.unitsPerWorldMeter` defaults to `0.1`, so 1,000 metres of new forward route (about six 160 m road chunks) awards 100 units. Reversing and driving over an already covered section do not add progress. Starting a new run resets the meter. The value and accumulated forward distance live in one component so save support can be added later without changing the road generator.

`GTPOIDirector` plans POI spans in the road's double-precision global coordinate system. It samples the existing `GTRoad` centreline and preserves origin rebasing. Definitions under `InfiniteGT3/Assets/GameData/POI/` contain unlock thresholds, weight ramps, lengths, cooldowns, predecessor/successor filters, environment profiles, kit prefabs, and empty biome tags. The seed and normal-road gap are inspector values. A smoothstep ramp makes selection weight rise after each unlock threshold. Every span has lead-in, body, and lead-out distances and a smooth positional blend value.

Only **Mountain tunnel** is eligible for automatic selection in this checkpoint. The six other definitions have placeholder kits and their suggested thresholds, ready for one-at-a-time implementation and visual review. The mountain kit uses reusable per-chunk meshes, the same analytic centreline/grade as the road, a collision arch, instanced HDRP materials, sparse real lights, a spatial Volume, per-chunk pooling, and an inspector-tunable earth berm that blends the shell into the hillside. It is an initial visual pass, not final visual approval.

While driving, the top-right readout shows meter units. Press **F10** to reveal review tools: current POI/phase/weight, seed, meter overrides, unlock toggle, and force-spawn buttons. Forced spawning regenerates only loaded chunks overlapping the target; it is a review operation and can briefly pause the Editor. The ordinary streamed path never rebuilds those chunks.

## Mountain tunnel Play-mode review

1. Start **Drive** and press **F10**, then **Mountain tunnel**. Approach the portal by driving or use the preview route in the Editor. Check portal framing and whether the rock shell feels embedded in the mountain.
2. Drive through at medium and high speed. Check the bright entrance and exit, wall ribs, lamp rhythm, shoulder cover, road seams, and whether the car stays on its WheelCollider path.
3. If rain is active, check that rain particles taper under shelter and return on exit, while the road remains wet. Listen for the subtle engine echo and muffling transition.
4. Send visual notes for the entrance, inside, exit, lighting, and any pop-in or frame hitch. The other six kits should remain placeholders until this pass has been reviewed.

Screenshots in `InfiniteGT3/Assets/Review/` are captured Editor Play-mode evidence. A screenshot or automated route probe does not certify handling or the final appearance.
