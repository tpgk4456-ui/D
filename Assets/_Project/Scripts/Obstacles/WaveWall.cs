using UnityEngine;

namespace EyesOnTheLight.Obstacles
{
    public sealed class WaveWall : ObstacleBase
    {
        public float passDuration = 1.5f;
        public Vector3 approachEnd;
        public Vector3 passEnd;
        public override ObstacleType Type => ObstacleType.WaveWall;
        protected override float HitPenalty => 1f;
        private Vector3 approachStart;
        private bool duckedThroughout = true;

        // Fold every sample into the previous result; standing up cannot be undone by ducking again.
        public static bool CanDodge(bool duckedEntireWindow, bool isDucking) => duckedEntireWindow && isDucking;

        protected override void OnTelegraphStarted() => approachStart = transform.position;
        protected override void OnTelegraphStep(float progress) => transform.position = Vector3.Lerp(approachStart, approachEnd, progress);

        public override void OnHeadHit(HeadHitbox hitbox) { }
        protected override void OnActivated()
        {
            transform.position = approachEnd;
            SampleDuck();
        }

        protected override void OnActiveStep(float dt)
        {
            SampleDuck();
            transform.position = Vector3.Lerp(approachEnd, passEnd, Mathf.Clamp01(ActiveElapsed / passDuration));
            if (ActiveElapsed >= passDuration) Finish();
        }

        private void SampleDuck()
        {
            if (Context.pose != null) Context.pose.Refresh();
            duckedThroughout = CanDodge(duckedThroughout, Context.pose != null && Context.pose.IsDucking);
            if (!duckedThroughout) ResolveHit();
        }
    }
}
