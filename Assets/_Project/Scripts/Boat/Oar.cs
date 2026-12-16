using UnityEngine;

namespace EyesOnTheLight.Boat
{
    /// <summary>Visual oar only; controller movement is sampled by SwingRowing.</summary>
    public sealed class Oar : MonoBehaviour
    {
        public SwingRowing rowing;
        public float side = 1f;
        private Quaternion rest;
        private bool configured;
        private SwingRowing subscribed;
        private readonly RowingStrokePose pose = new RowingStrokePose();
        public void Configure(SwingRowing source, float boatSide)
        {
            Restore(); Unsubscribe(); rowing = source; side = boatSide;
            rest = transform.localRotation; configured = true; pose.Reset(); Subscribe();
        }
        private void Start() { if (!configured) Configure(rowing, side); }
        private void LateUpdate() => ApplyStroke();
        public void ApplyStroke()
        {
            if (!configured || rowing == null || rowing.Paused) return;
            pose.Sample(rowing.Rhythm.Elapsed);
            float sweep = pose.Pull;
            float dip = pose.Active(rowing.Rhythm.Elapsed) ? Mathf.Max(0f, pose.Pull) * 0.65f : 0f;
            transform.localRotation = rest * Quaternion.Euler(dip, side * sweep, 0f);
        }
        private void Restore() { if (configured) transform.localRotation = rest; }
        private void OnEnable() { if (configured) Subscribe(); }
        private void Subscribe()
        {
            if (subscribed == rowing) return;
            Unsubscribe(); subscribed = rowing;
            if (subscribed != null) subscribed.Rhythm.OnJudged += OnJudged;
        }
        private void Unsubscribe()
        {
            if (subscribed != null) subscribed.Rhythm.OnJudged -= OnJudged;
            subscribed = null;
        }
        private void OnJudged(RowingJudgment result)
        {
            if (rowing == null || rowing.Paused || result.Grade == RowingGrade.None) return;
            pose.Begin(rowing.Rhythm.Elapsed, result.Grade); ApplyStroke();
        }
        private void OnDisable() { Unsubscribe(); Restore(); pose.Reset(); }
    }
}
