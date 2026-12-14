using UnityEngine;

namespace EyesOnTheLight.Obstacles
{
    /// <summary>Blender-made obstacle models. Optional: without Resources/ObstacleArt the factory keeps primitives.</summary>
    [CreateAssetMenu(menuName = "Eyes on the Light/Obstacle Art")]
    public sealed class ObstacleArt : ScriptableObject
    {
        public const string ResourcePath = "ObstacleArt";
        public Material material;
        public Material waveMaterial;
        public Mesh wallMesh, sideWaveMesh, decorativeWaveMesh;
        public GameObject barrel, mastFragment, plank, waveWall, lightning;

        private static ObstacleArt current;
        private static bool loaded;

        public static ObstacleArt Current
        {
            get
            {
                if (!loaded || current == null) { current = Resources.Load<ObstacleArt>(ResourcePath); loaded = true; }
                return current;
            }
        }
    }

    /// <summary>Shows a model in place of a primitive visual while the primitive is active; the primitive keeps the collider.</summary>
    [ExecuteAlways]
    public sealed class ObstacleArtProxy : MonoBehaviour
    {
        public GameObject art;
        private void OnEnable() { if (art != null) art.SetActive(true); }
        private void OnDisable() { if (art != null) art.SetActive(false); }
    }
}
