- **Stale distance test:** renamed it and changed the expected target to 110 m.
- **Faint reflection:** doubled additive brightness in the builder and saved material. Snapshot thresholds unchanged.
- **Smoke false positive:** added validation of the [normalized camera viewport](https://docs.unity.com/en-us/engine/6000.6/script-reference/unityengine/camera/rect), plus stronger rejection and recovery assertions.

**Validation:** Roslyn 0 errors / 0 warnings; standalone tests **119/119 passed**. Unity tests and snapshot verification await the orchestrator rerun. `_preview_copy` and `Builds` untouched.