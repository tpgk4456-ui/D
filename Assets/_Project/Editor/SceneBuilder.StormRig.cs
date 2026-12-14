using UnityEngine;

namespace EyesOnTheLight.EditorTools
{
    public static partial class SceneBuilder
    {
        private static void CreateReefedRig(Transform boat, Palette palette)
        {
            // Boat_Storm retains its original mast. Extend it to carry a tightly lashed storm rig.
            // Even a 2 m standing head with the authored 2 degree pitch keeps this above +28 degrees.
            Primitive("Mast Extension", PrimitiveType.Cylinder, boat, new Vector3(0f, 4.95f, 1.88f),
                new Vector3(0.12f, 1.15f, 0.12f), palette.wood, false);
            var rig = Child("Reefed Sail Rig", boat, new Vector3(0f, 6.05f, 1.88f)).transform;
            var yard = Primitive("Raised Yard", PrimitiveType.Cylinder, rig, Vector3.zero,
                new Vector3(0.12f, 1.05f, 0.12f), palette.wood, false);
            yard.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
            var cloth = Material("Reefed Blue Sail", "Universal Render Pipeline/Lit", new Color(0.12f, 0.19f, 0.3f));
            var bundle = Primitive("Tightly Furled Sail", PrimitiveType.Cylinder, rig, new Vector3(0f, -0.1f, 0f),
                new Vector3(0.22f, 0.97f, 0.22f), cloth, false);
            bundle.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
            foreach (float x in new[] { -0.8f, -0.4f, 0f, 0.4f, 0.8f })
                Primitive("Sail Lashing", PrimitiveType.Cube, rig, new Vector3(x, -0.1f, 0f),
                    new Vector3(0.04f, 0.23f, 0.23f), palette.wood, false);
        }

    }
}
