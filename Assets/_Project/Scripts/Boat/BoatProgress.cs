using UnityEngine;

namespace EyesOnTheLight.Boat
{
    /// <summary>Owns speed and distance; BoatTravel consumes distance after simulation.</summary>
    public sealed class BoatProgress : MonoBehaviour
    {
        public SwingRowing rowing;
        public BoatSpeedModel Model { get; private set; } = new BoatSpeedModel();
        public float Progress => Model.Progress;
        public float Speed => Model.Speed;
        public float Distance => Model.Distance;
        public event System.Action<float> OnRowingStep;

        public void Init(BoatSpeedModel model = null) => Model = model ?? new BoatSpeedModel();
        private void Update() => Step(Time.deltaTime, rowing != null ? rowing.StrokePower : 0f);
        public void Step(float dt, float strokePower = 0f)
        {
            if (Model.Paused || dt <= 0f || float.IsNaN(dt) || float.IsInfinity(dt)) return;
            Model.Tick(dt, strokePower);
            // The reveal glide is visual motion; it must not extend the mission timer or barks.
            if (Model.RowingStopped) return;
            Obstacles.RunStats.Current.Tick(dt);
            OnRowingStep?.Invoke(dt);
        }
    }
}
