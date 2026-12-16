# Task 08c - Storm look for S1 and S2: typhoon sky, dark stylized sea and waves, rain on the lens, rowing speed rush

Read `.orchestra/task-08-common.md` first. You own: `Art/Shaders/*` (StormSea, StormWave, new ones), `Scripts/Scenery/*`, `Scripts/Boat/BoatSpeedEffects.cs`,
`Scripts/Flow/WeatherController.cs`, S1/S2 storm materials and meshes in `Generated/`, `Assets/Settings/*_Renderer.asset` (through the migration),
`Assets/ThirdParty/`, their tests, `Editor/Migration08c.cs`. Current look: `.orchestra/06i-r4-obstacles.png`, `.orchestra/snapshots/S1_Boat.png`.

1. Sky (S1, S2). The 360 sky is just blue clouds. Replace it with a near-black typhoon sky: heavy, dark, slowly swirling cloud mass over the full sphere with no
   seam or pole pinch, barely lighter toward the horizon, faint flicker inside the clouds driven by the existing StormLightning. Cheap procedural skybox shader
   or baked texture. Fog and ambient match it, so the horizon melts into darkness. The light pillar and Jesus must stand out strongly.
2. Sea. The user finds the waves very ugly: noisy texture and pale lumps like ice. Make it clearly STYLIZED and DARK: deep navy/near-black teal, smooth clean
   shapes, 2-3 soft colour bands by height/slope, crisp white-grey foam shapes only on crests and a few streaks, subtle rim from lightning. Remove the fine
   noise. Keep the Gerstner spectrum and `StormSea` height API exactly (boat, markers and walking use it) and the hull mask.
3. Obstacle waves (S2 side wave and wave wall). New stylized curling wave: a readable rising wall with a curled lip, chunky foam crest, dark body with a few flowing
   stripes, spray at the lip, base blending into the sea with foam, no boxy ends (taper into the sea). Build the meshes in Blender headless (no suitable CC0/MIT model
   was found), low poly (<6k tris each), keep the size, pivot and curl direction that `ObstacleFactory.DressWave` expects (curls toward local -Z; lengths 4 m and 12 m).
   Same palette as the sea, but a bright foam lip so it is seen at once. Render previews to `.orchestra/08c-wave-*.png` and look at them.
4. Rain. S1 and S2: clearly visible heavy slanted rain around the player in all directions, following them, plus small splashes on the near sea. Within a Quest budget
   (about 1500 live particles, stretched billboards or one scrolling mesh cylinder).
5. Lens effect: ONE full screen pass (`StormLens`) that does both, and is skipped completely when both strengths are 0 and in S0/S3/title:
   - Raindrops on the screen: small beads that appear, sit, and sometimes slide down leaving a thin trail, refracting the image. Written from scratch. Subtle in the
     centre so ring, gauge and warning text stay readable. In VR the same drops in both eyes at the same screen position and about half strength.
   - Rowing rush: on each Perfect/Good stroke a quick attack (about 0.1 s) and release (about 0.6 s), plus a small sustained part from boat speed: radial blur at the edges only (clear centre),
     and thin speed streaks at the edge. Perfect stronger than Good. Adapt the MIT shader in `.orchestra/oss/UnityURP-RadialBlurShader` (copy its LICENSE to
     `Assets/ThirdParty/RadialBlur/`, credit it in the shader header).
   - Desktop camera: wide-angle kick, FOV +10 to +14 degrees with the same envelope, restored exactly on pause, scene change and disable. In VR NEVER change the FOV or
     camera; only the edge effect at reduced strength, for comfort.
   Use the URP 17 render graph (Full Screen Pass Renderer Feature or own feature) on both PC and Mobile renderers; works with multiview (`_X` textures, stereo eye index),
   MSAA, and SceneSnapshot cameras. Put one serialized switch and strengths in a component so the user can tune or turn it off.
6. SceneSnapshot: add captures for S1 at stroke peak and S2 with a side wave, wave wall and lightning marker visible, so the conductor can judge the look.

Tests: FOV returns exactly; FOV untouched when XR is active; pass inactive in S0/S3; shaders have stereo macros and compile-safe variants; StormSea height results unchanged; rain budget.
