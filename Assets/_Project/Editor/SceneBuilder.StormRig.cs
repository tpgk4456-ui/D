using System.Collections.Generic;
using UnityEditor;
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

        private static void CreateBucketArt(Transform root, Palette palette)
        {
            var vertices = new List<Vector3>();
            var colors = new List<Color>();
            var triangles = new List<int>();
            const int sides = 12;
            for (int i = 0; i < sides; i++)
            {
                float a = i * Mathf.PI * 2f / sides, b = (i + 1) * Mathf.PI * 2f / sides;
                Color wood = Color.Lerp(new Color(0.36f, 0.19f, 0.08f), new Color(0.68f, 0.44f, 0.2f), (i % 3) * 0.5f);
                Vector3 ob = Ring(a, 0.135f, 0f), ot = Ring(a, 0.19f, 0.32f);
                Vector3 nb = Ring(b, 0.135f, 0f), nt = Ring(b, 0.19f, 0.32f);
                Vector3 ib = Ring(a, 0.11f, 0.035f), it = Ring(a, 0.165f, 0.32f);
                Vector3 jb = Ring(b, 0.11f, 0.035f), jt = Ring(b, 0.165f, 0.32f);
                Quad(ob, ot, nt, nb, wood);
                Quad(ib, jb, jt, it, wood * 0.8f);
                Quad(ot, it, jt, nt, wood * 1.1f);
                Quad(ib, Vector3.up * 0.035f, Vector3.up * 0.035f, jb, wood);
                Quad(ob, nb, Vector3.zero, Vector3.zero, wood * 0.7f);
                foreach (float y in new[] { 0.065f, 0.265f })
                {
                    float r = Mathf.Lerp(0.135f, 0.19f, y / 0.32f) + 0.004f;
                    Quad(Ring(a, r, y - 0.015f), Ring(a, r + 0.005f, y + 0.015f),
                        Ring(b, r + 0.005f, y + 0.015f), Ring(b, r, y - 0.015f), new Color(0.21f, 0.16f, 0.1f));
                }
                // A faceted arched wooden handle, in the X/Y plane, with a real grip at y=.49.
                float h0 = i * Mathf.PI / sides, h1 = (i + 1) * Mathf.PI / sides;
                Vector3 c0 = new Vector3(Mathf.Cos(h0) * 0.18f, 0.32f + Mathf.Sin(h0) * 0.18f, 0f);
                Vector3 c1 = new Vector3(Mathf.Cos(h1) * 0.18f, 0.32f + Mathf.Sin(h1) * 0.18f, 0f);
                Vector3 n0 = new Vector3(Mathf.Cos(h0), Mathf.Sin(h0), 0f) * 0.016f;
                Vector3 n1 = new Vector3(Mathf.Cos(h1), Mathf.Sin(h1), 0f) * 0.016f;
                Vector3 z = Vector3.forward * 0.016f;
                Quad(c0 - n0 - z, c1 - n1 - z, c1 + n1 - z, c0 + n0 - z, wood);
                Quad(c0 + n0 + z, c1 + n1 + z, c1 - n1 + z, c0 - n0 + z, wood);
                Quad(c0 + n0 - z, c1 + n1 - z, c1 + n1 + z, c0 + n0 + z, wood);
                Quad(c0 - n0 + z, c1 - n1 + z, c1 - n1 - z, c0 - n0 - z, wood);
            }
            const string path = GeneratedFolder + "/Wooden Bailing Bucket.asset";
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (mesh == null) { mesh = new Mesh { name = "Faceted Wooden Bucket" }; AssetDatabase.CreateAsset(mesh, path); }
            mesh.Clear(); mesh.SetVertices(vertices); mesh.SetColors(colors); mesh.SetTriangles(triangles, 0);
            mesh.RecalculateNormals(); mesh.RecalculateBounds(); EditorUtility.SetDirty(mesh);
            root.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
            root.gameObject.AddComponent<MeshRenderer>().sharedMaterial = palette.lowPoly;

            void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color color)
            {
                int v = vertices.Count;
                vertices.Add(a); vertices.Add(b); vertices.Add(c); vertices.Add(d);
                for (int j = 0; j < 4; j++) colors.Add(color);
                // Omit collapsed bottom triangles instead of storing degenerate faces.
                if (Vector3.Cross(b - a, c - a).sqrMagnitude > 0.0000000001f)
                { triangles.Add(v); triangles.Add(v + 1); triangles.Add(v + 2); }
                if (Vector3.Cross(c - a, d - a).sqrMagnitude > 0.0000000001f)
                { triangles.Add(v); triangles.Add(v + 2); triangles.Add(v + 3); }
            }
        }

        private static Vector3 Ring(float angle, float radius, float height) =>
            new Vector3(Mathf.Cos(angle) * radius, height, Mathf.Sin(angle) * radius);
    }
}
