Implemented Task 14.

Changed files cover:

- Localization settings, F10/title toggle, immediate UI refresh, and scene loaders.
- English/Korean dialogue databases and 50-key UI string tables.
- Larger world-space text, panels, and aligned bark labels.
- Localization tests and snapshot tooling for all four requested views.
- Story README and [English/Korean play guide](/C:/Users/USER/orchestra-test/vr_project/PLAY_GUIDE.md).

Validation: **Roslyn: 0 errors, 0 warnings across four assemblies. Standalone tests: 42 passed, 0 failed.**

Unity EditMode/PlayMode tests, builds, and PNG rendering remain for the orchestrator. The snapshot helper checks projected glyph height and clipping.