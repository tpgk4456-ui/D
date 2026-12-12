using UnityEngine;
using UnityEngine.InputSystem;

namespace EyesOnTheLight
{
    public sealed class BodyPoseDetector : MonoBehaviour
    {
        public Transform head;
        public InputActionProperty calibrationInput;
        private readonly BodyPoseModel model = new BodyPoseModel();
        private bool enabledCalibrationInput;

        public float StandHeight => model.StandHeight;
        public float CenterX => model.CenterX;
        public float LeanX => model.LeanX;
        public bool IsDucking => model.IsDucking;
        public bool IsLeaningLeft => model.IsLeaningLeft;
        public bool IsLeaningRight => model.IsLeaningRight;

        private void OnEnable()
        {
            InputAction action = calibrationInput.action;
            enabledCalibrationInput = action != null && !action.enabled;
            if (enabledCalibrationInput) action.Enable();
        }

        private void OnDisable()
        {
            if (enabledCalibrationInput) calibrationInput.action?.Disable();
            enabledCalibrationInput = false;
        }

        private void Start() => Calibrate();

        public void Calibrate()
        {
            if (head == null) return;
            Vector3 position = head.localPosition;
            model.Calibrate(position.x, position.y);
        }

        private void Update() => Refresh();

        public void Refresh()
        {
            if (head == null) return;
            if (!model.IsCalibrated || (calibrationInput.action?.WasPressedThisFrame() ?? false)) Calibrate();
            Vector3 position = head.localPosition;
            model.Tick(position.x, position.y);
        }
    }
}
