using UnityEngine;

namespace EyesOnTheLight.EditorTools
{
    public static partial class SceneBuilder
    {
        private static void CreateBoomArt(Transform pivot, Palette palette)
        {
            var spar = Child("Faceted Wooden Boom", pivot, Vector3.zero);
            spar.AddComponent<MeshFilter>().sharedMesh = SaveMainlandMeshAsset("Faceted Wooden Boom", BoomSparMesh());
            spar.AddComponent<MeshRenderer>().sharedMaterial = palette.lowPoly;
        }

        private static MainlandMesh BoomSparMesh()
        {
            var mesh = new MainlandMesh();
            const int sides = 8;
            const float length = 4.2f;
            for (int i = 0; i < sides; i++)
            {
                float a = (i - 0.5f) * Mathf.PI * 2 / sides, b = (i + 0.5f) * Mathf.PI * 2 / sides;
                float top = (Mathf.Sin((a + b) * 0.5f) + 1) * 0.5f;
                Color wood = Color.Lerp(new Color(0.48f, 0.29f, 0.14f), new Color(0.78f, 0.59f, 0.35f), top);
                Quad(Point(a, 0), Point(a, length), Point(b, length), Point(b, 0), wood);
                mesh.Face(new Vector3(0, 0.1f, 0), Point(a, 0), Point(b, 0), wood);
                mesh.Face(new Vector3(0, 0.1f, -length), Point(b, length), Point(a, length), wood);
                foreach (float band in new[] { 0.42f, 3.25f })
                {
                    const float halfWidth = 0.035f, relief = 0.014f;
                    float near = band - halfWidth, far = band + halfWidth;
                    Color rope = Color.Lerp(new Color(0.43f, 0.32f, 0.19f), new Color(0.73f, 0.64f, 0.43f), top);
                    Quad(Point(a, near, relief), Point(a, far, relief), Point(b, far, relief), Point(b, near, relief), rope);
                    Quad(Point(a, near), Point(a, near, relief), Point(b, near, relief), Point(b, near), rope);
                    Quad(Point(b, far), Point(b, far, relief), Point(a, far, relief), Point(a, far), rope);
                }
            }
            return mesh; // 128 triangles, one shared lit material, no extra colliders.

            Vector3 Point(float angle, float distance, float relief = 0)
            {
                float radius = Mathf.Lerp(0.10f, 0.065f, distance / length) + relief;
                return new Vector3(Mathf.Cos(angle) * radius, 0.1f + Mathf.Sin(angle) * radius, -distance);
            }
            void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color color)
            { mesh.Face(a, b, c, color); mesh.Face(a, c, d, color); }
        }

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
