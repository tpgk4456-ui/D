using UnityEngine;

namespace EyesOnTheLight.Obstacles
{
    public sealed class SideWave : ObstacleBase
    {
        public ObstacleSide side = ObstacleSide.Left;
        public Vector3 sweepEnd;
        public float sweepDuration = 0.5f;
        public override ObstacleType Type => ObstacleType.SideWave;
        protected override float HitPenalty => 0.30f;
        private Vector3 sweepStart, localEnd;
        private float crossing;

        public static bool CanDodge(float leanX, ObstacleSide waveOrigin) =>
            (waveOrigin == ObstacleSide.Left || waveOrigin == ObstacleSide.Right)
            && ObstacleJudge.LeanState(false, waveOrigin == ObstacleSide.Left ? leanX : -leanX);

        public override void OnHeadHit(HeadHitbox hitbox) { }
        protected override void OnActivated()
        {
            sweepStart = Context.ToLocal(transform.position);
            localEnd = Context.ToLocal(sweepEnd);
            crossing = ActiveStartedAt + sweepDuration * ObstacleJudge.CrossingFraction(
                sweepStart, localEnd, CurrentPose.head, Vector3.right);
        }

        protected override void OnActiveStep(float dt)
        {
            float progress = Mathf.Clamp01(ActiveElapsed / Mathf.Max(0.01f, sweepDuration));
            transform.position = Context.ToWorld(Vector3.Lerp(sweepStart, localEnd, progress));
            if (!IsResolved && Clock >= crossing + ObstacleJudge.SideAfter)
                ResolveWindow(ObstacleJudge.SideWave(Poses, crossing, side));
            if (progress >= 1f && IsResolved) Finish();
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
