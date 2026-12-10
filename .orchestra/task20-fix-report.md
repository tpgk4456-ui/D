# Task 20 fix round

Completed the five fixes in the main project. Unity was not launched. BuildAll,
full EditMode/PlayMode tests, PhysX cooking and rendered review remain orchestrator
checks. No files under `_preview_copy` were edited.

## Failures and fixes

1. **Inland height:** the 3 m shoreline ramp and coarse samples interpolated from
   submerged ground to a low sand-clearance cap, leaving x=-14.2 about 1.5 cm high.
   Shortened the ramp to 1.8 m, sampled the sand edge and x=-14.2 explicitly, and
   increased the smooth rise outside the sand rectangle. The numerical probe gives
   approximately 0.1375 m at x=-14.2, z=-4/2/8. The terrain remains below the original
   sand at x=-13.5; walk-area geometry and limits are unchanged.
2. **Quest geometry check:** the saved failure points to MainlandSceneTests line 63,
   the upward-normal assertion. Independent Z jitter folded three terrain triangles
   near the sharply curving coast. Constrained jitter to X so rows cannot cross.
   Both visual and collision normals now have explicit assertions and diagnostics.
   The original two static renderers, shared lit vertex-color material and alpha=1
   checks remain. Added geometry is **5,608 rendered triangles**: terrain 2,300,
   dressing 3,308, below 25,000.
3. **PhysX huge-triangle warning:** the visual horizon mesh was also the collider,
   with edges exceeding 500 m. Save a separate `S0 Mainland Land Collision.asset`
   and recursively bisect its longest edges until every edge is at most 250 m.
   Subdivision preserves the rendered triangle planes and full land coverage,
   including the far-inland ray tests. No additional renderer or material is added.
4. **Sunset static-batch error:** PlayMode read `sharedMesh.colors` after Unity
   replaced the mesh with an unreadable static batch. The sunset test now checks
   the lit shader, unchanged material/mesh references, enabled renderers, warm
   sun/ambient lighting, fog and the real walk boundary. Source vertex colors and
   alpha remain checked in EditMode; static batching stays enabled.
5. **U+FFFD localization failure:** no corrupt resource values were found. The
   original NUnit substring assertion produces a false positive under Unity's
   bundled Mono: it reports U+FFFD present in `Eyes on the Light` in en-US, ko-KR
   and invariant cultures. Replaced it with ordinal `IndexOf(char)` and extended
   validation to strict UTF-8 resource decoding and parsed dialogue text. The
   same Mono probe confirms clean text returns -1 and injected U+FFFD is detected.
   Localization and dialogue JSON content did not require rewriting.

## Changed files

- `Assets/_Project/Editor/SceneBuilder.Mainland.cs`
- `Assets/_Project/Tests/EditMode/MainlandSceneTests.cs`
- `Assets/_Project/Tests/EditMode/TitleContextTests.cs`
- `Assets/_Project/Tests/PlayMode/MainlandSunsetTests.cs`
- `.orchestra/task20-fix-report.md`

SHA-256 comparison against the pre-edit tracked files found changes only in those
four C# files. Task 21's BailingController/Model, BoatMissions, StormRig,
StormLightning code and all task 22 expression assets/builder work are intact.
The pre-existing untracked `.orchestra/last-codex-20fix.md` was left intact.

## Verification

- **Roslyn: 0 errors / 0 warnings**, Runtime, Editor, EditMode and PlayMode assemblies;
  source discovery includes all current C# files.
- **Standalone NUnit: 106 passed / 0 failed**, including task 21 models, existing
  mainland primitive winding tests and the new collider subdivision regression
  (edge limit, winding, planarity and preserved projected area).
- **Localization:** 87 keys per language, 73 referenced keys, eight JSON resources,
  966 decoded string values; no missing keys, parity mismatch, malformed UTF-8 or
  U+FFFD values.
- **Geometry probe:** runs the sample-generation and mesh-helper code extracted
  directly from the production builder under bundled Mono. With Perlin noise
  replaced by 0, 0.5 and 1, all three runs have zero inverted terrain/collider
  faces, collider edges <=250 m and matching rendered/collider heights at the
  tested points. These runs produce 3,942 collider triangles. Native FBX hill
  sampling is omitted from the probe and remains a Unity check.
- Added Unity regressions for the sand seam/inland rise at all three failing Z
  positions and separate collider/visual topology. `git diff --check` passes.

Reproducible commands and outputs are under ignored `Temp/Task20FixSourceCheck/`:
`check.ps1`, `Runner.csproj`, `standalone-results.json`, `geometry-count.json`,
`audit-localization.js`, `localization-audit.json`, `probes.ps1`,
`culture-probe.log`, `geometry-probe.log`, and the pre-edit hash inventory.
