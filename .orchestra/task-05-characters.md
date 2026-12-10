# Task 05 — Character redesign + art fixes in Blender (Eyes on the Light)

Repo root: `C:/Users/USER/orchestra-test`. Blender: `C:/Program Files/Blender Foundation/Blender 5.2/blender.exe`.
**Read first:** `vr_project/character_design/character_spec.md` (the design spec — follow it exactly: proportions, hex palette, faces, outfits, poly budget, glow rule, pivots).
Existing code to reuse (do not rewrite unrelated parts): `lowpoly_reels/scene_concepts.py` (helpers `swatches`, `glow`, `rings`, `spar`, `ico`, `tint_faces`, `sleeve`, `jesus`, `rower`, `storm_rig`, `lakeshore`), `lowpoly_reels/island_gen.py` (`mesh_object`, `plant_tree`), `lowpoly_reels/export_unity_assets.py` (FBX export + QA gate + review sheets).
Style: flat-shaded faceted low-poly, per-face vertex colours only (no textures), same look as the existing boat/water.

## 1. New module `lowpoly_reels/characters.py`
Builders that create Blender mesh objects (with scene_concepts-style materials so `export_unity_assets.material_color` bakes them):
- `jesus(location, rng, *, reaching)` — spec §2. Cream robe, sea-blue mantle draped diagonally from the left shoulder and falling wide down the back, brown cloth belt, sandals, shoulder-length dark-brown wavy hair with centre part, short rounded beard, simple face (eyes with highlight dot, brows, nose, smile wedge). Standing = arms slightly open, palms forward; Reaching = right hand reaching toward −Y (the player). Glow rule: robe + skin use `glow()` materials with strength ≈ 1.1 (→ vertex alpha ≈ 0.45), mantle strength ≈ 0.5 (alpha ≈ 0.75); hair/eyes/belt/sandals lit (principled). Keep a "Soft gold halo" object for the concept stills but recolour it warm cream `FFF1D6`.
- `peter(location, rng)` — spec §3, standing, fist pose.
- `disciple(variant, location, rng, *, pose)` — spec §4 variants "A","B","C","D"; `pose="standing"` (variant-specific arm pose from spec) or `pose="rower"` (seated, for the boat).
Total per character ≤ 3,000 tris. Pivot: feet centre at `location`, facing −Y.

## 2. Wire into existing scripts
- `scene_concepts.jesus(...)` → delegate to `characters.jesus` (keeps the concept stills consistent).
- `scene_concepts.rower(side, y, colors, wood, rng)` → seated rowers built with `characters.disciple(..., pose="rower")`: left (side −1) = variant C (navy), right (side +1) = variant A (coral), colours 15% darker (storm). Keep the same seat positions, the oar geometry and hand positions on the oar.
- `export_unity_assets.boat_storm`: update the name lists so each `Disciple_L/R.fbx` still contains exactly two children named `Body` (torso, head, hair, face, beard) and `Arms` (sleeves, hands, oar shaft, oar blade), `Arms` pivoted at the shoulder `Vector((side*0.80, y+0.23, 1.20))` exactly as now (Unity's DiscipleRower rotates `Arms`). Hull/boom must not pick up character parts.
- `storm_rig`: storm sail ("Rain-darkened sail") becomes dark rain-soaked navy, 5 shades within `2B3A5C`–`3A4C70`. Keep its billowing shape.
- `lakeshore`: the Unity title view looks sparse — add 3–4 more trees and scale existing trees ~1.25× on the part of the bank near the boat; sand a warmer, more saturated tone (target around `D9B27A`, keep per-face variation).
- New export jobs in `export_unity_assets.main` jobs dict: `peter_standing` → `Peter_Standing.fbx`, `disciple_standing_b` → `Disciple_Standing_B.fbx`, `disciple_standing_d` → `Disciple_Standing_D.fbx` (each one joined mesh named `Figure` under a root group named like the file), plus `bow_splash` → `BowSplash.fbx`: a white/pale-cyan faceted spray + foam sheet (~1.6 m wide, ~1.0 m tall) that bursts up from water level against a hull side; pivot at the water contact point; it may contain airborne droplets (use `accept=` for floating parts). Existing `jesus_standing/jesus_reaching` jobs keep their names/hierarchy (`Figure` under `Jesus_Standing`/`Jesus_Reaching`), halo still deleted.

## 3. Turnaround sheet `lowpoly_reels/character_sheet.py`
Blender EEVEE, neutral warm-grey background, soft key light. For each of Jesus (standing), Jesus (reaching), Peter, Disciples A–D (standing): front / side / back views side by side with a label. Save `vr_project/character_design/turnaround_<name>.png` (1800×900) and one combined `vr_project/character_design/character_sheet.png` (all characters front view in a row + a 3/4 close-up of the Jesus and Peter faces). Command:
`& $blender -b --factory-startup -P lowpoly_reels/character_sheet.py -- --out-dir vr_project/character_design`

## 4. Export to a STAGING folder (not the Unity project)
`& $blender -b --factory-startup -P lowpoly_reels/export_unity_assets.py -- --out vr_project/EyesOnTheLight/.orchestra/art_v2 --skip-sky --review vr_project/EyesOnTheLight/.orchestra/art_v2/review`
Also re-render the concept stills: `& $blender -b --factory-startup -P lowpoly_reels/scene_concepts.py -- --scene all --preview --out-dir vr_project/EyesOnTheLight/.orchestra/art_v2/concepts`

## Done when
- Both export commands run without exceptions; the final `{"qa": ...}` line shows `pass: true` for every asset.
- `art_v2/Models/` contains all previous FBX names plus `Peter_Standing`, `Disciple_Standing_B`, `Disciple_Standing_D`, `BowSplash`.
- Turnaround PNGs + `character_sheet.png` exist. Look at them yourself (open the PNGs) and fix obvious problems: faces readable, mantle visibly blue from the back, no floating/intersecting parts, silhouettes match spec.
- Report tri counts per character and the BowSplash pivot/orientation (which way the spray faces) in your final summary.
If Blender cannot run in your sandbox, say so clearly; write the code carefully so it runs, and stop retrying.
