Fixed four source/test files.

- **Seven cargo failures:** aiming depended on cursor lock in batchmode. Tests now set rig yaw/pitch through its public API, verify live camera direction, and retain real E input plus all cargo assertions.
- **Eye-height failure:** a late XRI simulator callback reset the camera offset in world coordinates. DesktopRig now clears it after scene callbacks. The intended **1.7 m above sand** expectation remains.

Validation: **Roslyn 0 errors / 0 warnings; 115 standalone tests passed.** Unity batchmode timed out during licensing initialization, so Unity verification remains pending.

`InitManagerOnStart = true` preserved; `_preview_copy` and `Builds` untouched.

[Fix report](C:/Users/USER/orchestra-test/vr_project/EyesOnTheLight/.orchestra/task2526-fix-round-report.md)