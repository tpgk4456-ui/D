using EyesOnTheLight.Flow;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using XRRayInteractor = UnityEngine.XR.Interaction.Toolkit.Interactors.XRRayInteractor;

namespace EyesOnTheLight.Boat
{
    public sealed class StormEvents : MonoBehaviour
    {
        public BoatProgress boatProgress;
        public Transform boat;
        public Subtitle subtitle;
        public SceneFlow flow;
        public WeatherController weather;
        public float timeout = 120f;
        public float invitationDuration = 1f;
        public bool LightRevealed { get; private set; }
        public bool CanChooseLight { get; private set; }
        public bool Paused { get; set; }
        public bool RevealPaused { get; set; }
        public bool StoryControlled { get; set; }
        public event System.Action OnLightRevealed;
        public event System.Action OnLightArrived;
        public event System.Action OnLightChosen;
        public event System.Action<float> OnWaitingForSelection;
        public float Elapsed => elapsed;
        public Transform LightTarget => lightInteractable != null ? lightInteractable.transform : null;
        [SerializeField] private XRSimpleInteractable lightInteractable;
        private Material ownedMaterial;
        private GameObject ownedLight;
        private Vector3 horizon;
        private Vector3 destination;
        private Vector3 revealOrigin;
        private float elapsed;
        public LightRevealModel Reveal { get; private set; } = new LightRevealModel();
        private BoatLightReveal revealVisual;
        private bool arrivalNotified;
        private float invitationRemaining;
        private bool chosen;
        private bool transitioned;
        private bool initialized;
        private bool invitationReady;
        private bool approached;

        public void Init(BoatProgress progress, Transform boatTransform, Subtitle subtitles = null,
            SceneFlow sceneFlow = null, XRSimpleInteractable light = null, WeatherController weatherController = null)
        {
            Unsubscribe();
            boatProgress = progress;
            boat = boatTransform;
            subtitle = subtitles;
            flow = sceneFlow;
            weather = weatherController;
            if (lightInteractable != null) lightInteractable.enabled = false;
            if (ownedLight != null) ObstacleCleanup();
            lightInteractable = light;
            if (lightInteractable == null)
            {
                ownedLight = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                ownedLight.name = "Approaching Light";
                ownedLight.transform.SetParent(transform, false);
                ownedLight.transform.localScale = new Vector3(1.5f, 3f, 1.5f);
                ownedMaterial = RuntimeMaterials.Fade("Approaching Light", 3000);
                if (ownedMaterial != null)
                {
                    ownedMaterial.SetColor("_BaseColor", new Color(4f, 3.6f, 2f, 1f));
                    ownedLight.GetComponent<Renderer>().sharedMaterial = ownedMaterial;
                }
                lightInteractable = ownedLight.AddComponent<XRSimpleInteractable>();
            }
            Collider collider = lightInteractable.GetComponent<Collider>();
            if (collider == null) collider = lightInteractable.gameObject.AddComponent<SphereCollider>();
            lightInteractable.colliders.Clear();
            lightInteractable.colliders.Add(collider);
            lightInteractable.enabled = false;
            lightInteractable.gameObject.SetActive(false);
            lightInteractable.selectEntered.AddListener(OnSelected);
            lightInteractable.activated.AddListener(OnActivated);
            elapsed = invitationRemaining = 0f;
            Reveal = new LightRevealModel();
            revealVisual = lightInteractable.GetComponent<BoatLightReveal>();
            revealVisual?.Apply(0f, 0f);
            arrivalNotified = false;
            LightRevealed = CanChooseLight = chosen = transitioned = false;
            invitationReady = approached = false;
            RevealPaused = false;
            initialized = true;
        }

        private void Start()
        {
            if (!initialized) Init(boatProgress, boat != null ? boat : transform, subtitle, flow, lightInteractable, weather);
            if (flow == null) flow = SceneFlow.EnsureInstance();
            if (weather != null) weather.SetStorm();
        }

        private void Update()
        {
            Step(Time.deltaTime);
            if (DesktopMode.IsActive && Keyboard.current != null && Keyboard.current.lKey.wasPressedThisFrame)
                ChooseLight();
        }

        public void Step(float dt)
        {
            if (!initialized || dt < 0f || float.IsNaN(dt) || float.IsInfinity(dt) || transitioned) return;
            if (chosen)
            {
                if (StoryControlled) return; // S1_37 owns the transition callback.
                invitationRemaining -= dt;
                if (invitationRemaining <= 0f)
                {
                    transitioned = true;
                    (flow != null ? flow : SceneFlow.EnsureInstance()).GoTo(SceneNames.S2_WalkOnWater);
                }
                return;
            }
            if (!LightRevealed && Paused) return;
            if (!LightRevealed) elapsed += dt;
            if (!LightRevealed && ((boatProgress != null && boatProgress.Model.HasReachedGoal) || elapsed >= timeout))
            { RevealLight(); return; }
            if (CanChooseLight) { ApplyRevealPosition(); OnWaitingForSelection?.Invoke(dt); return; }
            if (!LightRevealed) return;
            // Reveal itself pauses gameplay, so only an actual dialogue can freeze this visual clock.
            Reveal.Tick(dt, RevealPaused);
            ApplyRevealPosition();
            revealVisual?.Apply(Reveal.Brightness, Reveal.FigureOpacity);
            if (ownedMaterial != null) ownedMaterial.SetColor("_BaseColor", new Color(1.8f, 1.8f, 1.8f, Reveal.Brightness));
            if (Reveal.Arrived)
            {
                approached = true;
                if (!arrivalNotified) { arrivalNotified = true; OnLightArrived?.Invoke(); }
                EnableSelectionIfReady();
            }
        }

        private void ApplyRevealPosition()
        {
            // Preserve 60 m even if a long reveal frame precedes the final coast update.
            boatProgress?.GetComponent<BoatTravel>()?.Apply();
            Vector3 currentOrigin = boat != null ? boat.position : transform.position;
            Vector3 drift = currentOrigin - revealOrigin;
            horizon += drift; destination += drift; revealOrigin = currentOrigin;
            lightInteractable.transform.position = Vector3.Lerp(horizon, destination, Reveal.Approach);
        }

        public void AllowLightSelection()
        {
            if (!LightRevealed || chosen) return;
            invitationReady = true;
            // A skipped dialogue may unlock selection, but can never teleport a distant light.
            EnableSelectionIfReady();
        }

        private void EnableSelectionIfReady()
        {
            if (!approached || (StoryControlled && !invitationReady) || chosen) return;
            CanChooseLight = true;
            lightInteractable.enabled = true;
        }

        private void RevealLight()
        {
            LightRevealed = true;
            boatProgress?.Model.BeginCoast();
            // Reveal may run before LateUpdate; anchor it to this frame's actual travelled position.
            boatProgress?.GetComponent<BoatTravel>()?.Apply();
            Vector3 origin = boat != null ? boat.position : transform.position;
            revealOrigin = origin;
            Vector3 forward = Vector3.ProjectOnPlane(boat != null ? boat.forward : transform.forward, Vector3.up).normalized;
            if (forward.sqrMagnitude < 0.001f) forward = Vector3.forward;
            forward = Quaternion.AngleAxis(LightRevealModel.BearingDegrees, Vector3.up) * forward;
            horizon = origin + Vector3.up * 1.7f + forward * LightRevealModel.StartDistance;
            destination = origin + Vector3.up * 1.7f + forward * LightRevealModel.StopDistance;
            lightInteractable.transform.position = horizon;
            revealVisual?.Apply(0f, 0f);
            if (ownedMaterial != null) ownedMaterial.SetColor("_BaseColor", new Color(1.8f, 1.8f, 1.8f, 0f));
            lightInteractable.gameObject.SetActive(true);
            OnLightRevealed?.Invoke();
        }

        public bool ChooseLight()
        {
            if (!CanChooseLight || chosen) return false;
            chosen = true;
            CanChooseLight = false;
            invitationRemaining = Mathf.Max(0f, invitationDuration);
            lightInteractable.enabled = false;
            OnLightChosen?.Invoke();
            return true;
        }

        private bool IsRayHovering(XRRayInteractor ray) => ray != null && lightInteractable != null
            && ray.interactablesHovered.Contains(lightInteractable);
        private void OnSelected(SelectEnterEventArgs args)
        { if (IsRayHovering(args.interactorObject as XRRayInteractor)) ChooseLight(); }
        private void OnActivated(ActivateEventArgs args)
        { if (IsRayHovering(args.interactorObject as XRRayInteractor)) ChooseLight(); }

        private void Unsubscribe()
        {
            if (lightInteractable == null) return;
            lightInteractable.selectEntered.RemoveListener(OnSelected);
            lightInteractable.activated.RemoveListener(OnActivated);
        }

        private void ObstacleCleanup()
        {
            Obstacles.ObstacleBase.DestroyOwned(ownedLight);
            Obstacles.ObstacleBase.DestroyOwned(ownedMaterial);
            ownedLight = null;
            ownedMaterial = null;
        }
        private void OnDestroy() { Unsubscribe(); ObstacleCleanup(); }
    }
}
