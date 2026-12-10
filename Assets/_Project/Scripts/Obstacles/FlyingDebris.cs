using UnityEngine;
using EyesOnTheLight.Flow;

namespace EyesOnTheLight.Obstacles
{
    [RequireComponent(typeof(Rigidbody))]
    public sealed class FlyingDebris : ObstacleBase
    {
        public const float DeflectSpeed = 1.5f;
        public float speed = 4f;
        public float flightLifetime = 4f;
        public float deflectForce = 6f;
        public bool IsDeflected { get; private set; }
        public override ObstacleType Type => ObstacleType.FlyingDebris;
        protected override float HitPenalty => 0.25f;
        private Rigidbody body;
        private Vector3 direction;
        private float deflectedAt;

        public static bool CanDeflect(float handSpeed) => handSpeed >= DeflectSpeed;

        protected override void OnTelegraphStarted()
        {
            body = GetComponent<Rigidbody>();
            body.useGravity = false;
            body.isKinematic = true;
            body.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;
        }

        protected override void OnActivated()
        {
            direction = Context.head != null ? (Context.head.position - transform.position).normalized : -transform.forward;
        }

        public bool TryDeflect(Vector3 handVelocity, Vector3 handPosition)
        {
            if (Context != null && Context.gauge != null && Context.gauge.Paused) return false;
            if (Phase != ObstaclePhase.Active || IsResolved || !CanDeflect(handVelocity.magnitude)) return false;
            ResolveDodge();
            IsDeflected = true;
            GameAudio.Play("deflect_whack", transform.position);
            ObstacleEvents.Deflected(this);
            deflectedAt = ActiveElapsed;
            Vector3 away = transform.position - (Context.head != null ? Context.head.position : handPosition);
            if (away.sqrMagnitude < 0.0001f) away = -direction;
            if (away.sqrMagnitude < 0.0001f) away = Vector3.up;
            body.isKinematic = false;
            body.useGravity = true;
            body.AddForce(away.normalized * deflectForce, ForceMode.VelocityChange);
            return true;
        }

        protected override void OnActiveStep(float dt)
        {
            if (IsDeflected)
            {
                if (ActiveElapsed - deflectedAt >= 0.5f) Finish();
                return;
            }
            body.MovePosition(body.position + direction * (speed * dt));
            if (ActiveElapsed >= flightLifetime) Finish();
        }

        protected override void OnPenaltyApplied() => ObstacleEvents.CameraShake(0.25f);
    }
}
