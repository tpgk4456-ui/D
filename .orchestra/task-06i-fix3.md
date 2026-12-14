# Task 06i — Fix round 3 (SHADING ONLY — keep the new shape)

Context: `.orchestra/task-06i-smooth-wave-wall.md`, `.orchestra/task-06i-fix2.md`, `.orchestra/task-06i-summary.log`.
Fix round 2 got the SHAPE right (long back slope, concave front, downward curl, varied crest, submerged ends).
Do NOT change the mesh generator, profile, bounds, tri counts, or any obstacle/judgment code. This round is the
`StormWave` shader / material / foam only (plus tests if needed).

## What is wrong now (open these yourself)
`.orchestra/06i-r2-walk.png` and `.orchestra/06i-r2-obstacles.png`:
1. The big blotchy light-grey patches all over the back slope and crest look like WHALE SKIN / camouflage / lichen on
   rock. They are the foam mask, far too large, too many, and covering the body. Remove them.
2. The body is near-black dark slate, much darker than the sea around it, so the waves read as dark whales or rocks
   sticking out of the water rather than water.
3. The WaveWall (right obstacle) has a dark cavity under the lip with a light horizontal smear — it looks like a mouth.

## Required
- **Body colour = sea colour.** Under the same light, the wave body near the base must look like the StormSea next to
  it (same blue-grey brightness and hue). Moving up the face it gets slightly LIGHTER and more teal where the water is
  thin (crest, lip, the curl tip), with a soft view-dependent translucency glow. Never darker than the sea. Backfaces
  and the inside of the curl are lit water (light teal-blue), not dark.
- Reuse the sea's normal ripples, Fresnel and specular so the surface texture visibly matches the sea.
- **Foam:** only (a) a thin, soft, broken white edge right on the lip tip and the very top of the crest, (b) a few
  thin faint streaks running DOWN the concave front face from the lip, and (c) soft broken foam where the wave meets
  the sea. Fine-grained noise, small features — no large patches, no spots on the back slope.
- **Objective check:** write a small script (Python/Pillow or C#) that, for the final `S2_WalkOnWater.png` and
  `S2_obstacles.png`, measures the mean luminance of the wave body pixels vs. the adjacent sea pixels (pick regions by
  fixed pixel boxes after looking at the image). The wave body must be within about ±15% of the sea luminance or
  lighter at the crest, never clearly darker. Put the numbers in the summary.

## Iterate
After each build + snapshot, look at `S2_WalkOnWater.png`, `S2_obstacles.png`, `S2_closeup.png` and ask: "Is this
water rising from the sea, or a dark animal/rock?" Iterate (at least 2 rounds) until it is clearly water. Save the final
images as `.orchestra/06i-r3-walk.png` and `.orchestra/06i-r3-obstacles.png`.

## Rules (same as before)
Use `.orchestra/run-06i3.sh` copied to `run-06i4.sh` with prefix `06i4-`. ONE Unity at a time; 15-minute stall kill.
`Assets/_Project/Art/Terrain`, `Assets/_Project/Art/Backgrounds`, `Assets/Idyllic Fantasy Nature/` byte-identical;
StormSea shader/include output unchanged; no hand-edited .unity files; keep all 06e/06j/06k/06l work; restore S0/S1/S3
scene files as in previous rounds; do not commit.

## Completion criteria
BUILD_ALL_COMPLETE; EditMode 0 failed; graphics run (StormWaveTests, SceneBuilderTests, HullWaterMaskRenderTests)
0 failed; PlayMode 0 failed; snapshots reviewed; Unity closed. Append "Fix round 3" to `.orchestra/task-06i-summary.log`
(shader changes, luminance numbers, test counts) and give the same as your final message.
