using System.Collections;
using EyesOnTheLight.Flow;
using EyesOnTheLight.Story;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Locomotion;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Teleportation;

namespace EyesOnTheLight.Shore
{
    /// <summary>Scene-owned orchestration; both desktop and XR use the same quest callbacks.</summary>
    public sealed class ShoreSceneController : MonoBehaviour
    {
        public Transform origin, head, leftWrist, boat, stake;
        public ShoreWalkArea walkArea;
        public ShoreItem firstOar, hiddenOar, net;
        public ShoreKnot knot;
        public ShoreSocket[] sockets;
        public LineRenderer bowLine;
        public ShoreMooringRope mooring;
        public Transform bow;
        public Light sun;
        public ShoreQuestState State { get; } = new ShoreQuestState();
        public StoryDirector Story { get; private set; }
        public bool HasBegun { get; private set; }
        public bool QuestsActive { get; private set; }
        public bool CanExplore => QuestsActive && !boarding && Story != null && !Story.Dialogue.IsOpen;
        public bool CanBoard => CanExplore && State.DepartureEnabled && departureDialogueDone && sunsetDone;
        public Vector3 DesktopGripPosition => head.position + head.forward * 0.95f - Vector3.up * 0.35f;
        public ShoreItem DesktopHeldItem { get; private set; }
        private bool departureStarted, departureDialogueDone, sunsetDone, boarding, netMoved, hiddenOarFound;
        private float exploreTime, movedDistance, infoTime = -1;
        private int moves;
        private Vector3 lastFeet;
        private LocomotionProvider[] providers;
        private bool[] providerEnabled;
        private Material skyInstance, originalSky, fadeMaterial;
        private Renderer fallbackSky;
        private Material originalFallbackSky;
        private GameObject fadeQuad;

        private void Start()
        {
            lastFeet = origin.position;
            providers = origin.GetComponentsInChildren<LocomotionProvider>(true);
            providerEnabled = new bool[providers.Length];
            for (int i = 0; i < providers.Length; i++) providerEnabled[i] = providers[i].enabled;
            SetLocomotion(false);
            if (Application.isPlaying && !DesktopMode.IsActive && DesktopMode.HeadsetAvailable())
            {
                var walking = GetComponent<ShoreSwingWalk>();
                if (walking == null) walking = gameObject.AddComponent<ShoreSwingWalk>();
                walking.shore = this;
            }
        }

        public bool BeginPreparation()
        {
            if (HasBegun) return false;
            HasBegun = true;
            ShoreRunProgress.BeginRun();
            Story = StoryDirector.Instance;
            // Load and configure before playing; StoryDirector.Start may not have run yet.
            Story.LoadScene("S0", head, leftWrist);
            PrepareQuestLog();
            Story.PlaySequence(new[] { "S0_01", "S0_02", "S0_03", "S0_04", "S0_05", "S0_06" }, ActivateQuests);
            return true;
        }

        private void ActivateQuests()
        {
            QuestsActive = true;
            lastFeet = origin.position;
            Story.Hints.ShowOnce("T0-1");
        }

        private void PrepareQuestLog()
        {
            var quests = Story.Quests.Model;
            quests.Add("Q1", "quest_oars", 2);
            quests.Add("Q2", "quest_rope", 3, locked: true);
            quests.Add("Q3", "quest_basket", optional: true);
        }

        public bool DebugCompleteObjective()
        {
            if (!DebugSceneControls.Available || boarding) return false;
            if (!HasBegun) FindAnyObjectByType<TitleMenu>()?.Begin();
            if (Story == null) return false;
            Story.Dialogue.Skip();
            if (!CanExplore) return false;
            LoadItem(firstOar);
            LoadItem(hiddenOar);
            for (int i = 0; i < 3; i++)
            {
                State.ReleaseKnot();
                PullKnot(ShoreQuestState.PullDistance);
            }
            return State.DepartureEnabled;
        }

        private void Update()
        {
            SetLocomotion(CanExplore && !DesktopMode.IsActive);
            if (!CanExplore) { lastFeet = origin.position; return; }
            exploreTime += Time.deltaTime;
            if (!hiddenOarFound && exploreTime >= 60f) Story.BarkOnce("S0_12");
            if (firstOar != null && !firstOar.Locked && Near(firstOar.transform, 2.8f)) Story.Hints.ShowOnce("T0-2");
            bool holdingOar = DesktopHeldItem != null && DesktopHeldItem.kind == ShoreItemKind.Oar;
            if (!holdingOar)
                foreach (var item in new[] { firstOar, hiddenOar })
                    holdingOar |= item != null && item.IsHeld;
            if (holdingOar && Near(bow, 4.5f)) Story.Hints.ShowOnce("T0-3");
            if (State.OarsDone && !State.RopeDone && Near(stake, 3f)) Story.Hints.ShowOnce("T0-4");
            Vector3 moved = origin.position - lastFeet;
            moved.y = 0;
            // VR counts actual teleport events, including short hops. Desktop counts metre-long trips.
            if (DesktopMode.IsActive)
            {
                movedDistance += moved.magnitude;
                if (movedDistance >= 1f) { moves++; movedDistance = 0; }
            }
            lastFeet = origin.position;
            if (moves >= 2) Story.CompleteHint("T0-1");
            if (CanBoard) Story.Hints.ShowOnce("T0-5");
            if (infoTime >= 0)
            {
                // Count only time actually visible; a queued info card must remain readable.
                if (Story.Hints.CurrentId == "INFO-galilee") infoTime += Time.deltaTime;
                if (infoTime >= 9f) { Story.CompleteHint("INFO-galilee"); infoTime = -1; }
            }
        }

        public void RecordSwingWalk(float distance)
        {
            if (!CanExplore) return;
            movedDistance += distance;
            while (movedDistance >= 1f) { moves++; movedDistance -= 1f; }
        }

        public void Teleported(TeleportingEventArgs args) { if (CanExplore) moves++; }

        private void LateUpdate()
        {
            if (walkArea != null && origin != null && head != null) walkArea.Constrain(origin, head);
            if (CanExplore && DesktopHeldItem != null && !DesktopHeldItem.Locked)
            {
                Vector3 forward = Vector3.ProjectOnPlane(head.forward, Vector3.up);
                DesktopHeldItem.transform.SetPositionAndRotation(DesktopGripPosition,
                    Quaternion.LookRotation(forward.sqrMagnitude > 0.001f ? forward : Vector3.forward));
            }
        }

        private bool Near(Transform target, float radius)
        {
            if (target == null || head == null) return false;
            Vector3 delta = target.position - head.position;
            delta.y = 0;
            return delta.sqrMagnitude <= radius * radius;
        }

        private void SetLocomotion(bool active)
        {
            if (providers == null) return;
            for (int i = 0; i < providers.Length; i++)
                if (providers[i] != null)
                {
                    bool swingOwnsWalking = Application.isPlaying && !DesktopMode.IsActive && DesktopMode.HeadsetAvailable()
                        && providers[i] is UnityEngine.XR.Interaction.Toolkit.Locomotion.Movement.ContinuousMoveProvider;
                    providers[i].enabled = active && providerEnabled[i] && !swingOwnsWalking;
                }
        }

        public void WalkDesktop(Vector2 input, float dt)
        {
            if (!CanExplore || walkArea == null || input.sqrMagnitude == 0) return;
            Vector3 forward = Vector3.ProjectOnPlane(head.forward, Vector3.up).normalized;
            Vector3 delta = (forward * input.y + Vector3.Cross(Vector3.up, forward) * input.x) * (2.2f * dt);
            walkArea.Walk(origin, head, delta);
        }

        public void ItemPickedUp(ShoreItem item)
        {
            if (!CanExplore) return;
            if (item.kind == ShoreItemKind.Net)
            {
                if (!netMoved) StartCoroutine(MoveNet());
                return;
            }
            if (item.kind == ShoreItemKind.Basket) Story.BarkOnce("S0_18");
            else
            {
                if (item == hiddenOar) hiddenOarFound = true;
                Story.BarkOnce("S0_10");
                Story.CompleteHint("T0-2");
            }
        }

        private IEnumerator MoveNet()
        {
            netMoved = true;
            // Defer removal of an XR selection until after its event is dispatched.
            yield return null;
            Vector3 start = net.transform.position;
            if (!net.TrySandPose(start + new Vector3(-1.7f, 0, -0.3f), 0.03f, out var target)) target = start;
            net.LockAt(net.transform.parent);
            float elapsed = 0;
            while (elapsed < 0.65f)
            {
                elapsed += Time.deltaTime;
                net.transform.position = Vector3.Lerp(start, target, Mathf.SmoothStep(0, 1, elapsed / 0.65f));
                yield return null;
            }
            net.transform.position = target;
            hiddenOar.gameObject.SetActive(true);
        }

        public bool LoadItem(ShoreItem item)
        {
            if (!CanExplore) return false;
            if (item.kind == ShoreItemKind.Basket)
            {
                if (!State.LoadBasket()) return false;
                Story.Quests.Model.Complete("Q3");
                ShoreRunProgress.RecordBasket();
                return true;
            }
            if (item.kind != ShoreItemKind.Oar || !State.LoadOar(item.oarId)) return false;
            Story.Quests.Model.SetProgress("Q1", State.OarsLoaded);
            Story.CompleteHint("T0-3");
            if (State.OarsLoaded == 1 && item.oarId == 0) Story.BarkOnce("S0_11");
            if (State.OarsDone)
            {
                Story.BarkOnce("S0_13");
                Story.BarkOnce("S0_15");
                Story.Quests.Model.Activate("Q2");
            }
            return true;
        }

        public bool BeginKnotPull()
        {
            if (!CanExplore || State.RopeDone) return false;
            if (State.OarsDone) return true;
            if (!Story.Barks.State.HasSeen("S0_14")) Story.BarkOnce("S0_14");
            else Story.Bark("S0_14");
            return false;
        }

        public bool PullKnot(float distance)
        {
            if (!CanExplore || !State.PullKnot(distance)) return false;
            mooring?.JoltToward(head.position);
            GameAudio.Play("knot_pull", knot.transform.position);
            Story.Quests.Model.SetProgress("Q2", State.KnotPulls);
            if (State.KnotPulls == 1) Story.BarkOnce("S0_16");
            if (!State.RopeDone) return true;
            Story.BarkOnce("S0_17");
            Story.CompleteHint("T0-4");
            bowLine.enabled = false;
            if (!departureStarted)
            {
                departureStarted = true;
                StartCoroutine(Sunset());
                Story.PlaySequence(new[] { "S0_20", "S0_21", "S0_22" }, () => departureDialogueDone = true);
            }
            return true;
        }

        public void ShowGalileeCard() { Story.Hints.ShowOnce("INFO-galilee"); infoTime = 0; }

        // The HUD and E action share these queries, so a prompt always describes the next press.
        public string DesktopPromptKey
        {
            get
            {
                if (!DesktopMode.IsActive || !CanExplore) return null;
                if (knot != null && knot.DesktopHeld) return "desktop_put_down";
                if (DesktopHeldItem != null)
                    return FindDesktopSocket(DesktopHeldItem) != null ? "desktop_place_boat" : "desktop_put_down";
                FindDesktopTarget(out var item, out var foundKnot);
                if (foundKnot != null) return "desktop_pull_rope";
                return item != null ? "desktop_pick_up" : null;
            }
        }

        private ShoreSocket FindDesktopSocket(ShoreItem item)
        {
            if (sockets == null || item == null || item.isSelected) return null;
            bool lookingAtHull = LookingAtDesktopHull();
            foreach (var socket in sockets)
            {
                if (socket == null || !socket.Accepts(item)) continue;
                // Reach is measured to the hull, not the basket slot at the far end of it.
                // Query only boat geometry, so the held prop cannot occlude the load target.
                if (lookingAtHull) return socket;
                if (!Near(socket.transform, 3.5f)) continue;
                Vector3 direction = socket.transform.position - head.position;
                if (Vector3.Angle(head.forward, direction) <= 25f) return socket;
            }
            return null;
        }

        private bool LookingAtDesktopHull()
        {
            var hull = boat != null ? boat.GetComponent<ShoreBoat>() : null;
            if (hull == null || head == null) return false;
            bool found = false;
            Bounds bounds = default;
            foreach (var collider in hull.colliders)
            {
                if (collider == null || !collider.enabled || !collider.gameObject.activeInHierarchy) continue;
                if (!found) { bounds = collider.bounds; found = true; }
                else bounds.Encapsulate(collider.bounds);
            }
            if (!found) return false;
            Vector3 nearest = bounds.ClosestPoint(head.position) - head.position;
            nearest.y = 0;
            if (nearest.sqrMagnitude > 3f * 3f) return false;
            // Ray-test the real hull colliders: an expanded AABB contains the player's head when
            // standing beside the boat, which made every gaze direction count as "at the hull".
            // Extra rays pitched slightly down accept a level gaze over the gunwale / open cargo area.
            const float reach = 4.5f;
            for (int i = 0; i < DesktopHullGazePitches.Length; i++)
            {
                Vector3 direction = Quaternion.AngleAxis(DesktopHullGazePitches[i], head.right) * head.forward;
                var ray = new Ray(head.position, direction);
                foreach (var collider in hull.colliders)
                {
                    if (collider == null || !collider.enabled || !collider.gameObject.activeInHierarchy) continue;
                    if (collider.Raycast(ray, out _, reach)) return true;
                }
            }
            return false;
        }

        private static readonly float[] DesktopHullGazePitches = { 0f, 8f, 16f, 24f };

        public void ToggleDesktopGrab()
        {
            if (!CanExplore) return;
            if (knot != null && knot.DesktopHeld) { knot.EndDesktopPull(); return; }
            if (DesktopHeldItem != null)
            {
                var item = DesktopHeldItem;
                var socket = FindDesktopSocket(item);
                if (socket != null)
                {
                    if (socket.TryPlaceDesktop(item)) DesktopHeldItem = null;
                }
                else if (item.DropDesktop()) DesktopHeldItem = null;
                return;
            }
            FindDesktopTarget(out var target, out var foundKnot);
            if (foundKnot != null) { foundKnot.BeginDesktopPull(); return; }
            if (target != null && target.PickUpDesktop()) DesktopHeldItem = target;
        }

        private void FindDesktopTarget(out ShoreItem target, out ShoreKnot foundKnot)
        {
            target = null;
            foundKnot = null;
            Ray ray = new Ray(head.position, head.forward);
            var hits = Physics.SphereCastAll(ray, 0.15f, 3f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));
            foreach (var hit in hits)
            {
                if (hit.collider.transform.IsChildOf(origin)) continue;
                var rope = hit.collider.GetComponentInParent<ShoreKnot>();
                if (rope != null && rope.shore == this && rope.isActiveAndEnabled && !rope.IsHeld && !State.RopeDone)
                { foundKnot = rope; return; }
                var item = hit.collider.GetComponentInParent<ShoreItem>();
                if (item != null && item.shore == this && item.CanPickUp) { target = item; return; }
            }
            // Ground props remain reachable with a level gaze. Rank floor-plane view angle first,
            // then distance, so a nearer off-centre basket does not steal the intended oar.
            Vector3 forward = Vector3.ProjectOnPlane(head.forward, Vector3.up).normalized;
            if (forward.sqrMagnitude < 0.001f) forward = Vector3.ProjectOnPlane(origin.forward, Vector3.up).normalized;
            float bestAngle = 40f, bestDistance = float.PositiveInfinity;
            foreach (var item in FindObjectsByType<ShoreItem>())
            {
                if (item.shore != this || !item.CanPickUp) continue;
                Vector3 delta = Vector3.ProjectOnPlane(item.transform.position - head.position, Vector3.up);
                float distance = delta.sqrMagnitude;
                if (distance > 2.5f * 2.5f) continue;
                float angle = Vector3.Angle(forward, delta);
                if (angle > 40f || angle > bestAngle + 0.001f ||
                    (Mathf.Abs(angle - bestAngle) <= 0.001f && distance >= bestDistance)) continue;
                target = item;
                bestAngle = angle;
                bestDistance = distance;
            }
        }

        public bool SelectBoat(Ray ray)
        {
            foreach (var hit in Physics.RaycastAll(ray, 20f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                if (hit.collider.GetComponentInParent<ShoreBoat>() != null) { BoardBoat(); return true; }
            return false;
        }

        public bool BoardBoat()
        {
            if (!CanBoard) return false;
            boarding = true;
            Story.CompleteHint("T0-5");
            Story.PlaySequence(new[] { "S0_23" });
            StartCoroutine(Depart());
            return true;
        }

        private IEnumerator Sunset()
        {
            Color lightStart = sun.color, ambient = RenderSettings.ambientLight;
            Quaternion angle = sun.transform.rotation;
            originalSky = RenderSettings.skybox;
            if (originalSky != null)
            {
                skyInstance = new Material(originalSky);
                RenderSettings.skybox = skyInstance;
            }
            else
            {
                foreach (var renderer in FindObjectsByType<Renderer>())
                    if (renderer.name.StartsWith("360 Sky")) { fallbackSky = renderer; break; }
                if (fallbackSky != null)
                {
                    originalFallbackSky = fallbackSky.sharedMaterial;
                    skyInstance = new Material(originalFallbackSky);
                    fallbackSky.sharedMaterial = skyInstance;
                }
            }
            float duration = DebugSceneControls.FastTransitions ? 0.01f : 4f;
            for (float t = 0; t < duration; t += Time.unscaledDeltaTime)
            {
                float blend = Mathf.SmoothStep(0, 1, t / duration);
                sun.color = Color.Lerp(lightStart, new Color(1f, 0.64f, 0.36f), blend);
                sun.transform.rotation = Quaternion.Slerp(angle, Quaternion.Euler(12f, -35f, 0), blend);
                RenderSettings.ambientLight = Color.Lerp(ambient, new Color(0.57f, 0.40f, 0.37f), blend);
                if (skyInstance != null)
                {
                    if (originalSky != null) skyInstance.SetColor("_Tint", Color.Lerp(Color.white * 0.5f, new Color(0.62f, 0.34f, 0.24f), blend));
                    else skyInstance.SetColor("_BaseColor", Color.Lerp(Color.white, new Color(1f, 0.65f, 0.48f), blend));
                }
                yield return null;
            }
            sunsetDone = true;
        }

        private IEnumerator Depart()
        {
            fadeMaterial = RuntimeMaterials.Fade("S0 Departure Fade", 2990);
            if (fadeMaterial != null)
            {
                fadeQuad = GameObject.CreatePrimitive(PrimitiveType.Quad);
                fadeQuad.name = "S0 Sunset Departure Fade";
                var collider = fadeQuad.GetComponent<Collider>();
                collider.enabled = false;
                Destroy(collider);
                fadeQuad.transform.SetParent(head, false);
                fadeQuad.transform.localPosition = Vector3.forward * (head.GetComponent<Camera>().nearClipPlane + 0.01f);
                fadeQuad.transform.localScale = Vector3.one * 4f;
                fadeQuad.GetComponent<Renderer>().sharedMaterial = fadeMaterial;
            }
            // Draw before the shared world-space dialogue, so S0_23 stays legible over the fade.
            float duration = Mathf.Max(6f, Story.Database.GetLine("S0_23").Text.Length / 30f + 2.5f);
            if (DebugSceneControls.FastTransitions) duration = 0.02f;
            for (float t = 0; t < duration; t += Time.unscaledDeltaTime)
            {
                if (fadeMaterial != null)
                    fadeMaterial.SetColor("_BaseColor", new Color(0.86f, 0.53f, 0.32f, Mathf.Clamp01(t / 3f)));
                yield return null;
            }
            Story.Dialogue.Skip();
            SceneFlow.EnsureInstance().GoTo(SceneNames.S1_Boat);
        }

        private void OnDestroy()
        {
            if (RenderSettings.skybox == skyInstance && skyInstance != null) RenderSettings.skybox = originalSky;
            if (fallbackSky != null && originalFallbackSky != null) fallbackSky.sharedMaterial = originalFallbackSky;
            if (skyInstance != null) Destroy(skyInstance);
            if (fadeQuad != null) Destroy(fadeQuad);
            if (fadeMaterial != null) Destroy(fadeMaterial);
        }
    }
}
