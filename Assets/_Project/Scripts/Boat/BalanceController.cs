using EyesOnTheLight.Flow;
using EyesOnTheLight.Story;
using UnityEngine;
using UnityEngine.UI;

namespace EyesOnTheLight.Boat
{
    [DefaultExecutionOrder(-100)]
    public sealed class BalanceController : MonoBehaviour
    {
        public BoatProgress progress;
        public BoatRocker rocker;
        public Transform boat, head, trackingSpace;
        public Transform gauge, needle, safeZone, progressFill;
        public Text label;
        public ParticleSystem splash;
        public BalanceModel Model { get; } = new BalanceModel();
        public bool Unlocked => Model.Unlocked;
        public bool MissionActive => Model.Active && progress != null && !progress.Model.Paused;
        public float LeanInput { get; private set; }
        private float desktopLean, neutralX;
        private bool initialized;
        private StoryDirector story;

        public void SetDesktopLean(float value) => desktopLean = Mathf.Clamp(value, -1f, 1f);
        private void Start() => Initialize();
        public void Initialize()
        {
            if (initialized) return;
            if (trackingSpace == null && head != null) trackingSpace = head.parent;
            neutralX = trackingSpace != null && head != null ? trackingSpace.InverseTransformPoint(head.position).x : 0f;
            story = FindAnyObjectByType<StoryDirector>();
            if (rocker != null) { rocker.balance = this; rocker.progress = progress; }
            initialized = true;
            RefreshGauge();
        }
        private void Update() => Step(Time.deltaTime);
        public void Step(float dt)
        {
            Initialize();
            if (progress == null) return;
            bool wasUnlocked = Unlocked, wasComplete = Model.Completed;
            int splashes = Model.Splashes;
            // Read the head in the tracking frame, never in the rocking boat frame.
            LeanInput = DesktopMode.IsActive ? desktopLean : trackingSpace != null && head != null
                ? Mathf.Clamp((trackingSpace.InverseTransformPoint(head.position).x - neutralX) / 0.25f, -1f, 1f) : 0f;
            Model.Tick(dt, LeanInput, progress.Progress, progress.Model.Paused);
            progress.Model.Efficiency = Model.Efficiency;
            if (!wasUnlocked && Unlocked && story != null)
            { story.BarkOnce("S1_50"); story.Hints.ShowOnce("T1b"); }
            if (Model.Splashes > splashes)
            {
                if (splash != null)
                {
                    splash.transform.localPosition = new Vector3(Model.RollDegrees > 0 ? -1.15f : 1.15f, 0.65f, -2.6f);
                    splash.Emit(24);
                }
                GameAudio.Play("water_toss", splash != null ? splash.transform.position : transform.position);
                if (story != null) story.BarkOnce("S1_51");
            }
            if (!wasComplete && Model.Completed && story != null)
            { story.BarkOnce("S1_52"); story.CompleteHint("T1b"); }
            if (splash != null)
            {
                if (progress.Model.Paused && splash.isPlaying) splash.Pause();
                else if (!progress.Model.Paused && splash.isPaused) splash.Play();
            }
            RefreshGauge();
        }
        private void RefreshGauge()
        {
            if (gauge == null) return;
            gauge.gameObject.SetActive(MissionActive);
            if (needle != null) needle.localPosition = new Vector3(Model.RollDegrees / BalanceModel.MaxRoll * 0.56f, 0f, -0.025f);
            if (progressFill != null)
            {
                float width = Model.SafeSeconds / BalanceModel.RequiredSafeSeconds * 1.12f;
                progressFill.localScale = new Vector3(Mathf.Max(0.001f, width), 0.035f, 0.025f);
                progressFill.localPosition = new Vector3(-0.56f + width * 0.5f, -0.12f, -0.025f);
            }
            if (label != null) label.text = Localization.Format("balance_gauge", Model.Phase,
                Mathf.FloorToInt(Model.SafeSeconds), (int)BalanceModel.RequiredSafeSeconds);
        }
        private void LateUpdate()
        {
            if (gauge == null || head == null || boat == null) return;
            // World anchored ahead of the player, below gaze, with a level reference horizon.
            Vector3 forward = Vector3.ProjectOnPlane(boat.forward, Vector3.up).normalized;
            gauge.SetPositionAndRotation(boat.position + forward * -2.35f + Vector3.up * 1.15f,
                Quaternion.LookRotation(forward, Vector3.up));
        }
        private void OnDisable()
        {
            desktopLean = 0f;
            if (progress != null) progress.Model.Efficiency = 1f;
            if (splash != null) splash.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        }
    }
}
