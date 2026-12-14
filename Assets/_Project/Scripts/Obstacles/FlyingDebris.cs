using UnityEngine;
using EyesOnTheLight.Flow;

namespace EyesOnTheLight.Obstacles
{
    [RequireComponent(typeof(Rigidbody))]
    public sealed class FlyingDebris : ObstacleBase
    {
        public const float DeflectSpeed = ObstacleJudge.SwingSpeed;
        public const float PredictionHorizon = 1.5f, DeflectedLifetime = 0.5f;
        public float visualRadius = 0.225f;
        public float speed = 4f;
        public float flightLifetime = 4f;
        public float deflectForce = 6f;
        public bool IsDeflected { get; private set; }
        public bool IsBlocked { get; private set; }
        public override ObstacleType Type => ObstacleType.FlyingDebris;
        protected override float HitPenalty => 0.25f;
        private Rigidbody body;
        private Vector3 direction, previousPosition, previousLocalPosition;
        private float deflectedAt, minimumClearance = float.PositiveInfinity;

        public static bool CanDeflect(float handSpeed) => handSpeed >= DeflectSpeed;
        public override void OnHeadHit(HeadHitbox hitbox) { } // Physics callbacks never judge debris.

        protected override void OnTelegraphStarted()
        {
            body = GetComponent<Rigidbody>();
            body.useGravity = false;
            body.isKinematic = true;
            body.detectCollisions = false;
        }

        protected override void OnActivated()
        {
            previousPosition = transform.position;
            previousLocalPosition = Context.ToLocal(previousPosition);
            Vector3 localVelocity = Vector3.zero, rigVelocity = Vector3.zero;
            if (Poses.Count > 1)
            {
                var a = Poses[Mathf.Max(0, Poses.Count - 6)];
                var b = CurrentPose;
                if (b.time > a.time)
                {
                    localVelocity = (b.head - a.head) / (b.time - a.time);
                    rigVelocity = (b.rigPosition - a.rigPosition) / (b.time - a.time);
                }
            }
            float arrival = Mathf.Min(PredictionHorizon,
                Vector3.Distance(transform.position, Context.ToWorld(CurrentPose.head)) / Mathf.Max(0.01f, speed));
            // One prediction at launch. Include rig travel, but never home on the head afterwards.
            Vector3 predicted = Context.ToWorld(CurrentPose.head + localVelocity * arrival) + rigVelocity * arrival;
            direction = (predicted - transform.position).normalized;
        }

        // Compatibility entry point: contact geometry and direction still use the same pure judge.
        public bool TryDeflect(Vector3 handVelocity, Vector3 handPosition)
        {
            if (Phase != ObstaclePhase.Active || IsResolved || (Context.gauge != null && Context.gauge.Paused)) return false;
            Vector3 velocity = Context.TrackingSpace != null ? Context.TrackingSpace.InverseTransformVector(handVelocity) : handVelocity;
            Vector3 point = Context.ToLocal(handPosition), debris = Context.ToLocal(transform.position);
            Vector3 next = Context.ToLocal(transform.position + direction * speed * 0.01f);
            return Accept(ObstacleJudge.JudgeHand(point, point, debris, next, visualRadius, velocity), handPosition);
        }

        private bool Accept(HandContact contact, Vector3 handPosition)
        {
            if (contact == HandContact.None) return false;
            ResolveDodge();
            IsDeflected = true;
            IsBlocked = contact == HandContact.Block;
            GameAudio.Play(IsBlocked ? "splash_small" : "deflect_whack", transform.position,
                volume: IsBlocked ? 0.2f : GameAudio.ImpactVolume);
            ObstacleEvents.Deflected(this);
            deflectedAt = ActiveElapsed;
            Vector3 away = transform.position - (Context.head != null ? Context.head.position : handPosition);
            if (away.sqrMagnitude < 0.0001f) away = -direction;
            if (away.sqrMagnitude < 0.0001f) away = Vector3.up;
            body.isKinematic = false;
            body.useGravity = true;
            body.AddForce(away.normalized * deflectForce * (IsBlocked ? 0.4f : 1f), ForceMode.VelocityChange);
            return true;
        }

        protected override void OnActiveStep(float dt)
        {
            if (IsDeflected)
            {
                if (ActiveElapsed - deflectedAt >= DeflectedLifetime) Finish();
                return;
            }
            if (!PreviousPose.Tracked || !CurrentPose.Tracked) { ResolveDodge(); Finish(); return; }
            Vector3 nextPosition = previousPosition + direction * (speed * dt);
            Vector3 d0 = previousLocalPosition, d1 = Context.ToLocal(nextPosition);
            bool left = Accept(ObstacleJudge.JudgeHand(PreviousPose.left, CurrentPose.left, d0, d1,
                visualRadius, Poses.PeakVelocity(true)), Context.ToWorld(CurrentPose.left));
            bool right = !left && Accept(ObstacleJudge.JudgeHand(PreviousPose.right, CurrentPose.right, d0, d1,
                visualRadius, Poses.PeakVelocity(false)), Context.ToWorld(CurrentPose.right));
            if (left || right) return;
            float clearance = ObstacleJudge.SweepClearance(PreviousPose.head, CurrentPose.head,
                ObstacleJudge.HeadRadius, d0, d1, visualRadius * ObstacleJudge.DamageScale);
            minimumClearance = Mathf.Min(minimumClearance, clearance);
            transform.position = nextPosition;
            previousPosition = nextPosition;
            previousLocalPosition = d1;
            if (clearance <= 0f) { ResolveHit(); Finish(); return; }
            if (ActiveElapsed >= flightLifetime) { ReportNearMiss(minimumClearance); Finish(); }
        }

        protected override void OnPenaltyApplied() => ObstacleEvents.CameraShake(0.25f);
    }
}
