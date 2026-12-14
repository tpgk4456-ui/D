# Task 06i — Fix round 4 (from ICE to WATER, remove the seam line) — shading only

Context: `.orchestra/task-06i-smooth-wave-wall.md`, `task-06i-fix2.md`, `task-06i-fix3.md`, `.orchestra/task-06i-summary.log`.
Shape (fix round 2) is approved. Keep geometry, bounds, tri counts and all obstacle/judgment code unchanged — unless the
seam below turns out to be a mesh UV/normal seam, in which case fix only that seam in `StormWaveMesh.cs` without changing
the silhouette or judged dimensions.
Task 06m (S0 asset water) ran just before this; keep its work intact.

## What is wrong now (open these yourself)
`.orchestra/06i-r3-walk.png`, `.orchestra/06i-r3-obstacles.png`:
1. **Looks like ICE / a glacier**, not water: pale, milky, frosted light blue with a hazy white overlay, low contrast,
   flat matte look. Water would show the sky's reflection, glossy highlights, depth and ripples like the sea around it.
2. **Seam line:** a thin dashed white line runs diagonally up the back of the big decorative wave (and on the left
   obstacle). Find its cause (UV seam, normal/tangent discontinuity at a sweep or profile join, foam streak mask,
   wrap-around of the noise) and remove it. Verify with a close-up capture.
3. The WaveWall still reads somewhat like a rounded ice block from the front; making it read as glossy water with
   the curl lit and foam on the lip should help.

## Required
- Body = **the same water as the StormSea**: reuse the sea's exact reflection/specular/Fresnel/sky-reflection terms and
  normal-ripple scale so the wave surface visibly continues the sea's texture and gloss. No milky/hazy white overlay;
  reduce the translucency/scatter term so it only adds a SUBTLE teal glow in the thin lip (not over the whole body).
- Colour: base = sea colour; the face gets slightly deeper, more saturated storm teal-green (not paler); only the very
  thin lip/curl tip lightens. Contrast: visible gradient dark→light from base to crest with glossy highlights.
- Foam: keep thin broken foam on the lip tip/crest and soft patches at the waterline; nothing else.
- **Objective checks** on the final `S2_WalkOnWater.png` and `S2_obstacles.png` with fixed pixel boxes (script it):
  wave body mean luminance within ±15% of the adjacent sea (and never above +20% — above that reads as ice);
  wave body saturation at least 90% of the adjacent sea's saturation (not greyer/whiter); a 1-px-wide line detector
  (or simple local contrast check) along the former seam location shows no line. Put the numbers in the summary.

## Iterate
After each build + snapshot look at `S2_WalkOnWater.png`, `S2_obstacles.png`, `S2_closeup.png` and ask: "Is this
glossy storm water rising from the sea, or ice?" Iterate (at least 2 rounds). Save finals as
`.orchestra/06i-r4-walk.png` and `.orchestra/06i-r4-obstacles.png`, plus a seam close-up `.orchestra/06i-r4-seam.png`.

## Rules (same as before)
Copy `.orchestra/run-06i3.sh` to `run-06i5.sh` with prefix `06i5-`. ONE Unity at a time; 15-minute stall kill.
`Assets/_Project/Art/Terrain`, `Art/Backgrounds`, `Assets/Idyllic Fantasy Nature/` byte-identical; StormSea
shader/include output unchanged; no hand-edited .unity files; keep all 06e/06j/06k/06l/06m work; restore S0/S1/S3 scene
files as in previous rounds (careful: S0 now contains 06m's asset water — restore to the post-06m state, not older);
do not commit.

## Completion criteria
BUILD_ALL_COMPLETE; EditMode 0 failed; graphics run (StormWaveTests, SceneBuilderTests, HullWaterMaskRenderTests,
plus any 06m water tests) 0 failed; PlayMode 0 failed; snapshots reviewed; Unity closed. Append "Fix round 4" to
`.orchestra/task-06i-summary.log` (shader changes, seam cause and fix, luminance/saturation numbers, test counts) and give
the same as your final message.
