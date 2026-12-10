using UnityEngine;

namespace EyesOnTheLight.Obstacles
{
    [CreateAssetMenu(menuName = "Eyes on the Light/Stage Section")]
    public sealed class StageSection : ScriptableObject
    {
        public string sectionName;
        [Min(0.01f)] public float duration = 40f;
        [Range(0f, 1f)] public float startProgress;
        [Range(0f, 1f)] public float endProgress = 1f;
        public ObstaclePattern pattern;
    }
}
