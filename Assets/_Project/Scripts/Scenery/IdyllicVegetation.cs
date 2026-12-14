using UnityEngine;

namespace EyesOnTheLight.Scenery
{
    /// <summary>Demo vegetation shader settings, applied only to generated material copies.</summary>
    public sealed class IdyllicVegetation : MonoBehaviour
    {
        public Transform bendOrigin;
        public Material[] materials = System.Array.Empty<Material>();
        private Vector3 lastBendPosition;
        private bool hasBendPosition;

        public void ApplySettings()
        {
            foreach (var material in materials)
            {
                if (material == null) continue;
                Set(material, "_Wind_Strength", 0.25f);
                Set(material, "_Wind_Speed", 0.14f);
                Set(material, "_Wind_Variation", 1f);
                Set(material, "_Wave_Scale", 0.5f);
                Set(material, "_Start_Bend_Range", 0.4f);
                Set(material, "_Bend_Strength", 0.7f);
                if (material.HasProperty("_Wind_Direction"))
                    material.SetVector("_Wind_Direction", new Vector4(0.1f, 0.1f, 0, 0));
            }
            hasBendPosition = false;
            ApplyBendOrigin();
        }

        private static void Set(Material material, string property, float value)
        {
            if (material.HasProperty(property)) material.SetFloat(property, value);
        }

        private void OnEnable() => ApplySettings();
        private void LateUpdate() => ApplyBendOrigin();

        private void ApplyBendOrigin()
        {
            if (bendOrigin == null) return;
            Vector3 position = bendOrigin.position;
            if (hasBendPosition && position == lastBendPosition) return;
            foreach (var material in materials)
                if (material != null && material.HasProperty("_Player_Position"))
                    material.SetVector("_Player_Position", position);
            lastBendPosition = position;
            hasBendPosition = true;
        }
    }
}
