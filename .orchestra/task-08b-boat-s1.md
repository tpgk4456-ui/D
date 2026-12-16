# Task 08b - Boat bow gap, disciples rowing with the player, judgment colours, Jesus farther away

Read `.orchestra/task-08-common.md` first. You own: `Scripts/Boat/*` except BoatSpeedEffects.cs, `Art/Models/Boat_*.fbx`,
`Art/Models/Disciple_*.fbx` (only if really needed), their tests, `Editor/Migration08b.cs`.

1. Bow gap. In `Boat_Calm.fbx` the port and starboard planking do not meet at the ends (Hull has 96 boundary edges), so you can see through
   the bow at its stem. Close it completely with a proper solid wooden stem post (and the same at the stern if it is open), overlapping
   both planking sides from gunwale to keel, matching style and vertex colours, visible from inside and outside. Check and fix
   `Boat_Storm.fbx` the same way. Keep object/mesh names, pivot, axes, scale, vertex-colour layer and import settings so existing
   prefab references (fileIDs) still work, and existing geometry unchanged. The hull water mask must still work (S1 sea never shows inside).
   Render before/after close-ups of bow and stern from outside, inside and above in Blender with backface culling to `.orchestra/08b-bow-*.png`,
   and look at them before finishing. A few rays through the bow area from several angles must hit geometry.
2. Disciples row with the player. `DiscipleRower` only rocks the arms continuously by beat phase, which is hard to see from behind. On every player stroke
   (Perfect, Good; a smaller pull for off-beat) BOTH disciples in front do one clear synchronized rowing stroke at the same instant as
   the player's oars: torso leans forward (catch), pulls back (drive) with arms following, then recovers, about 0.8 s, restartable on the next
   stroke without popping. Larger for Perfect. Between strokes they settle into a small idle. Each visibly holds an oar whose blade
   dips and sweeps with the stroke (use Oar_Prop or the boat's existing oars; hands stay on the handle). Nothing may clip through the player's
   view or block the rhythm ring. Drive it from `SwingRowing.Rhythm.OnJudged`/`HitKick`, not from input, so desktop and VR are the same.
   Avoid double transforms if the model is a single mesh: inspect the prefab hierarchy in `Prefabs/S1/Disciple_Rower_*.prefab` first.
3. Judgment text colours in `RhythmRingHud`: Good = clear yellow, Perfect = clear bright blue. Keep them readable over the dark sea (dark outline).
4. Jesus in S1 still comes too close: `LightRevealModel.StopDistance` 28 -> 60 m. He must still be recognisable as a glowing figure with the light
   pillar (check StartDistance, fog, far clip, the interactable collider's size so he can still be selected by ray/click, and approach timing).
   Fix anything that depended on 28 m, including tests and snapshot framing.

Tests: stroke event starts both disciples on the same frame and returns to rest; colours; distance 60; FBX names/fileIDs unchanged; no see-through rays at the bow.
