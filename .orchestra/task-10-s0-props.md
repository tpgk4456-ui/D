# Task 10 — Scene 0 quest props in Blender (Eyes on the Light)

Repo root `C:/Users/USER/orchestra-test`. Blender `C:/Program Files/Blender Foundation/Blender 5.2/blender.exe`.
Read: `vr_project/story/dialogue_script.md` (section "Scene 0") for what the props are for; `vr_project/character_design/character_spec.md` (style, palette, crowd should follow the character style); existing code `lowpoly_reels/characters.py`, `scene_concepts.py`, `export_unity_assets.py` (export + QA gate + review sheets, `group()`, `join()`, `set_pivot()`).
Style: flat-shaded faceted low-poly, per-face vertex colours (no textures), matching the existing boat/shore. Palette: Wood Brown `A0612F`, dark wood `6B4434`, rope/Warm Sand `F2C46D`–`D9B27A`, cream `F5E6C8`.

## Props → new export jobs in `export_unity_assets.main` (one FBX each, root group named like the file)
| Job / FBX | Content | Notes |
|---|---|---|
| `oar_prop` → `Oar_Prop.fbx` | One free oar, ~2.4 m: round shaft with a hand grip end, broad blade (match the oars in `wooden_boat`). | Pivot at the shaft **centre of mass**, length along local Z (Unity) so it can be grabbed in the middle. ≤ 200 tris |
| `mooring_stake` → `Mooring_Stake.fbx` | A wooden stake hammered into sand + a coiled rope on the ground beside it. | Separate child meshes: `Stake` (pivot at sand level), `Coil`. ≤ 600 tris |
| `mooring_knot` → `Mooring_Knot.fbx` | The knot wrapped around the top of the stake with a short loose rope end sticking out (the part the player grabs). | Its own FBX so Unity can animate/hide it. Pivot at the knot centre. ≤ 300 tris |
| `net_pile` → `Net_Pile.fbx` | A heap of fishing net (draped faceted sheet with a few cork floats) big enough to hide an oar under it (≈ 2.6 × 1.0 × 0.35 m). | Pivot at ground centre. Hollow underneath is fine. ≤ 900 tris |
| `basket` → `Basket.fbx` | Woven basket (~0.45 m diameter) filled with barley loaf chunks and fish. | Pivot at the base centre. ≤ 500 tris |
| `crowd` → `Crowd.fbx` | 8–12 small, simplified walking villagers in muted earthy robes (cream, ochre, grey-brown, dull red), varied heights, a few carrying baskets/children; they read as a group of silhouettes at 40–60 m. | Reuse `characters.py` bodies in a simplified/cheaper form (no faces needed). Spread over ~10 m along local X. Pivot at ground centre. ≤ 4,000 tris total |

Also add **3 extra baskets** placement is done in Unity; just the one Basket asset is needed.

## Run (staging only, not the Unity project)
`& $blender -b --factory-startup -P lowpoly_reels/export_unity_assets.py -- --out vr_project/EyesOnTheLight/.orchestra/art_v2 --skip-sky --only oar_prop,mooring_stake,mooring_knot,net_pile,basket,crowd --review vr_project/EyesOnTheLight/.orchestra/art_v2/review`

## Done when
- Command runs without exceptions; final `{"qa": ...}` shows pass for the 6 new assets (use `accept=` only for truly intended findings, e.g. net hollow or crowd figures as separate parts, and explain).
- Open the review PNGs yourself and fix obvious problems (floating parts, wrong scale vs. a 1.75 m person, unreadable shapes).
- Do not change existing jobs/assets. Do not touch `vr_project/EyesOnTheLight/Assets` (another agent works there).
- Summarize tri counts, pivots and orientation of each asset (which axis the oar length runs along in Unity, where the knot's loose end points).
