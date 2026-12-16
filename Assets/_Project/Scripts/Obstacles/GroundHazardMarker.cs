using EyesOnTheLight.Scenery;
using UnityEngine;
using UnityEngine.Rendering;

namespace EyesOnTheLight.Obstacles
{
    /// <summary>One unlit draw. CPU vertices sample the same world sea surface as buoyancy.</summary>
    [DefaultExecutionOrder(300)]
    public sealed class GroundHazardMarker : MonoBehaviour
    {
        public const string ShaderName = "EyesOnTheLight/HazardGroundMarker";
        public ObstacleBase Owner { get; private set; }
        public Vector3 Centre { get; private set; }
        public Vector2 Size { get; private set; }
        private Quaternion orientation;
        private Mesh mesh;
        private Material material;
        private Vector3[] vertices, rest;
        private float waterHeight;

        public static GroundHazardMarker Create(ObstacleBase owner, Vector3 centre, Vector3 forward, ObstacleSide side)
        {
            var go = new GameObject("White Ground Warning");
            go.transform.SetParent(owner.transform, false);
            var marker = go.AddComponent<GroundHazardMarker>();
            marker.Owner = owner; marker.Centre = centre; marker.waterHeight = centre.y;
            marker.orientation = Quaternion.LookRotation(forward, Vector3.up);
            marker.Size = owner is Lightning lightning ? Vector2.one * (lightning.radius * 2f + 0.3f)
                : new Vector2(SideWave.LaneLength, owner is SideWave ? SideWave.LaneWidth + 0.3f : 0.6f);
            Shader shader = Shader.Find("EyesOnTheLight/HazardGroundMarker");
            if (shader == null) throw new System.InvalidOperationException("Run Migration08a: ground warning shader is missing.");
            marker.material = new Material(shader) { name = "White sea warning" };
            marker.material.SetFloat("_Kind", owner is Lightning ? 0f : owner is SideWave ? 1f : 2f);
            marker.material.SetVector("_Size", new Vector4(marker.Size.x, marker.Size.y, 0f, 0f));
            marker.material.SetFloat("_Radius", owner is Lightning l ? l.radius : 0f);
            marker.material.SetFloat("_Direction", side == ObstacleSide.Left ? 1f : -1f);
            go.AddComponent<MeshFilter>().sharedMesh = marker.BuildMesh();
            var renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = marker.material;
            renderer.shadowCastingMode = ShadowCastingMode.Off; renderer.receiveShadows = false;
            marker.Refresh();
            return marker;
        }

        private Mesh BuildMesh()
        {
            int xCount = Mathf.CeilToInt(Size.x / 0.5f), zCount = Mathf.CeilToInt(Size.y / 0.5f);
            vertices = new Vector3[(xCount + 1) * (zCount + 1)];
            var uv = new Vector2[vertices.Length];
            var indices = new int[xCount * zCount * 6];
            for (int z = 0; z <= zCount; z++) for (int x = 0; x <= xCount; x++)
            {
                int i = z * (xCount + 1) + x;
                uv[i] = new Vector2((float)x / xCount, (float)z / zCount);
                vertices[i] = new Vector3((uv[i].x - 0.5f) * Size.x, 0f, (uv[i].y - 0.5f) * Size.y);
            }
            for (int z = 0, i = 0; z < zCount; z++) for (int x = 0; x < xCount; x++)
            {
                int a = z * (xCount + 1) + x;
                indices[i++] = a; indices[i++] = a + xCount + 1; indices[i++] = a + 1;
                indices[i++] = a + 1; indices[i++] = a + xCount + 1; indices[i++] = a + xCount + 2;
            }
            rest = (Vector3[])vertices.Clone();
            mesh = new Mesh { name = "Sea warning grid" }; mesh.MarkDynamic();
            mesh.vertices = vertices; mesh.uv = uv; mesh.triangles = indices;
            return mesh;
        }

        private void LateUpdate() => Refresh();
        public void Refresh()
        {
            if (Owner == null || mesh == null) return;
            gameObject.SetActive(!Owner.IsComplete);
            transform.SetPositionAndRotation(Centre, orientation);
            for (int i = 0; i < vertices.Length; i++)
            {
                Vector3 world = Centre + orientation * rest[i];
                vertices[i] = rest[i];
                vertices[i].y = (StormSea.IsActive ? StormSea.SampleHeight(world, StormSea.CurrentTime) : waterHeight) - Centre.y + 0.12f;
            }
            mesh.vertices = vertices; mesh.RecalculateBounds();
            material.SetFloat("_Progress", Owner.telegraphDuration > 0f ? 1f - Owner.WarningRemaining / Owner.telegraphDuration : 1f);
            material.SetFloat("_Flash", Owner.Phase == ObstaclePhase.Active ? Mathf.Clamp01(Owner.StrikeFlash) : 0f);
        }
        private void OnDestroy() { ObstacleBase.DestroyOwned(mesh); ObstacleBase.DestroyOwned(material); }
    }
}
