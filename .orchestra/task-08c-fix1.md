# Task 08c fix 1 - the obstacle wave shape is not acceptable

Read `task-08-common.md` and `task-08c-storm-look.md`. The code, sky, sea, rain and lens are accepted; change only the wave meshes, their generator
(`.orchestra/build_08c_waves.py`), `StormWave.shader` and the matching tests/migration lines.

## What is wrong (`.orchestra/08c-wave-*-material_*.png`)
Both waves look like a bar of soap / shark fin: one smooth blunt extrusion with rounded slab ends, no hollow under the lip, jagged stepped foam edges
(foam is painted per vertex on a coarse grid), and a square front edge at the base.

## What it must look like
A classic stylized cartoon / woodblock-print breaking wave:
- Profile (side view): long gently concave back rising from sea level, sharp crest, lip thrown clearly FORWARD and curling DOWN, with a real hollow concave face
  (barrel) under it, like a "C" or a breaking "9". The hollow must be obvious from the front and the three-quarter view.
- Along its length: crest highest in the middle and falling smoothly to ZERO height at both ends (like a hill), with slight asymmetry and 3-5 uneven peaks in the lip, so there are
  no slab ends and no visible vertical side walls. Widen the tapers beyond the judged length if needed (judging does not use the mesh), keeping the full-height
  core at the judged length 4 m / 12 m.
- Foam: chunky rounded scalloped foam clumps along the lip as real geometry (overlapping rounded blobs or finger shapes hanging from the lip), plus white foam at the foot of the
  face. Foam borders smooth and curved: evaluate them in the fragment shader from UVs, or align them to edge loops; never stair-steps or spikes.
- Face and back: 3-5 broad curved stripes following the flow up the face into the lip, slightly lighter teal on the dark navy body.
- Base edges thin out to nothing and sit a little below sea level, so it merges with the moving sea.
- Under 6k triangles each, clean normals, no self-intersection that shows, same pivot, scale, curl direction and vertex-colour meanings used by the shader.
- The wave wall is ducked under: keep its lower hollow edge consistent with `WaveWall.bottomEdge` 1.4 m where it passes the head.

## Check your own work
Render front, three-quarter front-left, side and player-eye view (camera 1.7 m high, 8 m in front, dark background, a flat dark sea plane at y=0) for both waves
to `.orchestra/08c-r2-*.png` with material colours matching the shader. LOOK at them and iterate until a stranger would say "ocean wave" at once.
Compare with the silhouette description above before finishing. Do NOT launch Unity. Do not commit.
