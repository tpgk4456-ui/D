# Task 26 — desktop basket loading

Root causes and fixes:

1. The basket slot, glow, hull cargo trigger and basket type filter already exist in `SceneBuilder.Shore.cs`. Oars have separate slots; the optional basket has no oar/rope prerequisite. Desktop loading did not query the hull/cargo area at all: it only checked distance to a matching socket and a 25-degree cone aimed at that socket. `ShoreSceneController` now also targets the whole hull/open cargo area within 3 m of its bounds, including a level gaze. Only the boat's registered hull colliders supply those bounds, so held props, raycast layers and other socket types cannot obscure or steal this target. The original direct socket/glow targeting remains available. The HUD and E action use the same query.
2. E previously cleared the held reference and enabled gravity at the current grip position, even if placement would fail or the grip was over water. `ShoreSocket.TryPlaceDesktop` commits an explicit load directly from the held state. Otherwise `ShoreItem.DropDesktop` finds a dry placement before releasing; failure keeps holding. `ShoreWalkArea.TryDropGround` clamps to the dry mesh and checks the prop's footprint with an inset from its edge. The prop falls 0.55 m under gravity, with horizontal motion/rotation constrained to prevent sliding or rolling into the lake. A subsequent desktop/XR pickup restores its original constraints.
3. Oars use the same loading and drop paths. Task 25's real-pickup prerequisite is preserved. The net keeps its authored move-aside/reveal interaction and now uses the same footprint/height check for its destination.
4. Recovery previously waited until y < -0.8 or 30 m from home. A loose item at the lake surface outside dry sand now also recovers immediately to a validated dry pose near its start, with velocities cleared and its pickup still available.

Changed source files under `Assets/_Project`:

- `Scripts/Shore/ShoreSceneController.cs`
- `Scripts/Shore/ShoreSocket.cs`
- `Scripts/Shore/ShoreItem.cs`
- `Scripts/Shore/ShoreWalkArea.cs`
- New `Tests/PlayMode/ShoreDesktopCargoTests.cs` and metadata.

Seven new PlayMode regressions keep `DesktopRig` enabled and inject real keyboard E/mouse events: basket loading aimed at hull centre from 2.5 m with an actually visible load prompt (also checks glow and level gaze); both oars followed by a basket; basket/oar waterline drops remaining dry for three physics seconds; basket recovery and subsequent quest completion; distance/look-away/disabled/filled-slot/dialogue gates; retaining a held basket when no safe ground can be found; net movement and hidden-oar reveal. The existing `DroppedBasketFallsSettlesOnSandWithinThreeSecondsAndStaysThere` test is unchanged.

Validation: Roslyn **0 errors / 0 warnings** for Runtime, Editor, EditMode tests, PlayMode tests and both release/development player runtime variants. **115 standalone NUnit cases passed, 0 failed**. Reproduction scripts, compiler output, before snapshots and scope audit are in `Temp/Task26SourceCheck/`. Unity scene/physics tests and rebuilt-player verification require the orchestrator; no Unity execution is claimed here. Run the normal `BuildAll.Run` workflow, both Unity suites (including `ShoreDesktopCargoTests`), then the development desktop build/playtest.

Task 25 work is retained. `XRProjectSetup.cs` is byte-identical to its entry snapshot, including `ConfigureDesktopPlayer` keeping `InitManagerOnStart = true`. `SceneBuilder.Shore.cs`, `ShoreCargoTrigger.cs` and existing shore tests are likewise unchanged. No edits to `_preview_copy` or `Builds/`.

Guidance consulted: `using-unity`, `fix-3d-physics-collisions` and its `raycast-checklist.md`, and `unity-testing`. Unity 6000.6 documentation: [Bounds.IntersectRay](https://docs.unity.com/en-us/engine/6000.6/script-reference/unityengine/bounds/intersectray), [Physics.SyncTransforms](https://docs.unity.com/en-us/engine/6000.6/script-reference/unityengine/physics/synctransforms), [collider interactions](https://docs.unity.com/en-us/engine/6000.6/manual/physics-section/physics-overview/collision-section/collider-interactions/collider-types-interaction).
