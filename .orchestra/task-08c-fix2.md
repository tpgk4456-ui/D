# Task 08c fix 2 (last round) - wave silhouette, lens drops, rain under blur

Read `task-08-common.md`, `task-08c-storm-look.md`, `task-08c-fix1.md` first. Conductor already edited `SceneSnapshot.cs`, `StormEvents.cs`, `LightRevealModel.cs`,
`BoatComponentTests.cs`: keep those edits. Files you may change: `.orchestra/build_08c_waves.py`, `Generated/Storm08c/*.json`, `StormWave.shader`, `StormLens.shader`,
`StormLensFeature.cs`, `StormRain.shader`, `StormRainRig.cs`, `Migration08c.cs`, `StormLook08cTests.cs`, `StormWaveTests.cs`.

## A. Obstacle waves: from the player's eye they still read as a slab
In `08c-r2-*-player-eye.png` the outline is a rounded rectangle with a straight top and vertical ends; white lozenges hang at the LOWER edge of the lip like teeth.
Change the design, do not tune the old one:
1. Outline from the front = a hill. Height envelope along the length: `h(x) = H * (1 - |2x/L|^2.4)` with L = 1.7 x the judged length (so 6.8 m and 20.4 m), full height near the
   middle, ZERO at both ends, times an uneven crest (3-5 peaks of different width and height, 12-25% deep). At the ends the lip, the curl and the thickness also go to zero.
   No vertical end faces at all.
2. Curl amount also follows the envelope: strongest at the highest peak, none near the ends (there it is only a soft swell). The lip overhangs at most 35% of the height, it must not
   hide the face: from 1.7 m eye height, 8 m in front, at least the lower 60% of the concave face is visible.
3. Foam sits ON TOP of the crest: one continuous thick white cap that follows the peaks, with a scalloped lower border and 5-9 pointed fingers of different length running DOWN
   the face. It is the brightest thing in the scene and gives the silhouette. No separate floating lozenges, discs or beads anywhere (crest, sides, back or foot).
   At the foot: one thin irregular continuous foam line that fades out toward the ends.
4. Keep the curved lighter teal stripes but thin them and let them converge toward the crest. Raise the body a little against the near-black sea so it can be seen without lightning.
5. Same budgets and constraints as fix1 (under 6k triangles, pivot, curl toward local -Z, judged core, duck-under clearance 1.4 m, vertex-colour meanings).
Render the same eight views to `.orchestra/08c-r3-{side,wall}-{front,three-quarter,side,player-eye}.png` and LOOK. Reject your own result if the front outline has a flat top or
vertical ends, or if any foam is a detached blob.

## B. Lens drops look like a regular dot grid (`.orchestra/snapshots/S1_Boat.png`, zoom into the sky)
Every 1/28 cell always has one grey dot at almost the same height. Fix in `StormLens.shader`:
- Only about 12-18% of the cells hold a drop; fully random x AND y position inside the cell with the drop kept inside the cell; two layers with different cell sizes and offsets
  (small static beads and fewer large drops, large radius 2-4x the small); no visible rows or columns.
- Drops must read as water: they refract the picture (clearly stronger than now, inverted image inside a large drop), a thin bright highlight at the upper-left rim and a darker lower rim.
  No flat grey tint. Large drops slide down sometimes and leave a short thin trail that dries.
- Centre of the view stays mostly clear, edges have more. Keep the screen-UV stereo rule, the fixed sample count and one pass.

## C. Rain splits into 4-5 parallel ghost lines in the stroke blur (`.orchestra/snapshots/S1_stroke-peak.png`, right side)
Four fixed samples copy thin bright streaks. Remove the ghosts: either draw the near rain after the lens blur, or jitter the sample offset per pixel with interleaved gradient noise
(same in both eyes) and use 6 samples on desktop / 4 in XR through a uniform, not a keyword. Also limit the width of near rain streaks on screen: at the moment some become
60 px wide blue columns. Thin streaks only.

## Done when
Offline compile and your validation script pass, pure tests pass, new renders viewed. Do NOT launch Unity. Do not commit. Report briefly: what changed, what was checked, what was not.

## Notes
- The attached images show the rejected state: (1) wave player-eye/three-quarter sheet, (2) lens dots and rain ghosts. Write a NEW generator function from a blank page for A
  (a ribbon of cross-sections whose height, lip and thickness are all multiplied by the envelope); do not keep the old cap/shoulder code.
- Another worker is fixing other tests at the same time (task-08d): do not touch files outside your list. Update `StormWaveTests.cs` / `StormLook08cTests.cs` geometry expectations
  for the new design; mesh comparisons against the JSON use a 0.5 mm tolerance and must match once the migration has been run again. Leave `StormLook08cTests.DesktopKick...` to task-08d.
- `Migration08c.RunWaves()` applies the waves; say in the report if the lens/rain changes need the full `Run`.
