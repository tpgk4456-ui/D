# Task 26 — S0 yellow basket can't be loaded into the boat (desktop)

Unity project `vr_project/EyesOnTheLight`. User playtest of the Windows build (desktop mode, keyboard/mouse):
> "The yellow basket wouldn't load into the boat. When I press E to put it down it falls into the sea, and even pressing E while looking at the boat doesn't put it in."

Optional quest "Load a basket (0/1)" (`ShoreQuestState`, `ShoreItem`, `ShoreSocket`, `ShoreCargoTrigger`, `ShoreSceneController`, desktop E interaction / contextual prompts from task 19 `[E] 배에 싣기` / `[E] 내려놓기`; scene built by `Editor/SceneBuilder.Shore.cs`). PLAY_GUIDE says: while holding an item, look at the boat's glowing spot and press E to load; look elsewhere and E drops it on the sand.

## Find and fix (root cause for each)
1. Holding the basket and looking at the boat (the hull, the glowing spot, or anywhere reasonable on the boat) + E does not load it. Check: does the basket have a matching socket/slot type at all, is the cargo glow/socket for the basket present and reachable (distance/angle/raycast layer, collider size, socket occupied by an oar, socket type filter, quest lock/order, dialogue gate), does the look ray hit the held basket itself or the boat collider instead of the socket, is the `[E] 배에 싣기` prompt shown. Loading must work when the player looks at the boat generally within reach (generous target: whole boat hull/cargo area while within ~3 m), not only a tiny spot; show the load prompt whenever E would load.
2. Pressing E to drop sends the basket into the lake: dropping must place the item on dry sand in front of the player (clamp to walk area/dry sand, raycast to sand, never past the waterline; if the target is water, place it at the nearest dry-sand point or keep holding). Check also that a basket dropped near the waterline can't roll/slide into the water (physics settle; existing test DroppedBasketFallsSettlesOnSandWithinThreeSecondsAndStaysThere).
3. Same rules for the oars and the net if they share the code path.
4. If the basket ends up in the water anyway, respawn it at its start spot (or a dry spot) so the optional quest stays completable.

## Tests
- PlayMode tests (desktop rig, real input path like existing shore tests): hold basket → look at boat hull center from 2.5 m → E → basket loaded, quest 1/1, `[E] 배에 싣기` prompt visible before pressing; hold basket at the waterline facing the lake → E → basket ends on dry sand (y above sand, inside walk bounds) and stays 3 s; basket teleported into water → respawns on sand.
- Keep all existing tests passing. Roslyn 0/0. Unity can't run in your sandbox; orchestrator runs Unity and the built player. Don't edit `_preview_copy` or `Builds/`. Keep tasks 19–25 work. Short summary with root causes and files.
