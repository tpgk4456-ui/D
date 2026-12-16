using UnityEngine;

namespace EyesOnTheLight.Obstacles
{
    public sealed class SideWave : ObstacleBase
    {
        public const float LaneWidth = 4f, LaneLength = 24f;
        public ObstacleSide side = ObstacleSide.Left;
        public Vector3 sweepEnd;
        public float sweepDuration = 1.8f;
        public Vector3 LaneCentre { get; private set; }
        public Vector3 LaneForward { get; private set; }
        public override ObstacleType Type => ObstacleType.SideWave;
        protected override float HitPenalty => 0.30f;
        private Vector3 sweepStart, right;
        private float contactTime = -1f;

        public static bool CanDodge(float leanX, ObstacleSide waveOrigin) =>
            (waveOrigin == ObstacleSide.Left || waveOrigin == ObstacleSide.Right)
            && ObstacleJudge.LeanState(false, waveOrigin == ObstacleSide.Left ? leanX : -leanX);

        protected override void OnTelegraphStarted()
        {
            sweepStart = transform.position;
            LaneCentre = (sweepStart + sweepEnd) * 0.5f;
            LaneForward = transform.forward;
            right = Vector3.Cross(Vector3.up, LaneForward).normalized;
        }
        protected override void OnTelegraphStep(float progress)
        {
            transform.SetPositionAndRotation(sweepStart, Quaternion.LookRotation(LaneForward, Vector3.up));
        }
        public override float ForwardFarEdge(Vector3 routeForward) =>
            Vector3.Dot(LaneCentre, routeForward) + Mathf.Abs(Vector3.Dot(LaneForward, routeForward)) * LaneWidth * 0.5f
            + Mathf.Abs(Vector3.Dot(right, routeForward)) * LaneLength * 0.5f;
        public override void OnHeadHit(HeadHitbox hitbox) { }
        protected override void OnActiveStep(float dt)
        {
            Vector3 before = Vector3.Lerp(sweepStart, sweepEnd,
                Mathf.Clamp01((ActiveElapsed - dt) / Mathf.Max(0.01f, sweepDuration)));
            float progress = Mathf.Clamp01(ActiveElapsed / Mathf.Max(0.01f, sweepDuration));
            transform.position = Vector3.Lerp(sweepStart, sweepEnd, progress);
            transform.rotation = Quaternion.LookRotation(LaneForward, Vector3.up);
            Vector3 a = PreviousPose.worldHead - before, b = CurrentPose.worldHead - transform.position;
            if (contactTime < 0f && ObstacleJudge.SweptRectangle(
                new Vector2(Vector3.Dot(a, right), Vector3.Dot(a, LaneForward)),
                new Vector2(Vector3.Dot(b, right), Vector3.Dot(b, LaneForward)),
                new Vector2(0.5f, LaneWidth * 0.5f) * ObstacleJudge.DamageScale + Vector2.one * ObstacleJudge.HeadRadius,
                out float enter, out _))
                contactTime = Mathf.Lerp(Mathf.Max(ActiveStartedAt, PreviousPose.time), Clock, enter);
            if (!IsResolved && contactTime >= 0f && Clock >= contactTime + ObstacleJudge.SideAfter)
                ResolveWindow(ObstacleJudge.SideWave(Poses, contactTime, side));
            if (progress >= 1f && (contactTime < 0f || IsResolved))
            { if (!IsResolved) ResolveDodge(); Finish(); }
        }

        protected override void OnPenaltyApplied()
        {
            if (Context.originRoot == null) return;
            Vector3 away = Context.lightTarget != null
                ? Vector3.ProjectOnPlane(Context.originRoot.position - Context.lightTarget.position, Vector3.up).normalized
                : -Context.Forward;
            CharacterController controller = Context.originRoot.GetComponent<CharacterController>();
            if (controller != null && controller.enabled) controller.Move(away);
            else Context.originRoot.position += away;
        }
    }
}
