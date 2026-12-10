# Task 21 — S1 playtest fixes: sail blocks the view, invisible bailing scoop, weak bailing, sky lightning

Unity project: `vr_project/EyesOnTheLight`. Tasks 19 (title UI / DesktopMode / contextual prompts / `SceneBuilder.cs` title code) and 20 (`SceneBuilder.Shore.cs`, S0 terrain) were just finished by other agents — keep their changes. Another agent may work in parallel on character face expressions in `lowpoly_reels/characters.py` + character FBX/model selection (task 22) — do not edit those.
Reference snapshots: `vr_project/_preview_copy/.orchestra/snapshots/S1_Boat.png`, `S1_light_hint.png`.

User feedback (translated):
1. "On the sea the sail is too low, so I can't see ahead."
2. "It tells me to bail water with the basket, but I can't see any basket, and when I press B it bails so little each time that it's hard."
3. "From S1 on, add lightning strikes in the sky and flashing effects."

## 1. Sail / forward view
In S1 (and S2/S3 if the same boat rig is used from the player's seat) the dark blue sail + yard hang right in the centre of the forward view (top-centre of the snapshot) and hide the approaching light. In a storm the sail would be furled anyway: furl/reef it tightly onto a yard that sits higher on the mast (or lower the mast's visual height into a reefed bundle) so that from the player's head position the whole sail/yard is above +28° elevation or clearly off the line of sight to Jesus/the light at every point of the S1 approach, while the mast stays (it is part of the boat's identity). Keep the swinging boom obstacle working (it may stay where it is if it does not block the view at rest). Add an EditMode/PlayMode assertion: from the player camera, the line of sight to the light target is not occluded by sail/yard renderers (raycast or bounds/angle check) during the S1 light event.

## 2. Bailing: visible scoop + stronger tosses
- Read `BailingController.cs`, `BailingModel.cs`, `SceneBuilder.BoatMissions.cs` (scoop body ~line 89). The hint/dialogue calls it a basket/bucket ("바구니"/"bucket" — check `Resources/Dialogue` S1_50–52 and hint T1b, keep wording consistent with whatever object you show: a wooden bailing bucket or a woven basket — pick the one the text says, or adjust the text in both languages).
- Make the scoop clearly visible: a low-poly wooden bucket (vertex colours, matching style) resting on the boat floor next to the player with a soft glow outline/pulse while the bailing mission is active. Desktop: pressing B shows the bucket in the right hand, plays a scoop-down → lift → toss-over-the-gunwale animation (~0.6 s) with `water_scoop`/`water_toss` sounds and a splash particle over the side. Holding B repeats the toss automatically every ~0.7 s. VR: the bucket is grabbable; a scoop motion below the water line then a toss over the side counts (keep existing VR logic if present, just make the object visible and grabbable).
- Show the water level in the boat visually (a water plane in the hull that rises/falls) if it isn't already, so the player sees the effect of each toss.
- Tune `BailingModel`: one toss removes clearly more (≈ −0.15 of the level instead of −0.08, efficiency floor kept but softened, e.g. `1 − 0.35·max(0, level − 0.3)/0.7`), water still rises (+0.012/s) so it is a light chore, not a grind: from the start of the mission the player should be able to empty the boat with ~5–7 tosses. Update the tests/docs that encode the old numbers (`PLAY_GUIDE.md`, `.orchestra` notes are optional).

## 3. Sky lightning + flashes (S1, S2; S3 calms down)
- Add an ambient storm lightning system separate from the gameplay lightning hazard (`StormEvents`/existing "lightning_charge" mechanic — keep those): every 6–14 s (random, seeded), a bright jagged bolt (line/mesh with emissive white-blue, branches, 0.15–0.3 s with 1–2 re-strikes) appears in the far sky at a random azimuth within ±70° of forward, the whole sky/clouds flash (briefly raise directional/ambient light + skybox/cloud tint, 2–3 flicker pulses), and `thunder_crack` plays after a 0.3–2 s delay matched to distance. Occasionally (1 in 4) a sheet-lightning flash inside the clouds without a visible bolt.
- Comfort/accessibility for VR: cap flash intensity (no full-white frames; max ambient boost ~2.5×, each pulse ≤ 120 ms, no more than 3 pulses/s), and add a "Reduce flashing" boolean (default off) in a static settings class that halves intensity and removes re-strikes — wire it to a desktop key-free setting is optional, but expose it for later.
- Never flash during the S1/S2 dialogue Scripture lines (Jesus' "Cheer up! It is I!…" moment) — pause the ambient system while `StormEvents` is in the light/choose phase or the DialogueBox shows a Jesus line. S3 (calm after the storm): stop lightning when the wind ceases.
- SceneSnapshot: add `S1_lightning.png` captured during a strike.

## Tests
- Tests for the sail line-of-sight, BailingModel numbers (5–7 tosses to empty), held-B auto repeat, ambient lightning schedule (deterministic seed, interval range, pause during Jesus lines, reduce-flashing halves intensity). Keep every existing test passing (FullFlowSmokeTests etc.).
- Roslyn source-check 0 errors / 0 warnings. Unity can't run in your sandbox — the orchestrator builds, tests, snapshots. Do not edit `_preview_copy`. Summarize changed files and the new numbers.

## Skills to read first (installed in `~/.codex/skills/`, same copies under `C:/Users/USER/orchestra-test/external-skills` and `blender-skills/skills`)
- `unity-lighting-vfx` (lightning bolt/flash, particles, URP light flicker), `unity-physics` (bucket / water toss), `unity-audio` (thunder delay, spatial audio), `unity-input-correctness` (held-B repeat with the Input System), `unity-testing`.
- `hz-immersive-designer` — VR comfort: follow its photosensitivity/flash and comfort guidance for the lightning; `hz-unity-code-review` — Quest performance pitfalls (no per-frame allocations, no Find* in Update).
- Optional: `blender-weather-fx` for storm/lightning look references.
Mention in your summary which skill guidance you applied.
