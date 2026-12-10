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
        public float timeout = 90f;
        public float horizonDistance = 60f;
        public float approachDistance = 12f;
        public float approachDuration = 3f;
        public float invitationDuration = 1f;
        public bool allowKeyboardDebug = true;
        public bool LightRevealed { get; private set; }
        public bool CanChooseLight { get; private set; }
        public bool Paused { get; set; }
        public bool StoryControlled { get; set; }
        public event System.Action OnLightRevealed;
        public event System.Action OnLightChosen;
        public event System.Action<float> OnWaitingForSelection;
        public float Elapsed => elapsed;
        public Transform LightTarget => lightInteractable != null ? lightInteractable.transform : null;
        [SerializeField] private XRSimpleInteractable lightInteractable;
        private Material ownedMaterial;
        private GameObject ownedLight;
        private Vector3 horizon;
        private Vector3 destination;
        private float elapsed;
        private float approachElapsed;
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
                Shader shader = Shader.Find("Universal Render Pipeline/Unlit");
                if (shader != null)
                {
                    ownedMaterial = new Material(shader);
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
            elapsed = approachElapsed = invitationRemaining = 0f;
            LightRevealed = CanChooseLight = chosen = transitioned = false;
            invitationReady = approached = false;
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
            if (allowKeyboardDebug && Keyboard.current != null && Keyboard.current.lKey.wasPressedThisFrame)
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
            if (CanChooseLight) { OnWaitingForSelection?.Invoke(dt); return; }
            if (!LightRevealed) return;
            approachElapsed += dt;
            float t = approachDuration <= 0f ? 1f : Mathf.Clamp01(approachElapsed / approachDuration);
            lightInteractable.transform.position = Vector3.Lerp(horizon, destination, Mathf.SmoothStep(0f, 1f, t));
            if (t >= 1f)
            {
                approached = true;
                EnableSelectionIfReady();
            }
        }

        public void AllowLightSelection()
        {
            if (!LightRevealed || chosen) return;
            invitationReady = true;
            // Skipping S1-D also finishes its approach, so T3 and selection unlock together.
            approached = true;
            approachElapsed = Mathf.Max(0f, approachDuration);
            lightInteractable.transform.position = destination;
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
            Vector3 origin = boat != null ? boat.position : transform.position;
            Vector3 forward = Vector3.ProjectOnPlane(boat != null ? boat.forward : transform.forward, Vector3.up).normalized;
            if (forward.sqrMagnitude < 0.001f) forward = Vector3.forward;
            horizon = origin + Vector3.up * 1.7f + forward * horizonDistance;
            destination = origin + Vector3.up * 1.7f + forward * approachDistance;
            lightInteractable.transform.position = horizon;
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
