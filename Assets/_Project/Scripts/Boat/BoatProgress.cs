using UnityEngine;
using UnityEngine.InputSystem;

namespace EyesOnTheLight.Boat
{
    /// <summary>One shared rowing model and headwind clock for every oar on the boat.</summary>
    public sealed class BoatProgress : MonoBehaviour
    {
        public bool allowKeyboardDebug = true;
        public RowingModel Model { get; private set; } = new RowingModel();
        public float Progress => Model.Progress;
        public event System.Action<float, bool> OnHeadwindStep;
        private float previousProgress;

        public void Init(RowingModel model = null) => Model = model ?? new RowingModel();
        private void Update() => Step(Time.deltaTime, allowKeyboardDebug && Keyboard.current != null
            && Keyboard.current.rKey.isPressed);
        public void Step(float dt, bool keyboardDebug = false)
        {
            if (Model.Paused) return;
            Model.Tick(dt, 0f, keyboardDebug);
            Obstacles.RunStats.Current.Tick(dt);
            OnHeadwindStep?.Invoke(dt, Progress <= previousProgress && !keyboardDebug);
            previousProgress = Progress;
        }
    }
}
