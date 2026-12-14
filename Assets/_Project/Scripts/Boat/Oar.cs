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
        public void Configure(SwingRowing source, float boatSide)
        {
            Restore(); rowing = source; side = boatSide;
            rest = transform.localRotation; configured = true;
        }
        private void Start() { if (!configured) Configure(rowing, side); }
        private void LateUpdate() => ApplyStroke();
        public void ApplyStroke()
        {
            if (!configured || rowing == null || rowing.Paused) return;
            float pull = Mathf.Cos(rowing.StrokePhase);
            float sweep = pull * 25f + rowing.HitKick * 4f;
            float dip = (1f + pull) * 9f + rowing.HitKick * 2f;
            transform.localRotation = rest * Quaternion.Euler(dip, side * sweep, 0f);
        }
        private void Restore() { if (configured) transform.localRotation = rest; }
        private void OnDisable() => Restore();
    }
}
