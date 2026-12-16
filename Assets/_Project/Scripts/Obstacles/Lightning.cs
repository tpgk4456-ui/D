using UnityEngine;

namespace EyesOnTheLight.Obstacles
{
    public sealed class Lightning : ObstacleBase
    {
        public float radius = 2.2f;
        public float strikeDuration = 0.25f;
        public override ObstacleType Type => ObstacleType.Lightning;
        protected override float HitPenalty => 0.40f;
        private FearLookDetector registeredFear;
        private Vector3 worldCentre;

        public static bool CanDodge(Vector3 head, Vector3 ringCentre, float ringRadius)
        {
            Vector3 delta = head - ringCentre; delta.y = 0f;
            return delta.magnitude >= Mathf.Max(0f, ringRadius - ObstacleJudge.StrikePadding);
        }

        protected override void OnTelegraphStarted()
        {
            worldCentre = transform.position;
            registeredFear = Context.Fear;
            if (registeredFear != null) registeredFear.RegisterThreat(transform);
        }
        protected override void OnTelegraphStep(float progress) => transform.position = worldCentre;
        public override float ForwardFarEdge(Vector3 routeForward) => Vector3.Dot(worldCentre, routeForward) + radius;
        public override void OnHeadHit(HeadHitbox hitbox) { }
        protected override void OnActiveStep(float dt)
        {
            transform.position = worldCentre;
            if (!IsResolved && ActiveElapsed >= ObstacleJudge.StrikeAfter)
                ResolveWindow(ObstacleJudge.Lightning(Poses, ActiveStartedAt, worldCentre, radius, true));
            if (ActiveElapsed >= Mathf.Max(strikeDuration, ObstacleJudge.StrikeAfter) && IsResolved) Finish();
        }
        protected override void OnCompleted()
        {
            if (registeredFear != null) registeredFear.UnregisterThreat(transform);
            registeredFear = null;
        }
    }
}
