# Task 06i — Fix round 2 (wave SHAPE and COLOUR)

Context: task spec `.orchestra/task-06i-smooth-wave-wall.md`, your summary `.orchestra/task-06i-summary.log`,
fix-round-1 prompt and log `.orchestra/codex-06i2.log`. Fix round 1 was cut off by a usage limit: its LAST edits
(the python string replacements at the end of `codex-06i2.log`, touching `Editor/StormWaveMesh.cs`,
`Editor/SceneBuilder.StormWave.cs`, `Tests/EditMode/StormWaveTests.cs`) were written to disk but never built or tested.
Start by reading the current code, then build.

## What is wrong now (look at these images yourself)
- `.orchestra/06i-r1-walk.png` — the decorative wave reads as a WHALE / fat blob: one rounded solid hump, uniform flat
  teal, no concave front face, the crest does not curl forward and down, and a hard white stripe runs along its base
  like a painted outline.
- `.orchestra/06i-r1-obstacles.png` — the WaveWall reads as a rounded rectangular BLOCK (tofu / sofa): near-vertical
  front, flat level top, and a straight horizontal white stripe across its face like a painted line. The SideWaves
  are small rounded blobs of the same kind.
- Colour: all waves are a uniform, saturated, light teal that is much brighter than the desaturated blue-grey storm
  sea, so they look pasted on instead of rising out of the water.

## Required look
1. **Profile (all three waves, one shared generator):** a classic breaking wave, asymmetric.
   - Long gentle back slope rising out of the sea (back slope width about 2–3x the height).
   - Steep CONCAVE front face (hollow, curving inward).
   - Crest thrown forward: the lip overhangs the front face by roughly 30–40% of the height and curls DOWNWARD,
     getting thin at the tip (the tip is thin water, not a rounded log).
   - The crest line is NOT a straight level edge: its height and overhang vary smoothly along the length (several
     gentle peaks), and the ends lower gradually into the sea over at least the outer 25% of the length on each side.
   - Solid body, no visible underside or hole; the skirt stays hidden below the sea surface.
2. **WaveWall:** from the player's view (S2_obstacles snapshot and the walk camera) it must read as a wave front
   whose lip curls TOWARD the player over the lane, not a box. Keep the judged 1.4 m lowest edge and 0.8 m thickness
   in the judged centre; do not change ObstacleJudge, WaveWall/SideWave logic, timings or volumes.
   **SideWave:** a smaller rolling crest of the same family, curling toward the lane.
3. **Colour:** read the S2 StormSea material colours. Near the waterline the wave colour must EQUAL the sea colour
   (same deep, desaturated blue) so there is no visible seam; it gets lighter and slightly more teal/translucent only
   in the thin upper crest and lip (fake subsurface, view-dependent). Overall saturation matches the sea.
4. **Foam:** NO solid white stripes or outlines anywhere (remove the base stripe and the horizontal face stripe).
   Foam only as soft, noise-broken white on the lip tip and crest, with a few thin streaks running down the front face,
   plus soft broken patches (not a line) where the wave meets the sea. Spray particles may stay.
5. Keep smooth shared normals, triangle budget (< 10k each), sea-following, existing tests. Update tests if the
   bounds change, but keep the judged-dimension checks.

## Iterate on the look
After each build + snapshot, open `S2_WalkOnWater.png`, `S2_obstacles.png`, `S2_closeup.png` and honestly ask:
"Would a person call this a curling ocean wave, or a blob / block?" Do at least 2 look iterations and stop only when
every wave clearly reads as a curling breaking wave. Copy the final images to `.orchestra/06i-r2-walk.png` and
`.orchestra/06i-r2-obstacles.png`.

## Rules
- Copy `.orchestra/run-06i2.sh` to `.orchestra/run-06i3.sh` with log/result prefix `06i3-` and use it
  (modes build, edit, graphics, play, snap). ONE Unity process at a time; it kills Unity if the log stalls 15 min.
  If Unity is already running, wait; do not start a second one.
- `Assets/_Project/Art/Terrain`, `Assets/_Project/Art/Backgrounds` and `Assets/Idyllic Fantasy Nature/` must stay
  byte-identical. Do not hand-edit .unity files. Keep all 06e/06j/06k/06l work. S0/S1/S3 scene files must not change
  except through the builder in ways unrelated to waves (restore them if the builder rewrites them identically-meaning).
- Do not commit.

## Completion criteria
Build ok (BUILD_ALL_COMPLETE); EditMode 0 failed; graphics run (StormWaveTests, SceneBuilderTests,
HullWaterMaskRenderTests) 0 failed; PlayMode 0 failed; snapshots taken and reviewed; Unity closed.
Append a "Fix round 2" section to `.orchestra/task-06i-summary.log` (what changed in profile/colour/foam, tri counts,
test counts) and give the same as your final message.
