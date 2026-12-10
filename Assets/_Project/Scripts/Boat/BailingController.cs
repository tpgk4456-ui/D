using EyesOnTheLight.Flow;
using EyesOnTheLight.Story;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace EyesOnTheLight.Boat
{
    public sealed class BailingController : MonoBehaviour
    {
        public BoatProgress progress;
        public Transform boat, water, scoop, scoopWater;
        public Transform head, rightHand;
        public LineRenderer bucketOutline;
        public XRGrabInteractable grab;
        public ParticleSystem splash;
        // Interior bounds in the boat frame; the stern's narrow floor is kept inside the gunwale.
        public Vector3 hullMin = new Vector3(-1.05f, 0f, -4.8f);
        public Vector3 hullMax = new Vector3(1.05f, 0.75f, 3f);
        public BailingModel Model { get; } = new BailingModel();
        public bool Unlocked => elapsed >= 40f;
        public bool DesktopBusy => animation >= 0f;
        public const float AnimationDuration = 0.6f, RepeatInterval = 0.7f;
        public bool MissionActive => Unlocked && Model.Level > 0f && !progress.Model.Paused;
        private float elapsed, animation = -1f;
        private float repeatRemaining;
        private bool desktopHeld;
        private Vector3 rest, handStart, handLift;
        private Quaternion restRotation;
        private bool started;

        private void Start() => Initialize();
        public void Initialize()
        {
            if (started) return;
            rest = scoop.localPosition;
            restRotation = scoop.localRotation;
            water.gameObject.SetActive(false);
            scoopWater.gameObject.SetActive(false);
            started = true;
        }
        private void Update() => Step(Time.deltaTime);
        private void LateUpdate()
        {
            // DesktopRig places the hands in Update. Keep the grip on the animated handle.
            if (DesktopBusy && rightHand != null && DesktopMode.IsActive)
            {
                rightHand.position = scoop.TransformPoint(new Vector3(0f, 0.49f, 0f));
                rightHand.rotation = scoop.rotation;
            }
        }
        public void SetDesktopHeld(bool held) => desktopHeld = held;
        public void Step(float dt)
        {
            if (bucketOutline != null)
            {
                bucketOutline.enabled = started && MissionActive;
                float pulse = 0.45f + 0.15f * Mathf.Sin(elapsed * 3f);
                bucketOutline.startColor = bucketOutline.endColor = new Color(pulse, pulse * 0.8f, pulse * 0.4f, 1f);
            }
            if (!started || progress.Model.Paused || dt <= 0f || float.IsNaN(dt) || float.IsInfinity(dt)) return;
            float previous = elapsed;
            elapsed += dt;
            if (!Unlocked) return;
            var story = StoryDirector.Instance;
            if (previous < 40f)
            {
                Model.SetLevel(BailingModel.MissionStartLevel);
                story.BarkOnce("S1_50"); story.Hints.ShowOnce("T1b");
            }
            Model.Tick(elapsed - Mathf.Max(40f, previous));
            progress.Model.Efficiency = Model.Efficiency;
            if (Model.Level > 0.5f) story.BarkOnce("S1_51");
            repeatRemaining = Mathf.Max(0f, repeatRemaining - dt);
            if (desktopHeld && repeatRemaining <= 0f && !DesktopBusy) BeginDesktopBail();
            if (DesktopBusy)
            {
                animation += dt;
                Vector3 dip = new Vector3(0.55f, SurfaceHeight - 0.06f, rest.z);
                if (animation < 0.18f)
                {
                    scoop.localPosition = Vector3.Lerp(handStart, dip, animation / 0.18f);
                }
                else
                {
                    // Handle a long frame crossing the fill phase too.
                    Fill();
                    float t = Mathf.Clamp01((animation - 0.36f) / 0.24f);
                    scoop.localPosition = animation < 0.36f
                        ? Vector3.Lerp(dip, handLift, (animation - 0.18f) / 0.18f)
                        : Vector3.Lerp(handLift, new Vector3(hullMax.x + 0.45f, 0.9f, rest.z), t);
                    scoop.localRotation = restRotation * Quaternion.Euler(0f, 0f, -100f * t);
                    if (animation >= AnimationDuration)
                    {
                        Toss(); animation = -1f;
                        scoop.localPosition = rest; scoop.localRotation = restRotation;
                    }
                }
            }
            else if (grab.isSelected)
            {
                Vector3 local = boat.InverseTransformPoint(scoop.position);
                bool inside = local.x >= hullMin.x && local.x <= hullMax.x && local.z >= hullMin.z && local.z <= hullMax.z;
                if (inside && local.y <= SurfaceHeight) Fill();
                else if (!inside) Toss();
            }
            scoopWater.gameObject.SetActive(Model.Filled);
            // Refresh after the toss too, so its effect is visible on this frame.
            water.gameObject.SetActive(Model.Level > 0f);
            Vector3 position = water.localPosition;
            position.y = SurfaceHeight;
            water.localPosition = position;
        }
        public float SurfaceHeight => Mathf.Lerp(0.09f, 0.62f, Model.Level);
        public bool BeginDesktopBail()
        {
            if (!started || !Unlocked || progress.Model.Paused || DesktopBusy || grab.isSelected || Model.Level <= 0f) return false;
            animation = 0f;
            repeatRemaining = RepeatInterval;
            handStart = rightHand != null ? boat.InverseTransformPoint(rightHand.position)
                - Vector3.up * (0.49f * scoop.localScale.y) : rest;
            handLift = head != null
                ? boat.InverseTransformPoint(head.TransformPoint(new Vector3(0.4f, -0.8f, 0.65f)))
                : new Vector3(0.5f, 0.85f, rest.z);
            scoop.localPosition = handStart;
            return true;
        }
        private void Fill()
        {
            if (Model.Fill()) GameAudio.Play("water_scoop", scoop.position);
        }
        private void Toss()
        {
            if (!Model.Toss()) return;
            progress.Model.Efficiency = Model.Efficiency;
            GameAudio.Play("water_toss", scoop.position);
            if (splash != null) { splash.transform.position = scoop.position; splash.Emit(18); }
            var story = StoryDirector.Instance;
            story.BarkOnce("S1_52"); story.CompleteHint("T1b");
        }
    }
}
