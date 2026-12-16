using EyesOnTheLight.Boat;
using EyesOnTheLight.Ending;
using EyesOnTheLight.Obstacles;
using EyesOnTheLight.Shore;
using EyesOnTheLight.Story;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

namespace EyesOnTheLight.Flow
{
    /// <summary>One scene-owned desktop/XR action cue. Tutorials remain in HintCard.</summary>
    [DefaultExecutionOrder(300)]
    public sealed class InteractionPrompt : MonoBehaviour
    {
        [SerializeField] private Transform head;
        [field: SerializeField] public Canvas PromptCanvas { get; private set; }
        [SerializeField] private Text control, action;
        public string CurrentActionKey { get; private set; }
        public string CurrentControlKey { get; private set; }
        public bool IsShowing => PromptCanvas != null && PromptCanvas.gameObject.activeInHierarchy;
        private TitleMenu title;
        private StoryDirector story;
        private ShoreSceneController shore;
        private ShoreItem[] items;
        private BoatProgress progress;
        private StormEvents storm;
        private ArmSwingLocomotion walking;
        private WindUpGauge gauge;
        private SinkRescueController sink;
        private ResultPanel results;
        private Canvas[] storyCanvases;
        private readonly Vector3[] corners = new Vector3[4];
        public const float NearMissDuration = 0.75f;
        private float nearMissUntil;
        private readonly HeadsetPanelAnchor headsetAnchor = new HeadsetPanelAnchor();
        private int shownFrame = -10;

        public void Configure(Transform cameraHead)
        {
            head = cameraHead;
            if (PromptCanvas == null)
            {
                PromptCanvas = WorldSpaceUI.CreateCanvas("Interaction Prompt", transform, new Vector2(860, 104),
                    head != null ? head.GetComponent<Camera>() : null);
                PromptCanvas.transform.localScale = Vector3.one * 0.0016f;
                PromptCanvas.scaleFactor = PromptCanvas.GetComponent<CanvasScaler>().dynamicPixelsPerUnit;
                WarmPanel.Create(PromptCanvas.transform, "Gold Edge", Vector2.zero, new Vector2(860, 104), WarmPanel.Gold);
                WarmPanel.Create(PromptCanvas.transform, "Inset", Vector2.zero, new Vector2(856, 100), WarmPanel.Dark);
                WarmPanel.Create(PromptCanvas.transform, "Keycap", new Vector2(-316, 0), new Vector2(200, 80), WarmPanel.Gold);
                control = WorldSpaceUI.CreateText(PromptCanvas.transform, "Control", "", new Vector2(-316, 0), new Vector2(190, 76), 44);
                control.color = WarmPanel.Dark;
                action = WorldSpaceUI.CreateText(PromptCanvas.transform, "Action", "", new Vector2(106, 0), new Vector2(604, 84), 48);
            }
            Hide();
        }

        private void Start()
        {
            if (head == null && Camera.main != null) head = Camera.main.transform;
            Configure(head);
            title = FindAnyObjectByType<TitleMenu>();
            shore = FindAnyObjectByType<ShoreSceneController>();
            items = FindObjectsByType<ShoreItem>(FindObjectsInactive.Include);
            progress = FindAnyObjectByType<BoatProgress>();
            storm = FindAnyObjectByType<StormEvents>();
            walking = FindAnyObjectByType<ArmSwingLocomotion>();
            gauge = FindAnyObjectByType<WindUpGauge>();
            sink = FindAnyObjectByType<SinkRescueController>();
            results = FindAnyObjectByType<ResultPanel>();
        }

        private void OnEnable()
        {
            Localization.Changed += RefreshPresentation;
            ObstacleEvents.OnNearMiss += NearMiss;
        }
        private void OnDisable()
        {
            Localization.Changed -= RefreshPresentation;
            ObstacleEvents.OnNearMiss -= NearMiss;
            nearMissUntil = 0f;
            Hide();
        }
        private void NearMiss(ObstacleBase obstacle)
        {
            if (obstacle != null && obstacle.Context != null && obstacle.Context.head == head)
                nearMissUntil = Time.unscaledTime + NearMissDuration;
        }
        private void LateUpdate() => RefreshPresentation();

        public void RefreshPresentation()
        {
            Hide();
            if (head == null || (title != null && title.IsShowing)) return;
            if (story == null)
            {
                story = FindAnyObjectByType<StoryDirector>();
                if (story != null) storyCanvases = story.GetComponentsInChildren<Canvas>(true);
            }
            if (story != null && story.Dialogue.IsOpen) return;
            if (Time.unscaledTime < nearMissUntil && (gauge == null || !gauge.Paused))
            { Show("control_body", "prompt_close"); return; }
            bool desktop = DesktopMode.IsActive;
            if (shore != null) { ShorePrompt(desktop); return; }
            if (storm != null && storm.CanChooseLight)
            {
                var target = storm.LightTarget;
                if (target != null && (desktop ? Facing(target.position, 12f) : Hovered(target)))
                    Show(desktop ? "control_click" : "control_trigger", "prompt_choose_light");
                return;
            }
            if (progress != null && !progress.Model.Paused && !progress.Model.RowingStopped)
            {
                if (!progress.Model.HasReachedGoal && (storm == null || !storm.LightRevealed))
                {
                    Show(desktop ? "control_r" : "control_swing", desktop ? "prompt_row" : "prompt_swing_row");
                }
                return;
            }
            if (walking != null && walking.isActiveAndEnabled && !walking.Paused && gauge != null && !gauge.Paused
                && (sink == null || !sink.IsSinking))
            {
                foreach (var wall in FindObjectsByType<WaveWall>())
                    if ((wall.Phase == ObstaclePhase.Telegraph || wall.Phase == ObstaclePhase.Active) && !wall.IsResolved)
                    { Show(desktop ? "control_ctrl" : "control_body", "prompt_duck"); return; }
                foreach (var wave in FindObjectsByType<SideWave>())
                    if ((wave.Phase == ObstaclePhase.Telegraph || wave.Phase == ObstaclePhase.Active) && !wave.IsResolved)
                    {
                        bool fromLeft = wave.side == ObstacleSide.Left;
                        Show(desktop ? (fromLeft ? "control_e" : "control_q") : "control_body",
                            fromLeft ? "prompt_lean_right" : "prompt_lean_left");
                        return;
                    }
                foreach (var debris in FindObjectsByType<FlyingDebris>())
                    if (debris.Phase == ObstaclePhase.Active && !debris.IsResolved
                        && Vector3.Distance(head.position, debris.transform.position) < 1.6f && Facing(debris.transform.position, 45f))
                    { Show(desktop ? "control_click" : "control_hand", "prompt_deflect"); return; }
                // Looking at the light uses no button; keep that instruction in the HintCards.
                if (desktop && walking.allowKeyboardDebug && gauge.Spring > 0f)
                    Show("control_r", "prompt_walk");
            }
            if (results != null && results.PanelCanvas != null && results.PanelCanvas.gameObject.activeInHierarchy)
            {
                foreach (var button in results.PanelCanvas.GetComponentsInChildren<Button>())
                    if (button.IsInteractable() && (desktop ? AtScreenCentre(button) : HoveredButton(button)))
                    { Show(desktop ? "control_click" : "control_trigger", "prompt_select"); return; }
            }
        }

        private void ShorePrompt(bool desktop)
        {
            if (!shore.CanExplore) return;
            if (desktop)
            {
                switch (shore.DesktopPromptKey)
                {
                    case "desktop_pick_up": Show("control_e", "prompt_pick_up"); return;
                    case "desktop_put_down": Show("control_e", "prompt_put_down"); return;
                    case "desktop_place_boat": Show("control_e", "prompt_place_boat"); return;
                    case "desktop_pull_rope":
                        if (shore.State.OarsDone) Show("control_e", "prompt_pull_rope");
                        return;
                }
            }
            else
            {
                if (shore.knot != null && shore.knot.isActiveAndEnabled && shore.State.OarsDone && !shore.State.RopeDone
                    && (shore.knot.isHovered || shore.knot.IsHeld))
                { Show("control_grip", "prompt_pull_rope"); return; }
                foreach (var item in items)
                {
                    if (item == null || item.Locked || !item.isActiveAndEnabled) continue;
                    if (item.IsHeld)
                    {
                        foreach (var socket in shore.sockets)
                            if (socket != null && socket.Accepts(item) && socket.IsHovering(item))
                            { Show("control_release", "prompt_place_boat"); return; }
                        Show("control_release", "prompt_put_down"); return;
                    }
                    if (item.CanPickUp && item.isHovered) { Show("control_grip", "prompt_pick_up"); return; }
                }
            }
            if (!shore.CanBoard) return;
            var boat = shore.boat.GetComponentInChildren<ShoreBoat>();
            if (desktop)
            {
                foreach (var hit in Physics.RaycastAll(head.position, head.forward, 20f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                    if (hit.collider.GetComponentInParent<ShoreBoat>() != null)
                    { Show("control_click", "prompt_board"); return; }
            }
            else if (boat != null && boat.isHovered) Show("control_trigger", "prompt_board");
        }

        private bool Facing(Vector3 point, float angle) => Vector3.Angle(head.forward, point - head.position) < angle;
        private static bool Hovered(Transform target)
        {
            var interactable = target.GetComponent<XRBaseInteractable>();
            return interactable != null && interactable.isActiveAndEnabled && interactable.isHovered;
        }
        private bool AtScreenCentre(Button button) => RectTransformUtility.RectangleContainsScreenPoint(
            (RectTransform)button.transform, new Vector2(Screen.width * 0.5f, Screen.height * 0.5f), head.GetComponent<Camera>());
        private static bool HoveredButton(Button button)
        {
            foreach (var ray in FindObjectsByType<XRRayInteractor>())
                if (ray.TryGetCurrentUIRaycastResult(out var hit) && hit.gameObject != null
                    && hit.gameObject.GetComponentInParent<Button>() == button) return true;
            return false;
        }

        // Also used by localization/layout tests. Controls and actions have separate keycap/text regions.
        public void Show(string controlKey, string actionKey)
        {
            if (PromptCanvas == null || head == null) return;
            control.text = Localization.Text(controlKey);
            action.text = Localization.Text(actionKey);
            action.fontSize = 48;
            PromptCanvas.gameObject.SetActive(true);
            if (HeadsetUiMaterial.IsHeadset)
            {
                // Below barks and the rowing rings, following calmly like the story panels instead of being glued to the eyes.
                PromptCanvas.transform.localScale = Vector3.one * (0.0016f * 1.5f / 1.8f);
                headsetAnchor.Place(PromptCanvas.transform, head, 1.5f, -28f, Time.unscaledDeltaTime, Time.frameCount > shownFrame + 1);
                shownFrame = Time.frameCount;
                CurrentControlKey = controlKey;
                CurrentActionKey = actionKey;
                return;
            }
            for (int side = 0; side < 2; side++)
            {
                PromptCanvas.transform.SetPositionAndRotation(head.position + head.forward * 1.8f
                    + head.up * (side == 0 ? -0.22f : 0.22f), head.rotation);
                if (OverlapsStory()) continue;
                CurrentControlKey = controlKey;
                CurrentActionKey = actionKey;
                return;
            }
            Hide();
        }

        private bool OverlapsStory()
        {
            if (storyCanvases == null) return false;
            var camera = head.GetComponent<Camera>();
            if (camera == null) return false;
            Rect own = ViewportRect((RectTransform)PromptCanvas.transform, camera);
            foreach (var canvas in storyCanvases)
                if (canvas != null && canvas.gameObject.activeInHierarchy && canvas != PromptCanvas
                    && (canvas.name == "Dialogue" || canvas.name == "Hint Card" || canvas.name == "Bark")
                    && own.Overlaps(ViewportRect((RectTransform)canvas.transform, camera))) return true;
            return false;
        }
        private Rect ViewportRect(RectTransform rect, Camera camera)
        {
            rect.GetWorldCorners(corners);
            Vector2 min = Vector2.one * float.PositiveInfinity, max = Vector2.one * float.NegativeInfinity;
            foreach (var corner in corners)
            {
                Vector3 point = camera.WorldToViewportPoint(corner);
                if (point.z <= 0f) return Rect.zero;
                min = Vector2.Min(min, new Vector2(point.x, point.y));
                max = Vector2.Max(max, new Vector2(point.x, point.y));
            }
            return Rect.MinMaxRect(min.x - 0.01f, min.y - 0.01f, max.x + 0.01f, max.y + 0.01f);
        }
        private void Hide()
        {
            CurrentActionKey = CurrentControlKey = null;
            if (PromptCanvas != null) PromptCanvas.gameObject.SetActive(false);
        }
    }
}
