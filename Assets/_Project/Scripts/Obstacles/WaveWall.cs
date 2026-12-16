using UnityEngine;

namespace EyesOnTheLight.Obstacles
{
    public sealed class WaveWall : ObstacleBase
    {
        public const float DefaultBottom = 1.4f, VisualThickness = 0.8f;
        public float passDuration = 3f;
        public float bottomEdge = DefaultBottom;
        public float thickness = VisualThickness;
        public Vector3 approachEnd, passEnd, crossingCentre;
        public override ObstacleType Type => ObstacleType.WaveWall;
        protected override float HitPenalty => 1f;
        private Vector3 approachStart, normal, right;
        private float violation, longestViolation, run, contactDuration;
        private float clearance = float.NegativeInfinity;
        private bool trackingLost;

        protected override void OnTelegraphStarted()
        {
            approachStart = transform.position;
            normal = transform.forward;
            right = transform.right;
        }
        public override float ForwardFarEdge(Vector3 routeForward) => Vector3.Dot(crossingCentre, routeForward)
            + Mathf.Abs(Vector3.Dot(normal, routeForward)) * thickness * 0.5f
            + Mathf.Abs(Vector3.Dot(right, routeForward)) * 6f;
        protected override void OnTelegraphStep(float progress) =>
            transform.SetPositionAndRotation(Vector3.Lerp(approachStart, approachEnd, progress), Quaternion.LookRotation(normal, Vector3.up));
        public override void OnHeadHit(HeadHitbox hitbox) { }
        protected override void OnActivated() => transform.position = approachEnd;

        protected override void OnActiveStep(float dt)
        {
            Vector3 before = Vector3.Lerp(approachEnd, passEnd,
                Mathf.Clamp01((ActiveElapsed - dt) / Mathf.Max(0.01f, passDuration)));
            transform.position = Vector3.Lerp(approachEnd, passEnd,
                Mathf.Clamp01(ActiveElapsed / Mathf.Max(0.01f, passDuration)));
            transform.rotation = Quaternion.LookRotation(normal, Vector3.up);
            Vector3 a = PreviousPose.worldHead - before, b = CurrentPose.worldHead - transform.position;
            if (ObstacleJudge.SweptRectangle(
                new Vector2(Vector3.Dot(a, right), Vector3.Dot(a, normal)),
                new Vector2(Vector3.Dot(b, right), Vector3.Dot(b, normal)),
                new Vector2(6f, thickness * 0.5f) * ObstacleJudge.DamageScale + Vector2.one * ObstacleJudge.HeadRadius,
                out float enter, out float exit))
            {
                float duration = Mathf.Max(0f, Clock - Mathf.Max(ActiveStartedAt, PreviousPose.time)) * (exit - enter);
                float ignored = Mathf.Min(duration, Mathf.Max(0f, ObstacleJudge.WallGrace - contactDuration));
                contactDuration += duration;
                duration -= ignored;
                trackingLost |= !CurrentPose.Tracked || !PreviousPose.Tracked;
                clearance = Mathf.Max(clearance, transform.position.y + bottomEdge - ObstacleJudge.DuckPadding
                    - Mathf.Max(PreviousPose.worldHead.y, CurrentPose.worldHead.y));
                bool safe = trackingLost || CurrentPose.desktopDuck
                    || Mathf.Max(PreviousPose.worldHead.y, CurrentPose.worldHead.y) < transform.position.y + bottomEdge - ObstacleJudge.DuckPadding;
                if (safe) run = 0f;
                else { violation += duration; run += duration; longestViolation = Mathf.Max(longestViolation, run); }
            }
            else run = 0f;
            if (ActiveElapsed < passDuration) return;
            float judged = Mathf.Max(0f, contactDuration - ObstacleJudge.WallGrace);
            if (trackingLost || (violation <= judged * ObstacleJudge.WallViolationFraction + 0.00001f
                && longestViolation <= ObstacleJudge.WallContinuousLimit + 0.00001f))
            {
                ResolveDodge();
                if (!trackingLost && contactDuration > 0f) ReportNearMiss(clearance);
            }
            else ResolveHit();
            Finish();
        }
    }
}
