Updated [ShoreRopePlayTests.cs](C:/Users/USER/orchestra-test/vr_project/EyesOnTheLight/Assets/_Project/Tests/PlayMode/ShoreRopePlayTests.cs:73).

- **Desktop failure:** setup socketed an unpicked oar; the socket correctly rejected it.
- **XR failure:** same shared setup defect.

Setup now uses `PickUpDesktop()` and `TryPlaceDesktop()`. Added input-delivery checks; rope assertions remain intact.

Validation: **Roslyn 0 errors / 0 warnings** across six targets; **117 standalone tests passed**. Unity PlayMode rerun remains with the orchestrator.