# Task 08a - S2: run faster, hazards you can see and dodge

Read `.orchestra/task-08-common.md` first. You own: `Scripts/Obstacles/*`, `Scripts/Core/ArmSwing*`, `Scripts/Flow/WalkOnWaterDirector.cs`,
`Scripts/Flow/WalkingStoryController.cs`, `Generated/Stages/*`, their tests, `Editor/Migration08a.cs`, and any new shader for
the ground markers. (Wave mesh/material look is 08c: keep `ObstacleArt` fields and `DressWave` working with whatever mesh/material it has.)

## User feedback
"Running is still far too slow. Obstacles come while running but I just can't see them. Show warnings as text too. Waves and
lightning are too fast to avoid, so I just get hit. The wave passes sideways: show its path on the sea as white parallel
lines. Lightning: mark its area like Xerath's W in League of Legends, but white. Remove the wooden planks."

## Causes found
- S2's saved `walkScale` is 0.8, so desktop running is 1.2 m/s.
- Lightning (and SideWave) are anchored in rig-local space, so the hazard travels with the runner and running can never escape it.
- Warnings last 1.2-1.5 s, the side wave crosses in 0.5 s, and it starts outside the view.

## Required behaviour
1. Speed: holding R on desktop = 4.2 m/s. VR arm swing uses the same tuning, clamped to max 4.5 m/s, with short smooth
   acceleration/deceleration (about 0.25 s). Look-away/gauge/sinking rules stay the same.
2. Hazards are fixed in WORLD space once the warning starts, ahead of the player, in view when facing the light:
   - SideWave: a lane across the route (about 4 m wide, at least 24 m long) centred where the player will be, using current forward
     speed, never so close that a standing player cannot leave it. TWO white parallel lines on the sea mark the lane edges for
     the whole warning and sweep, with subtle chevrons/flow showing the direction of travel. Warning 2.5 s, then the wave
     visibly travels from one side to the other in about 1.8 s. Dodge = body outside the lane when the wave crosses
     (stop before it, or run past it), OR the existing lean. Judge by swept geometry, forgiving (DamageScale 0.8).
   - Lightning: circle of radius about 2.2 m, world-fixed, predicted the same way; a standing player gets it under their feet and can
     run out. White ground effect: crisp outer ring, a smaller inner ring, soft fill that grows from centre to edge and reaches
     the edge exactly at the strike, slow rotating tick marks, short bright flash at the strike. Warning 2.5 s. Dodge = outside the circle.
   - WaveWall (duck): warning 2.5 s, slower approach, visible from the start, marked by one white line across where it will pass.
   Markers must follow the moving sea surface (sample `StormSea.SampleHeight` or match its vertex displacement) so waves never hide
   or cut them, be bright in the dark storm, unlit white, one draw each, XR safe, and included in player builds
   (add shaders to XRProjectSetup's always-included list only through your migration or a serialized material reference).
3. Route gating (`ObstacleSpawner.StepProgress`): must no longer glue the player in place during a required hazard. Let them
   stop before it or run past it; only prevent running more than about 4 m beyond its far edge until it resolves. No hazard starts
   while sinking/being rescued or with less than 0.8 s since the previous one ended. Raise `MaximumTelegraph` as needed.
4. Warning text: for every hazard show one large line (and a shrinking time bar) in front of the player, below the faith gauge, never
   overlapping gauge, hint card or subtitles, readable in VR (comfortable size at about 2 m, lazily follows heading, not glued to the head).
   Korean / English, with a left/right arrow where useful, for example:
   "왼쪽에서 파도! 흰 선 밖으로 피하세요", "번개! 흰 원 밖으로 달리세요", "큰 파도! 몸을 숙이세요 (Ctrl)" (the key only in desktop mode),
   "앞에 통이 있어요! 옆으로 피하세요" - match what really dodges it. White text with a dark outline. Keep the edge arrow.
5. Remove planks: no FlyingDebris in the stages, the plank/mast-fragment art no longer appears in S2 (floating debris = barrel only, easy
   to see), and decorative floating planks are removed from S2 (migration). Keep the FlyingDebris class. `RequiredEncountersComplete`
   must be based on the types actually scheduled as required. Update lesson/hint/quest text that tells the player to hit planks.
6. Re-author the five stages for the new speed over the same 110 m: Practice 0-0.08 (1 barrel), DebrisField 0.08-0.20 (2 barrels),
   Storm 0.20-0.75 (wave L, lightning, wave R, lightning), WaveWall 0.75-0.92 (1 wall), Arrival 0.92-1. Trigger by progress, not by clock, so a fast or slow
   player meets each one once, about 13-15 m apart. Update `DefaultStageFactory` and saved assets to the same data.

## Tests to add
Speed 4.2 m/s; hazards stay world-fixed while the rig moves; a runner at 4.2 m/s who keeps running, one who stops, and one who stood still then
runs after a 0.7 s reaction can each avoid lightning and side wave in at least one natural way; standing still in the marked area IS hit; text shown for
each type in both languages; no FlyingDebris scheduled; the whole walk completes.
