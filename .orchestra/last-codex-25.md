Implemented shader retention and safe fallbacks, isolated scene setup from fade failures, restored title initialization, blocked untouched oars from auto-loading, and corrected desktop camera/dialogue framing.

Roslyn: **0 errors, 0 warnings**. Standalone tests: **115/115 passed**. Added regressions; Unity/player validation remains with the orchestrator. The exact idle title bypass still needs that run.

After rebuilding the development player:

```text
Builds\Windows_Dev\EyesOnTheLight.exe -desktop -smoketest -autoquit 20 -logFile .orchestra\player-smoke.log
```

Expect exit 0 and `SMOKE_TITLE_VISIBLE` / `SMOKE_PASS`.

[Changed files, root-cause evidence, and validation instructions](/C:/Users/USER/orchestra-test/vr_project/EyesOnTheLight/.orchestra/task25-player-build-fixes-report.md). Tasks 19–24 assets, `_preview_copy`, and `Builds/` were left intact.