using UnityEngine;

namespace EyesOnTheLight.Obstacles
{
    public sealed class Lightning : ObstacleBase
    {
        public float radius = 1.2f;
        public float strikeDuration = 0.25f;
        public override ObstacleType Type => ObstacleType.Lightning;
        protected override float HitPenalty => 0.40f;
        private FearLookDetector registeredFear;

        public static bool CanDodge(Vector3 head, Vector3 ringCentre, float ringRadius)
        {
            float x = head.x - ringCentre.x;
            float z = head.z - ringCentre.z;
            return x * x + z * z > ringRadius * ringRadius;
        }

        protected override void OnTelegraphStarted()
        {
            registeredFear = Context.Fear;
            if (registeredFear != null) registeredFear.RegisterThreat(transform);
        }

        public override void OnHeadHit(HeadHitbox hitbox) { }

        protected override void OnActivated()
        {
            if (Context.head != null && CanDodge(Context.head.position, transform.position, radius)) ResolveDodge();
            else ResolveHit();
        }

        protected override void OnActiveStep(float dt)
        {
            if (ActiveElapsed >= strikeDuration) Finish();
        }

        protected override void OnCompleted()
        {
            if (registeredFear != null) registeredFear.UnregisterThreat(transform);
            registeredFear = null;
        }
    }
}
