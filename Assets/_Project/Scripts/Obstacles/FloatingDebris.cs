using UnityEngine;

namespace EyesOnTheLight.Obstacles
{
    public sealed class FloatingDebris : ObstacleBase
    {
        public Vector3 pathForward = Vector3.forward;
        public float clearance = 1f;
        public override ObstacleType Type => ObstacleType.FloatingDebris;
        protected override float HitPenalty => 0f;

        public static bool HasPassed(Vector3 head, Vector3 debris, Vector3 forward, float clearance)
        {
            forward = Vector3.ProjectOnPlane(forward, Vector3.up).normalized;
            return forward.sqrMagnitude > 0f && Vector3.Dot(head - debris, forward) > clearance;
        }

        // This obstacle blocks the CharacterController; contact never costs spring.
        public override void OnHeadHit(HeadHitbox hitbox) { }

        protected override void OnActiveStep(float dt)
        {
            if (Context.head != null && HasPassed(Context.head.position, transform.position, pathForward, clearance))
                Finish();
        }
    }
}
