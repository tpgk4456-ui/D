Fixed both scoped failures:

- **HullWaterMask:** corrected the builder’s lake-name lookup and made missing water fail the build instead of silently omitting the mask.
- **Q/E:** bindings already worked. Live headwind lowered test progress below the unlock threshold during input waits. Froze that test clock and added unlock assertions; real input polling remains enabled.

Validation: **Roslyn 0 errors / 0 warnings** across six configurations; **117 standalone tests + 2 root-cause probes passed**.

Unity batchmode rerun remains pending. `_preview_copy` and `Builds` untouched.