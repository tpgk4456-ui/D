using UnityEngine;
using UnityEngine.Events;

namespace EyesOnTheLight
{
    [DefaultExecutionOrder(-200)]
    public sealed class WindUpGauge : MonoBehaviour
    {
        public Transform head;
        public Transform lightTarget;
        [Range(0f, 180f)] public float focusAngle = 15f;
        public FearLookDetector fearLookDetector;
        public UnityEvent OnEmpty = new UnityEvent();
        public UnityEvent OnHit = new UnityEvent();

        private WindUpModel model;
        public WindUpModel Model => model ?? (model = new WindUpModel());
        public float Spring => Model.Spring;
        public bool IsFocused { get; private set; }
        public bool IsEmpty => Model.IsEmpty;
        public bool Paused { get; set; }
        public event System.Action<float> OnSpringChanged;
        public event System.Action<bool> OnFocusChanged;

        private void Awake() => Configure();

        public void Configure()
        {
            if (fearLookDetector == null) fearLookDetector = GetComponent<FearLookDetector>();
        }

        private void Update() => Step(Time.deltaTime);

        public void Step(float dt)
        {
            bool wasFocused = IsFocused;
            Vector3 toLight = head != null && lightTarget != null
                ? lightTarget.position - head.position : Vector3.zero;
            IsFocused = toLight.sqrMagnitude > 0f && Vector3.Angle(head.forward, toLight) < focusAngle;
            if (Paused) return;
            if (wasFocused != IsFocused) OnFocusChanged?.Invoke(IsFocused);
            fearLookDetector?.Sample();
            bool wasEmpty = IsEmpty;
            Model.Tick(dt, IsFocused, fearLookDetector != null && fearLookDetector.IsFearLook);
            NotifyEmpty(wasEmpty);
            OnSpringChanged?.Invoke(Spring);
        }

        public void Hit(float amount)
        {
            if (Paused) return;
            bool wasEmpty = IsEmpty;
            if (!Model.Hit(amount)) return;
            NotifyEmpty(wasEmpty);
            OnHit.Invoke();
            OnSpringChanged?.Invoke(Spring);
        }

        public void SetSpring(float value)
        {
            bool wasEmpty = IsEmpty;
            Model.SetSpring(value);
            NotifyEmpty(wasEmpty);
            OnSpringChanged?.Invoke(Spring);
        }

        private void NotifyEmpty(bool wasEmpty)
        {
            if (!wasEmpty && IsEmpty) OnEmpty.Invoke();
        }
    }
}
