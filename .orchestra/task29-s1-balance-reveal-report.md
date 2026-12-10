# Task 29 — S1 balance and distant reveal

Implemented the task in the source project. No `_preview_copy` or `Builds` changes; shared sources were read immediately before localized edits.

- Replaced bailing with `BalanceModel` / `BalanceController`. Unlock: 38 unpaused seconds or 45% rowing progress. Waves grow over three phases (6–12 degrees of disturbance); counter-lean changes roll, which eases within ±14 degrees. Success requires 12 cumulative seconds within ±3.5 degrees. Sustained excessive tilt emits spray and a water sound and lowers rowing efficiency to 65% for 3 seconds. Progress is retained and there is no failure lockout.
- DesktopRig forwards held Q/E, including release, to balance. VR measures sideways head displacement in the tracking frame, with full counterweight at 25 cm. BoatRocker preserves the tracking rig's world pose, keeping the headset horizon level. Rowing and boom ducking remain available. The world-space safe-zone gauge, phase/time label, localized contextual cue and EN/KO tutorial/barks explain the mission.
- **Rolling barrel retained:** secured during balance, including cancelling an existing roll and clearing its tutorial; resumes afterward using reactive BoatRocker roll. This avoids competing left/right instructions.
- Deleted BailingController/Model, their metadata, obsolete generated water/bucket meshes and bucket authoring helper. Removed B input and bail localization/prompt bindings. No bailing result or RunStats fields existed, so none required replacement.
- Reveal: a white, initially invisible horizon point at 120 m fades in for 7 seconds before a 14-second approach to 28 m. The figure fades into view late in the approach, using a transparent, unfogged S1 material. S1_30–35 starts only after arrival; selection stays locked until dialogue finishes. Early selection permission cannot teleport the target. The target collider is 3.5 m, existing interaction rays reach 100 m, and the existing 1200 m camera far clip is sufficient. Ambient lightning suppression remains intact. Full rowing progress waits for balance completion; the existing 90-second fallback prevents lockout.
- Added an S1-only water shader and per-renderer hull transform mask. It follows the actual authored gunwale stations and clips lake fragments in both color and depth passes at maximum roll while retaining exterior storm shading. Other scenes' materials and BeaconFade remain independent.
- Updated both S1 dialogue resources, both strings tables, both story scripts, PLAY_GUIDE, story implementation notes and S1 snapshot preparation. Updated bailing tests and flow timing; added balance/reveal models, real Q/E input, physical VR lean/horizon, barrel suspension, pause, selection-distance and hull shader pixel coverage.

## Validation

- **Roslyn: 0 errors / 0 warnings** for Runtime, Editor, EditMode tests, PlayMode tests, Release player Runtime and Development player Runtime.
- **117 standalone NUnit cases passed, 0 failed**, including the actual new balance and light-reveal model tests.
- EN/KO key parity, valid JSON, dialogue IDs, UTF-8 text, new asset metadata and color/depth clipping checks passed.
- Reproducible compilation and standalone runner: `Temp/Task29Check/check.ps1`, `Runner.csproj`, `results.json`, `standalone-results.json`.

Unity execution is unavailable in this sandbox, as specified in the brief. **Rebuild the authored scenes with the existing BuildAll/SceneBuilder workflow before opening or playing the saved scenes**: their previously generated YAML has not been regenerated here and still predates script removal. Then run EditMode/PlayMode; run `HullWaterMaskRenderTests` with graphics enabled for actual shader/pixel verification, and inspect S1 gauge/reveal snapshots. No fresh Unity runtime, shader compilation or rendered pass is claimed.
