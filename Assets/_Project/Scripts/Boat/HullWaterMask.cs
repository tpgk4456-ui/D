using UnityEngine;

namespace EyesOnTheLight.Boat
{
    /// <summary>Per-renderer lake clipping in the moving hull frame; exterior water stays untouched.</summary>
    [DefaultExecutionOrder(250)]
    public sealed class HullWaterMask : MonoBehaviour
    {
        public Transform boat;
        public Renderer[] water = System.Array.Empty<Renderer>();
        public const float HullFloor = -2f;
        private MaterialPropertyBlock block;
        private static readonly float[] Stations = { -5.25f, -5.15f, -4.38f, -3.2f, -1.65f, 0f, 1.7f, 3.25f, 4.42f, 5.25f, 5.35f };
        private static readonly float[] Widths = { 0.08f, 0.17f, 1.01f, 1.46f, 1.72f, 1.8f, 1.63f, 1.26f, 0.66f, 0.095f, 0.04f };
        public void Apply()
        {
            if (boat == null) return;
            if (block == null) block = new MaterialPropertyBlock();
            foreach (var renderer in water)
            {
                if (renderer == null) continue;
                renderer.GetPropertyBlock(block);
                block.SetMatrix("_WorldToHull", boat.worldToLocalMatrix);
                block.SetFloat("_HullMaskEnabled", 1f);
                renderer.SetPropertyBlock(block);
            }
        }
        // Same tapered stations as BoatHullClip.hlsl, padded into the solid hull walls.
        public static float HalfWidth(float z)
        {
            if (z < Stations[0] || z > Stations[Stations.Length - 1]) return 0f;
            for (int i = 1; i < Stations.Length; i++)
                if (z <= Stations[i]) return Mathf.Lerp(Widths[i - 1], Widths[i], Mathf.InverseLerp(Stations[i - 1], Stations[i], z));
            return 0f;
        }
        public bool Masks(Vector3 worldPoint)
        {
            if (boat == null) return false;
            Vector3 p = boat.InverseTransformPoint(worldPoint);
            // No ceiling: even a storm crest above the gunwale must never draw inside the hull.
            return p.y >= HullFloor && Mathf.Abs(p.x) < HalfWidth(p.z);
        }
        private void LateUpdate() => Apply();
        private void OnDisable()
        {
            if (block == null) return;
            foreach (var renderer in water)
            {
                if (renderer == null) continue;
                renderer.GetPropertyBlock(block);
                block.SetFloat("_HullMaskEnabled", 0f);
                renderer.SetPropertyBlock(block);
            }
        }
    }
}
