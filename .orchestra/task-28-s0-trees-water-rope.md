# Task 28 — S0 playtest fixes: crowded trees, lake water inside the boat, rope stretch

Unity project `vr_project/EyesOnTheLight` (Unity 6000.6.2f1, URP, low-poly vertex colour). User playtest feedback on S0_Lakeshore:
1. "Trees near the boat are too dense, hard to move around — spread them out."
2. "The lake water pokes through into the boat — fix it."
3. "When pulling the rope, add a motion of the rope stretching."

Parallel agents: task 29 edits S1 (SceneBuilder.cs boat section ~380-505, SceneBuilder.BoatMissions.cs, Scripts/Boat/*), task 30 edits S2 (SceneBuilder.cs walking ~505-545, Scripts/Obstacles/*, WalkOnWaterDirector), task 27 edits Scripts/Flow/*. Stay in S0 files: `Editor/SceneBuilder.Shore.cs`, `Scripts/Shore/*`, S0 art/FBX, the Blender pipeline in `lowpoly_reels/`, and S0 tests.

## Facts (from investigation)
- Visible shore trees are baked into `Lakeshore.fbx` (with sand and rocks; SceneBuilder.Shore.cs:215, model offset (2,0,-2) at :22-23). Invisible trunk capsules are hard-coded in `CreateShoreTrunks` (Shore.cs:330-341): (-1.32,1.05) (-2.14,3.65) (-1.7,7.2) (-0.68,5.75) (-2.25,-1.35) (-3.1,5.55) (-3.25,8.6) (-4.35,2.1). Boat at (3.5,-0.038,6.2) yaw -67 scale 0.65; mooring stake (-0.15,0,6.5); disciples (-1.3,0,5.4),(0.2,0,5.4); baskets (-2.2,4.4)(-3.5,4.6)(-2.4,6.1)(-3.7,6.3); walk area x∈[-13.5,1.2], z∈[-5.8,10].
- Water: opaque `Water_Day.fbx` at origin (waterline y≈0). Boat hull floor is within a few cm of y=0; after the rope is done the boat bobs ±0.035 (ShoreSceneController.cs:144-148). Nothing hides water inside the hull.
- Rope: LineRenderer "Stake to Bow Rope", 3 points, re-posed in LateUpdate from stake+0.55 to bow with 0.18 m sag (ShoreSceneController.cs:138-143); it does NOT follow the knot. Knot pull logic ShoreKnot.cs:68-85 (follows hand, clamped 0.5 m; counts at ≥0.25 m, re-arm ≤0.10 m; 3 pulls). Desktop: E grabs, S pulls, W re-arms.

## Do
1. Trees: move the trees around the boat / stake / disciples / quest props so there are clear walking lanes (≥2.5 m wide) between the start position, both oars, the net, the baskets, the knot and the boat; keep a pleasant framing (some trees still frame the beach, none blocking the path). This needs the trees moved in the source Blender scene and `Lakeshore.fbx` re-exported (Blender 5.2; follow `blender-export-pipelines` / `blender-asset-qa`), OR split the trees out of the FBX into separately placed tree instances in the builder — your choice, keep polycount/draw calls within Quest budget. Update the trunk colliders to match exactly. Make sure quest items are still reachable and not inside trunks.
2. Water in boat: water must never be visible inside the S0 hull, including while the boat bobs after the rope. Preferred: raise the boat so the hull floor sits clearly above the waterline at all bob phases while it still looks afloat (waterline on the outer hull), and/or add a hull-interior water mask (stencil or depth-only occluder matching the inner hull) so the lake doesn't render inside. Also check the shore camera views (S0_overview/S0_quest/S0_bay snapshots). Keep the boat sockets, cargo trigger, colliders and the load-by-looking-at-hull logic working.
3. Rope stretch: the rope must visibly attach to the knot and follow it while held/pulled; use more segments (e.g. 12-16) with a catenary sag that straightens as tension rises, slightly thins and shows a stretch/tension wobble when pulled outward, then springs back (damped oscillation) on release/re-arm; each counted pull gives a little jolt of the boat bow toward the player. Desktop (E/S/W) and VR (grab + pull) both. Keep the 3-pull quest logic, sounds, barks and prompts.

## Tests
- EditMode/PlayMode: minimum distance between any trunk collider and each quest item / the start pose / boat bow approach ≥ 1.25 m and a clear path (e.g. NavMesh-free raycast/sphere-cast sweep) from start to each item and to the knot; hull floor (or mask) prevents water at boat interior sample points at bob extremes; rope first point equals knot attach point while pulled and rope length/sag changes with pull distance.
- Keep all existing tests passing. Roslyn 0/0. Unity can't run in your sandbox; the orchestrator rebuilds, tests, snapshots. Don't edit `_preview_copy`/`Builds`. Short summary with files changed.
