using UnityEngine;

namespace EyesOnTheLight.Shore
{
    /// <summary>A hidden mesh cut from dry sand. Desktop walking and VR room-scale bounds use it.</summary>
    public sealed class ShoreWalkArea : MonoBehaviour
    {
        public MeshCollider sand;
        private Vector3[] vertices;
        private int[] triangles;

        // Unlike walking, a drop needs support under the entire prop, including at the waterline.
        public bool TryDropGround(Vector3 point, Vector3 halfSize, out Vector3 ground)
        {
            ground = point;
            if (sand == null) return false;
            Vector3 candidate = Clamp(point);
            Vector3 interior = Clamp(sand.bounds.center);
            for (int step = 0; step <= 40; step++)
            {
                if (SupportsFootprint(candidate, halfSize, out ground)) return true;
                candidate = Vector3.MoveTowards(candidate, interior, 0.15f);
            }
            return false;
        }

        private bool SupportsFootprint(Vector3 point, Vector3 halfSize, out Vector3 ground)
        {
            if (!TryGround(point, out ground)) return false;
            for (int x = -1; x <= 1; x++)
                for (int z = -1; z <= 1; z++)
                {
                    Vector3 sample = point + new Vector3(x * (halfSize.x + 0.1f), 0, z * (halfSize.z + 0.1f));
                    if (!TryGround(sample, out var hit)) return false;
                    ground.y = Mathf.Max(ground.y, hit.y);
                }
            return true;
        }

        public bool TryGround(Vector3 point, out Vector3 ground)
        {
            if (sand != null && sand.Raycast(new Ray(new Vector3(point.x, 3f, point.z), Vector3.down), out var hit, 6f))
            {
                ground = hit.point;
                return true;
            }
            ground = point;
            return false;
        }

        public Vector3 Clamp(Vector3 point)
        {
            if (TryGround(point, out var ground)) return ground;
            if (sand == null || sand.sharedMesh == null) return point;
            if (vertices == null)
            {
                vertices = sand.sharedMesh.vertices;
                triangles = sand.sharedMesh.triangles;
                for (int i = 0; i < vertices.Length; i++) vertices[i] = sand.transform.TransformPoint(vertices[i]);
            }
            Vector2 query = Xz(point), nearest = query;
            float best = float.PositiveInfinity;
            for (int i = 0; i < triangles.Length; i += 3)
            {
                Vector2 a = Xz(vertices[triangles[i]]), b = Xz(vertices[triangles[i + 1]]), c = Xz(vertices[triangles[i + 2]]);
                Consider(query, a, b, ref nearest, ref best);
                Consider(query, b, c, ref nearest, ref best);
                Consider(query, c, a, ref nearest, ref best);
            }
            // Nudge toward the interior so floating-point edge misses cannot strand the player.
            Vector2 center = Xz(sand.bounds.center);
            nearest = Vector2.MoveTowards(nearest, center, 0.025f);
            var candidate = new Vector3(nearest.x, point.y, nearest.y);
            return TryGround(candidate, out ground) ? ground : point;
        }

        private static Vector2 Xz(Vector3 value) => new Vector2(value.x, value.z);
        private static void Consider(Vector2 p, Vector2 a, Vector2 b, ref Vector2 nearest, ref float best)
        {
            Vector2 edge = b - a;
            float t = edge.sqrMagnitude > 0 ? Mathf.Clamp01(Vector2.Dot(p - a, edge) / edge.sqrMagnitude) : 0;
            Vector2 candidate = a + edge * t;
            float distance = (p - candidate).sqrMagnitude;
            if (distance >= best) return;
            best = distance;
            nearest = candidate;
        }

        public void Walk(Transform origin, Transform head, Vector3 displacement)
        {
            Vector3 feet = new Vector3(head.position.x, origin.position.y, head.position.z);
            Vector3 move = displacement;
            // A swept capsule prevents walking through trunks, props, or the invisible banks.
            if (move.sqrMagnitude > 0.000001f)
            {
                var hits = Physics.CapsuleCastAll(feet + Vector3.up * 0.3f, feet + Vector3.up * 1.35f,
                    0.22f, move.normalized, move.magnitude + 0.03f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
                float distance = move.magnitude;
                foreach (var hit in hits)
                {
                    // The walkable sand itself, the player's own rig, and colliders the capsule already
                    // overlaps at the start (distance 0, point zero) must not block walking.
                    if (hit.collider == sand || hit.collider.transform.IsChildOf(origin)) continue;
                    if (hit.collider.GetComponentInParent<ShoreKnot>() != null) continue;
                    if (hit.distance <= 0f && hit.point == Vector3.zero) continue;
                    var item = hit.collider.GetComponentInParent<ShoreItem>();
                    if (item != null && item.IsHeld) continue;
                    distance = Mathf.Min(distance, Mathf.Max(0, hit.distance - 0.03f));
                }
                move = move.normalized * distance;
            }
            Vector3 target = Clamp(feet + move);
            origin.position += target - feet;
        }

        public void Constrain(Transform origin, Transform head)
        {
            Vector3 feet = new Vector3(head.position.x, origin.position.y, head.position.z);
            origin.position += Clamp(feet) - feet;
        }
    }
}
