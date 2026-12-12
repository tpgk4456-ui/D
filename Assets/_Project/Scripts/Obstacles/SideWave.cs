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
        private Vector3 sweepStart;
        private bool impacted;

        public static bool CanDodge(float leanX, ObstacleSide waveOrigin)
        {
            return waveOrigin == ObstacleSide.Left ? leanX > 0.25f
                : waveOrigin == ObstacleSide.Right && leanX < -0.25f;
        }

        // A volume overlap is only visual. Lean is evaluated once, at the sweep's midpoint.
        public override void OnHeadHit(HeadHitbox hitbox) { }
        protected override void OnActivated() => sweepStart = transform.position;

        protected override void OnActiveStep(float dt)
        {
            float progress = Mathf.Clamp01(ActiveElapsed / Mathf.Max(0.01f, sweepDuration));
            transform.position = Vector3.Lerp(sweepStart, sweepEnd, progress);
            if (!impacted && progress >= 0.5f)
            {
                impacted = true;
                if (Context.pose != null) Context.pose.Refresh();
                if (CanDodge(Context.pose != null ? Context.pose.LeanX : 0f, side)) ResolveDodge();
                else ResolveHit();
            }
            if (progress >= 1f) Finish();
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
