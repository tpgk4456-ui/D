namespace EyesOnTheLight
{
    public sealed class BodyPoseModel
    {
        public float StandHeight { get; private set; }
        public float CenterX { get; private set; }
        public float LeanX { get; private set; }
        public bool IsCalibrated { get; private set; }
        public bool IsDucking { get; private set; }
        public bool IsLeaningLeft => IsCalibrated && LeanX < -0.25f;
        public bool IsLeaningRight => IsCalibrated && LeanX > 0.25f;

        public void Calibrate(float headX, float headY)
        {
            CenterX = headX;
            StandHeight = headY;
            IsCalibrated = true;
            Tick(headX, headY);
        }

        public void Tick(float headX, float headY)
        {
            if (!IsCalibrated) return;
            LeanX = headX - CenterX;
            IsDucking = headY < StandHeight * 0.8f;
        }
    }
}
