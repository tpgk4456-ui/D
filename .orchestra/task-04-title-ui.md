# Task 04 — Restyle the S0 title menu to match the new Idyllic Fantasy Nature background

## Context
- Project `C:/Users/USER/Desktop/과제/VR_project`. Tasks 02/03 replaced all scene backgrounds with the Idyllic Fantasy Nature asset (bright sky, green grassy hills, lush trees, blossoms, sandy beach). See `.orchestra/snapshots/Title.png`, `Title_ko.png`, `S0_inland.png`, `S0_Lakeshore.png`.
- The title menu is built in code: `Assets/_Project/Scripts/Flow/TitleMenu.cs` (world-space canvas 1700×1020, title, Korean title, scripture reference, English/한국어 language buttons, Start button, controls hint). It currently uses `WarmPanel` (bevelled dark-brown panel `WarmPanel.Dark` with gold `WarmPanel.Gold` edge, gold buttons, dark navy unselected button). That look no longer fits.
- `WarmPanel` is ALSO used by dialogue boxes, hint cards, barks, result panel etc. **Do not change `WarmPanel` or any non-title UI.** This task only restyles the title menu.

## Design direction ("Idyllic" title)
- Panel: soft warm-ivory, semi-transparent (alpha ≈ 0.78–0.85) so the meadow/sky read through slightly; rounded corners (radius ≈ 48 px in canvas units) instead of bevel cuts; thin leaf-green border (≈ 6 px, colour ≈ #5E8C3A) with a faint inner highlight.
- Title "Eyes on the Light": deep forest green (≈ #2F5A2A) with a subtle soft warm-gold glow/shadow (Unity `Shadow`/`Outline` effects are fine). Korean title and scripture reference in a muted moss/brown (≈ #4F5B3A), readable.
- Decorative leaves: use leaf textures from the package (`Assets/Idyllic Fantasy Nature/Textures/FX/Leaf_01.png`, `Leaf_02.png`, `Leaf_03.png`, `Blossom.png`) as `RawImage`s (reference the texture assets directly so they serialize; never edit or reimport package assets — if the texture import settings make them unusable in UI, copy the PNG into `Assets/_Project/Art/UI/` with your own import settings). Place small clusters at two opposite corners (top-left and bottom-right) and a tiny sprig flanking the title, tinted with leaf greens and a few blossom pinks. Decorations must have `raycastTarget = false` and must not overlap any text or button rect.
- Buttons: rounded pills (radius = half height).
  - Selected language: leaf-green fill (≈ #6BA34A) with white label, plus a soft outline.
  - Unselected language: translucent ivory/white fill (alpha ≈ 0.6) with forest-green label and thin green border.
  - Start: warm sunlit gold-to-green feel — e.g. solid warm gold (≈ #F2C45A) with forest-green label, slightly larger shadow; highlighted/pressed states derived from it (lighter / darker).
  - Highlight / pressed / selected (hover) colours must stay clearly distinguishable from the persistent "selected language" state (the existing code uses an Outline to mark the chosen language — keep an equivalent persistent marker).
- Controls hint text: small, muted green-grey.
- Keep the existing layout positions/sizes, font sizes, canvas size, placement logic (`RefreshPlacement`), fade-in/out, keyboard shortcuts, VR ray + mouse interaction, `PrepareForSceneLoad`, localization refresh, and all public API exactly as they are. Only visuals change.

## Implementation notes
- Create a new runtime graphic `Assets/_Project/Scripts/Flow/RoundedPanel.cs` (a `MaskableGraphic` like `WarmPanel`, generating a rounded-rect mesh with configurable corner radius and segment count, optional border ring via a second instance). It must serialize correctly in generated scenes (no transient sprites), same as `WarmPanel`.
- Put title palette constants in a small static class (e.g. `IdyllicTitleStyle` in `Scripts/Flow/`).
- `TitleMenu.Configure` builds the new visuals; `Style(...)` uses the new palette. If existing tests reference object names like "Gold Edge"/"Translucent Inset" or `WarmPanel` on title objects, update them to the new names/types, keeping every behavioural assertion (text fit, button hit-tests, language selection, fade, placement, separation from story panels).
- The title canvas is created by `SceneBuilder` for S0 (via `TitleMenu.Configure`) and saved into the scene; rebuild must be deterministic.

## Tests
- Existing EditMode tests (`TitleContextTests`, `SceneBuilderTests`, `PlayerBuildRegressionTests`) and PlayMode tests (`TitleContextPlayTests`, `DesktopSmokeTests`, `FullFlowSmokeTests`) must still pass. List any test you change and why.
- Add EditMode test(s) in `TitleContextTests` (or a new `TitleStyleTests.cs`): the saved S0 title uses `RoundedPanel` for panel and buttons (no `WarmPanel` under the title canvas); selected vs unselected language buttons have different fill colours and label colours with contrast ratio ≥ 4.5:1 for every label against its own fill; leaf decorations exist, are non-raycast, and their rects do not overlap any button or text rect.

## Constraints
- Never edit anything under `Assets/Idyllic Fantasy Nature/`.
- No change to non-title UI or to scene backgrounds.
- Do not launch Unity; the orchestrator will run BuildAll, EditMode + PlayMode tests and snapshots (`Title.png`, `Title_ko.png`). Code must compile for Unity 6000.6.2f1 (check against installed assemblies as before). New runtime scripts go in existing runtime folders (Flow already has an asmref).

## Final message
Files changed/added, the final palette, how decorations avoid overlap, every test changed and why.
