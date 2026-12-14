using UnityEngine;

namespace EyesOnTheLight.Obstacles
{
    public sealed class WaveWall : ObstacleBase
    {
        public const float DefaultBottom = 1.4f, VisualThickness = 0.8f;
        public float passDuration = 1.5f;
        public float bottomEdge = DefaultBottom;
        public float thickness = VisualThickness;
        public Vector3 approachEnd;
        public Vector3 passEnd;
        public override ObstacleType Type => ObstacleType.WaveWall;
        protected override float HitPenalty => 1f;
        private Vector3 approachStart, localApproach, localEnd, normal;
        private float enter, exit;

        protected override void OnTelegraphStarted()
        {
            approachStart = Context.ToLocal(transform.position);
            localApproach = Context.ToLocal(approachEnd);
            localEnd = Context.ToLocal(passEnd);
        }
        protected override void OnTelegraphStep(float progress) =>
            transform.position = Context.ToWorld(Vector3.Lerp(approachStart, localApproach, progress));

        public override void OnHeadHit(HeadHitbox hitbox) { }
        protected override void OnActivated()
        {
            transform.position = Context.ToWorld(localApproach);
            normal = (localEnd - localApproach).normalized;
            float crossing = ObstacleJudge.CrossingFraction(localApproach, localEnd, CurrentPose.head, normal) * passDuration;
            float speed = Vector3.Distance(localEnd, localApproach) / Mathf.Max(0.01f, passDuration);
            float halfWindow = (thickness * ObstacleJudge.DamageScale * 0.5f + ObstacleJudge.HeadRadius)
                / Mathf.Max(0.01f, speed);
            enter = ActiveStartedAt + Mathf.Max(0f, crossing - halfWindow);
            exit = ActiveStartedAt + Mathf.Min(passDuration, crossing + halfWindow);
        }

        protected override void OnActiveStep(float dt)
        {
            transform.position = Context.ToWorld(Vector3.Lerp(localApproach, localEnd,
                Mathf.Clamp01(ActiveElapsed / Mathf.Max(0.01f, passDuration))));
            if (!IsResolved && Clock >= exit)
                ResolveWindow(ObstacleJudge.Wall(Poses, enter, exit, localApproach.y + bottomEdge));
            if (ActiveElapsed >= passDuration && IsResolved) Finish();
        }
    }
}
