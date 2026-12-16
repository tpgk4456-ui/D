using System;
using System.Collections.Generic;
using EyesOnTheLight.Flow;
using UnityEngine;

namespace EyesOnTheLight.Obstacles
{
    public enum ObstaclePhase { Uninitialized, Telegraph, Active, Completed }

    [DefaultExecutionOrder(250)] // LateUpdate: after tracking, desktop input and locomotion.
    public abstract class ObstacleBase : MonoBehaviour, IObstacle
    {
        [Min(0f)] public float telegraphDuration;
        public AudioSource telegraphAudio;
        public GameObject visualCue;
        public GameObject activeVisual;

        public abstract ObstacleType Type { get; }
        protected abstract float HitPenalty { get; }
        public PlayerContext Context { get; private set; }
        public ObstaclePhase Phase { get; private set; }
        public bool IsComplete => Phase == ObstaclePhase.Completed;
        public bool IsResolved { get; private set; }
        public bool WasHit { get; private set; }
        public float WarningRemaining => Phase == ObstaclePhase.Telegraph
            ? Mathf.Max(0f, telegraphDuration - (float)telegraphElapsed) : 0f;
        public float StrikeFlash => Type == ObstacleType.Lightning && Phase == ObstaclePhase.Active
            ? Mathf.Max(0f, 1f - ActiveElapsed / 0.2f) : 0f;
        public virtual float ForwardFarEdge(Vector3 routeForward) => Vector3.Dot(transform.position, routeForward) + 1f;
        protected float ActiveElapsed { get; private set; }
        protected float Clock { get; private set; }
        protected float ActiveStartedAt { get; private set; }
        public PoseHistory Poses { get; } = new PoseHistory();
        protected PoseSample PreviousPose { get; private set; }
        protected PoseSample CurrentPose => Poses[Poses.Count - 1];
        private bool nearMissReported;
        private double telegraphElapsed;
        private readonly List<Material> ownedMaterials = new List<Material>();

        public void Init(PlayerContext ctx)
        {
            if (ctx == null) throw new ArgumentNullException(nameof(ctx));
            if (Phase != ObstaclePhase.Uninitialized) throw new InvalidOperationException("Obstacle already initialized.");
            Context = ctx;
            Poses.Add(ctx.Capture(0f, 0f, 1f));
            Phase = ObstaclePhase.Telegraph;
            if (activeVisual != null && activeVisual != visualCue) activeVisual.SetActive(false);
            if (visualCue != null) visualCue.SetActive(true);
            if (telegraphAudio != null)
            {
                telegraphAudio.spatialBlend = 1f;
                telegraphAudio.rolloffMode = AudioRolloffMode.Logarithmic;
                telegraphAudio.minDistance = 3f;
                // Fit longer warnings to the telegraph window so their fade completes before Stop.
                if (telegraphAudio.clip != null && telegraphDuration > 0f)
                    telegraphAudio.pitch = Mathf.Max(1f, telegraphAudio.clip.length / telegraphDuration);
                if (telegraphAudio.clip != null) telegraphAudio.Play();
            }
            OnTelegraphStarted();
            if (telegraphDuration <= 0f) Activate();
        }

        private void LateUpdate() => Step(Time.deltaTime);

        // Public for deterministic EditMode checks; Unity messages need not be invoked by tests.
        public void Step(float dt)
        {
            if (Context != null && Context.gauge != null && Context.gauge.Paused)
            { if (telegraphAudio != null && telegraphAudio.isPlaying) telegraphAudio.Pause(); return; }
            if (Phase == ObstaclePhase.Telegraph && telegraphAudio != null) telegraphAudio.UnPause();
            if (dt < 0f || float.IsNaN(dt) || float.IsInfinity(dt)) return;
            if (Phase == ObstaclePhase.Completed || Phase == ObstaclePhase.Uninitialized) return;
            PreviousPose = CurrentPose;
            Clock += dt;
            Poses.Add(Context.Capture(Clock, PreviousPose.lean, dt));
            if (Phase == ObstaclePhase.Telegraph)
            {
                float consumed = Mathf.Min(dt, Mathf.Max(0f, telegraphDuration - (float)telegraphElapsed));
                telegraphElapsed += consumed;
                dt -= consumed;
                OnTelegraphStep(telegraphDuration > 0f ? (float)(telegraphElapsed / telegraphDuration) : 1f);
                if (telegraphElapsed + 0.000001d < telegraphDuration) return;
                Activate();
            }
            if (Phase != ObstaclePhase.Active) return;
            ActiveElapsed += dt;
            OnActiveStep(dt);
        }

        private void Activate()
        {
            Phase = ObstaclePhase.Active;
            ActiveStartedAt = (float)telegraphElapsed;
            if (telegraphAudio != null) telegraphAudio.Stop();
            if (Type == ObstacleType.Lightning) GameAudio.Play("thunder_crack", transform.position);
            else if (Type == ObstacleType.SideWave || Type == ObstacleType.WaveWall)
                GameAudio.Play("splash_big", transform.position);
            if (visualCue != null && visualCue != activeVisual) visualCue.SetActive(false);
            if (activeVisual != null) activeVisual.SetActive(true);
            OnActivated();
        }

        public virtual void OnHeadHit(HeadHitbox hitbox)
        {
            if (Context != null && Context.gauge != null && Context.gauge.Paused) return;
            if (Phase != ObstaclePhase.Active || IsResolved) return;
            ResolveHit();
            Finish();
        }

        protected void ResolveHit()
        {
            if (IsResolved) return;
            IsResolved = true;
            WasHit = true;
            WindUpGauge gauge = Context.gauge;
            bool accepted = gauge != null && !gauge.Model.IsInvulnerable;
            if (gauge != null) gauge.Hit(HitPenalty);
            if (accepted)
            {
                GameAudio.Play(Type == ObstacleType.FlyingDebris ? "hit_thud" : "splash_small", transform.position);
                OnPenaltyApplied();
            }
            // Count the failed dodge once; the gauge independently gates damage and hit effects.
            ObstacleEvents.Hit(Type);
        }

        protected void ResolveDodge() => IsResolved = true;

        protected void ResolveWindow(WindowJudgment result)
        {
            if (result.dodged)
            {
                ResolveDodge();
                if (!result.trackingLost) ReportNearMiss(result.clearance);
            }
            else ResolveHit();
        }

        protected void ReportNearMiss(float clearance)
        {
            if (nearMissReported || clearance < 0f || clearance >= ObstacleJudge.NearMissClearance) return;
            nearMissReported = true;
            ObstacleEvents.NearMiss(this);
            GameAudio.Play("wind_gust", transform.position, volume: 0.15f);
        }

        protected void Finish()
        {
            if (IsComplete) return;
            IsResolved = true;
            Phase = ObstaclePhase.Completed;
            OnCompleted();
            if (telegraphAudio != null) telegraphAudio.Stop();
            if (!WasHit) ObstacleEvents.Dodged(Type);
            ObstacleEvents.Passed(this);
        }

        // Despawning/cancellation is not a successful dodge.
        public void Cancel()
        {
            if (IsComplete || Phase == ObstaclePhase.Uninitialized) return;
            Phase = ObstaclePhase.Completed;
            OnCompleted();
            if (telegraphAudio != null) telegraphAudio.Stop();
        }

        protected virtual void OnTelegraphStarted() { }
        protected virtual void OnTelegraphStep(float progress) { }
        protected virtual void OnActivated() { }
        protected abstract void OnActiveStep(float dt);
        protected virtual void OnPenaltyApplied() { }
        protected virtual void OnCompleted() { }
        protected virtual void OnDisable() => Cancel();

        internal void Own(Material material) => ownedMaterials.Add(material);

        protected virtual void OnDestroy()
        {
            Cancel();
            foreach (Material material in ownedMaterials) DestroyOwned(material);
        }

        internal static void DestroyOwned(UnityEngine.Object value)
        {
            if (value == null) return;
            if (Application.isPlaying) UnityEngine.Object.Destroy(value);
            else UnityEngine.Object.DestroyImmediate(value);
        }
    }
}
