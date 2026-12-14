using System;

namespace EyesOnTheLight.Obstacles
{
    public static class ObstacleEvents
    {
        public static event Action<ObstacleType> OnHit;
        public static event Action<ObstacleType> OnDodged;
        public static event Action<float> OnCameraShake;
        public static event Action<ObstacleBase, ObstacleSide> OnWarning;
        public static event Action<ObstacleBase> OnPassed;
        public static event Action<FlyingDebris> OnDeflected;
        public static event Action<ObstacleBase> OnNearMiss;

        public static void Hit(ObstacleType type) => OnHit?.Invoke(type);
        public static void Dodged(ObstacleType type) => OnDodged?.Invoke(type);
        public static void CameraShake(float strength) => OnCameraShake?.Invoke(strength);
        public static void Warning(ObstacleBase obstacle, ObstacleSide side) => OnWarning?.Invoke(obstacle, side);
        public static void Passed(ObstacleBase obstacle) => OnPassed?.Invoke(obstacle);
        public static void Deflected(FlyingDebris debris) => OnDeflected?.Invoke(debris);
        public static void NearMiss(ObstacleBase obstacle) => OnNearMiss?.Invoke(obstacle);
    }
}
