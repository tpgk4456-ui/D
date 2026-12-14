using System.Collections.Generic;
using System.Linq;
using EyesOnTheLight.EditorTools;
using EyesOnTheLight.Shore;
using NUnit.Framework;
using Unity.Collections;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace EyesOnTheLight.Tests
{
    public sealed class ShorePlaytestFixTests
    {
        private SceneSetup[] previous;
        private ShoreSceneController shore;
        private T[] All<T>() where T : Component => SceneManager.GetActiveScene().GetRootGameObjects()
            .SelectMany(root => root.GetComponentsInChildren<T>(true)).ToArray();

        [SetUp]
        public void OpenShore()
        {
            previous = EditorSceneManager.GetSceneManagerSetup();
            EditorSceneManager.OpenScene(SceneBuilder.ScenePaths[0], OpenSceneMode.Single);
            shore = All<ShoreSceneController>().Single();
            Physics.SyncTransforms();
        }

        [TearDown]
        public void Restore()
        {
            if (previous != null && previous.Length > 0 && previous.All(s => !string.IsNullOrEmpty(s.path)))
                EditorSceneManager.RestoreSceneManagerSetup(previous);
            else EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        }

        [Test]
        public void IdyllicTrunksRetainAnchorsAndClearEveryQuestApproach()
        {
            var model = All<Transform>().Single(t => t.name == "Lakeshore");
            var anchors = model.GetComponentsInChildren<Transform>(true).Where(t => t.name.StartsWith("S0_Trunk_")).ToArray();
            Assert.That(anchors.Length, Is.EqualTo(8));
            var colliders = model.GetComponentsInChildren<CapsuleCollider>(true);
            Assert.That(colliders.Length, Is.EqualTo(8), "The eight gameplay trunks must still block walking");
            Assert.That(model.GetComponentsInChildren<MeshRenderer>().Length, Is.EqualTo(1), "Keep one shore draw call");
            var background = All<Transform>().Single(t => t.name == "S0 Background");
            Assert.That(background.GetComponentsInChildren<Collider>(true).Where(c => !(c is TerrainCollider)), Is.Empty);
            var trunks = anchors.Select(anchor => background.Find(anchor.name + " - Idyllic Tree")).ToArray();
            Assert.That(trunks.All(t => t != null), Is.True, "Every original trunk anchor gets its Idyllic replacement");
            var approaches = All<ShoreItem>().Select(ItemBounds).ToList();
            approaches.Add(new Bounds(shore.origin.position, Vector3.zero));
            approaches.Add(new Bounds(shore.knot.AttachPoint, Vector3.zero));
            approaches.Add(new Bounds(shore.walkArea.Clamp(shore.bow.position), Vector3.zero));
            approaches.AddRange(All<ShoreDisciple>().Select(d => new Bounds(d.transform.position, Vector3.one * 0.6f)));
            // Include the moved net's full footprint, not only its initial pile.
            var netBounds = ItemBounds(shore.net);
            netBounds.center += new Vector3(-1.7f, 0f, -0.3f);
            approaches.Add(netBounds);
            for (int i = 0; i < trunks.Length; i++)
            {
                var trunk = trunks[i];
                Assert.That(AssetDatabase.GetAssetPath(PrefabUtility.GetCorrespondingObjectFromOriginalSource(trunk.gameObject)),
                    Does.StartWith("Assets/Idyllic Fantasy Nature/Prefabs/"));
                Assert.That(Vector2.Distance(new Vector2(trunk.position.x, trunk.position.z),
                    new Vector2(anchors[i].position.x, anchors[i].position.z)), Is.LessThan(0.001f));
                Assert.That(trunk.GetComponentsInChildren<Renderer>(true), Is.Not.Empty);
                var collider = anchors[i].GetComponent<CapsuleCollider>();
                Assert.That(collider, Is.Not.Null, anchors[i].name);
                Assert.That(collider.enabled && !collider.isTrigger, Is.True);
                Assert.That(collider.direction, Is.EqualTo(1));
                Vector3 center = collider.transform.TransformPoint(collider.center);
                float radius = collider.radius * Mathf.Max(Mathf.Abs(collider.transform.lossyScale.x), Mathf.Abs(collider.transform.lossyScale.z));
                float height = collider.height * Mathf.Abs(collider.transform.lossyScale.y);
                Assert.That(height, Is.EqualTo(1f).Within(0.001f));
                Assert.That(Vector2.Distance(new Vector2(center.x, center.z),
                    new Vector2(anchors[i].position.x, anchors[i].position.z)), Is.LessThan(0.001f));
                float floor = trunk.GetComponentsInChildren<Renderer>(true).Min(r => r.bounds.min.y);
                Assert.That(center.y - height * 0.5f, Is.EqualTo(floor).Within(0.005f));
                float meshRadius = 0;
                int baseVertices = 0;
                foreach (var filter in trunk.GetComponentsInChildren<MeshFilter>(true))
                {
                    using var read = MeshUtility.AcquireReadOnlyMeshData(filter.sharedMesh);
                    using var points = new NativeArray<Vector3>(read[0].vertexCount, Allocator.Temp);
                    read[0].GetVertices(points);
                    foreach (var vertex in points)
                    {
                        var point = filter.transform.TransformPoint(vertex);
                        if (point.y > floor + 0.35f) continue;
                        baseVertices++;
                        meshRadius = Mathf.Max(meshRadius, Vector2.Distance(new Vector2(point.x, point.z), new Vector2(center.x, center.z)));
                    }
                }
                Assert.That(baseVertices, Is.GreaterThan(6), "Measure actual Idyllic trunk geometry across its LODs");
                Assert.That(radius, Is.EqualTo(meshRadius).Within(0.005f), "Collider follows the replacement trunk base");
                Assert.That(radius, Is.LessThanOrEqualTo(0.115f * Mathf.Abs(anchors[i].lossyScale.x) + 0.005f), "Retain original gameplay footprint");
                foreach (var approach in approaches)
                {
                    Vector3 point = approach.ClosestPoint(new Vector3(center.x, approach.center.y, center.z));
                    Assert.That(Vector3.ProjectOnPlane(point - center, Vector3.up).magnitude - radius,
                        Is.GreaterThanOrEqualTo(1.25f), trunk.name + " at " + approach.center);
                }
            }
            // Sweep a 1.5m tree-free lane; then verify an actual capsule route on dry sand
            // around solid props and bank boundaries. Includes inactive oar 2 under the net.
            var targets = All<ShoreItem>().Select(item => item.transform.position).ToList();
            targets.Add(shore.knot.AttachPoint);
            targets.Add(shore.walkArea.Clamp(shore.bow.position));
            foreach (var target in targets) AssertLaneTo(target, colliders);
            var reachable = ReachableSand();
            foreach (var target in targets)
                Assert.That(reachable.Any(p => Vector3.ProjectOnPlane(p - target, Vector3.up).magnitude < 1.25f),
                    Is.True, "Dry capsule route into arm's reach of " + target);
        }

        private void AssertLaneTo(Vector3 target, CapsuleCollider[] trunks)
        {
            Vector3 start = shore.origin.position;
            Vector3 end = shore.walkArea.Clamp(target);
            Vector3 delta = Vector3.ProjectOnPlane(end - start, Vector3.up);
            var hits = Physics.SphereCastAll(start + Vector3.up, 0.75f, delta.normalized, delta.magnitude,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            Assert.That(hits.Any(hit => trunks.Contains(hit.collider)),
                Is.False, "1.5m tree-free lane to " + target);
        }

        private static Bounds ItemBounds(ShoreItem item)
        {
            // Collider.bounds is empty for the covered/inactive second oar.
            var box = item.GetComponent<BoxCollider>();
            var result = new Bounds(item.transform.TransformPoint(box.center), Vector3.zero);
            for (int x = -1; x <= 1; x += 2)
                for (int y = -1; y <= 1; y += 2)
                    for (int z = -1; z <= 1; z += 2)
                        result.Encapsulate(item.transform.TransformPoint(box.center + Vector3.Scale(box.size * 0.5f, new Vector3(x, y, z))));
            return result;
        }

        private List<Vector3> ReachableSand()
        {
            var positions = new List<Vector3>();
            var seen = new HashSet<Vector2Int>();
            var queue = new Queue<Vector2Int>();
            queue.Enqueue(Vector2Int.zero);
            seen.Add(Vector2Int.zero);
            while (queue.Count > 0)
            {
                Vector2Int cell = queue.Dequeue();
                Vector3 point = shore.origin.position + new Vector3(cell.x * 0.35f, 0, cell.y * 0.35f);
                if (!shore.walkArea.TryGround(point, out var ground)) continue;
                positions.Add(ground);
                foreach (var direction in new[] { Vector2Int.left, Vector2Int.right, Vector2Int.up, Vector2Int.down })
                {
                    Vector2Int next = cell + direction;
                    if (seen.Contains(next) || Mathf.Abs(next.x) > 40 || Mathf.Abs(next.y) > 30) continue;
                    Vector3 move = new Vector3(direction.x, 0, direction.y) * 0.35f;
                    var hits = Physics.CapsuleCastAll(ground + Vector3.up * 0.3f, ground + Vector3.up * 1.35f,
                        0.22f, move.normalized, move.magnitude + 0.03f,
                        Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
                    bool blocked = hits.Any(hit => hit.collider != shore.walkArea.sand
                        && !hit.collider.transform.IsChildOf(shore.origin)
                        && !(hit.distance <= 0f && hit.point == Vector3.zero));
                    if (blocked) continue;
                    seen.Add(next);
                    queue.Enqueue(next);
                }
            }
            return positions;
        }

        [Test]
        public void InteriorFloorOccludesActualLakeThroughoutBobDriftAndPullJolts()
        {
            var temporary = new List<GameObject>();
            var waters = new List<MeshCollider>();
            foreach (var filter in All<MeshFilter>().Where(f => f.transform.root.name.StartsWith("Water (")))
            {
                var copy = new GameObject("S0 water measurement");
                temporary.Add(copy);
                copy.transform.SetPositionAndRotation(filter.transform.position, filter.transform.rotation);
                copy.transform.localScale = filter.transform.lossyScale;
                var collider = copy.AddComponent<MeshCollider>();
                collider.sharedMesh = filter.sharedMesh;
                waters.Add(collider);
            }
            Assert.That(waters, Is.Not.Empty);
            var hull = shore.boat.GetComponent<ShoreBoat>();
            Assert.That(shore.boat.Find("S0 Dry Bilge Liner"), Is.Not.Null, "Cover gaps between original floorboards");
            var home = shore.boat.position;
            int samples = 0;
            try
            {
                foreach (float bob in new[] { -ShoreMooringRope.BoatBob, ShoreMooringRope.BoatBob })
                    foreach (float drift in new[] { -ShoreMooringRope.MaxBowJolt, 0.3f + ShoreMooringRope.MaxBowJolt })
                        foreach (float joltZ in new[] { -ShoreMooringRope.MaxBowJolt, ShoreMooringRope.MaxBowJolt })
                        {
                            shore.boat.position = home + new Vector3(drift, bob, joltZ);
                            Physics.SyncTransforms();
                            var xSamples = Enumerable.Range(-10, 21).Select(x => x * 0.1f)
                                .Concat(Enumerable.Range(-3, 6).Select(x => (x + 0.5f) * 0.305f));
                            foreach (float x in xSamples)
                                for (int z = -46; z <= 46; z += 2)
                                {
                                    Vector3 from = shore.boat.TransformPoint(new Vector3(x, 0.25f, z * 0.1f));
                                    float floor = float.NegativeInfinity;
                                    foreach (var collider in hull.colliders)
                                        if (collider.Raycast(new Ray(from, Vector3.down), out var hit, 2f)) floor = Mathf.Max(floor, hit.point.y);
                                    if (float.IsNegativeInfinity(floor)) continue;
                                    float lake = float.NegativeInfinity;
                                    foreach (var water in waters)
                                        if (water.Raycast(new Ray(new Vector3(from.x, 3f, from.z), Vector3.down), out var hit, 6f))
                                            lake = Mathf.Max(lake, hit.point.y);
                                    Assert.That(float.IsNegativeInfinity(lake), Is.False);
                                    Assert.That(floor - lake, Is.GreaterThan(0.025f), "Interior floor clearance at " + from);
                                    samples++;
                                }
                            Assert.That(hull.colliders.Min(c => c.bounds.min.y), Is.LessThan(-0.05f), "Keel stays immersed");
                        }
                Assert.That(samples, Is.GreaterThan(2000));
                Assert.That(shore.sockets.All(s => s.transform.IsChildOf(shore.boat)), Is.True);
                Assert.That(shore.boat.GetComponentInChildren<ShoreCargoTrigger>(), Is.Not.Null);
            }
            finally
            {
                shore.boat.position = home;
                foreach (var copy in temporary) Object.DestroyImmediate(copy);
            }
        }

        [Test]
        public void RopeFollowsKnotStraightensThinsAndSpringsWithoutChangingTheQuest()
        {
            var rope = shore.mooring;
            Assert.That(rope, Is.Not.Null);
            rope.Step(0f, 0f);
            var rest = shore.knot.transform.position;
            float relaxedSag = rope.Sag, relaxedLength = rope.RopeLength, relaxedWidth = shore.bowLine.startWidth;
            shore.knot.transform.position = rest + shore.knot.Outward * 0.4f;
            rope.Step(0.016f, 1f);
            Assert.That(Vector3.Distance(shore.bowLine.GetPosition(0), shore.knot.AttachPoint), Is.LessThan(0.00001f));
            Assert.That(Vector3.Distance(shore.bowLine.GetPosition(15), shore.bow.position), Is.LessThan(0.00001f));
            Assert.That(rope.Sag, Is.LessThan(relaxedSag * 0.4f));
            Assert.That(rope.RopeLength, Is.GreaterThan(relaxedLength + 0.1f));
            Assert.That(shore.bowLine.startWidth, Is.LessThan(relaxedWidth));
            var boatHome = shore.boat.position;
            rope.JoltToward(shore.knot.AttachPoint);
            rope.Step(0.05f, 1.05f);
            Assert.That(Vector3.Dot(shore.boat.position - boatHome, shore.knot.AttachPoint - shore.bow.position), Is.GreaterThan(0f));
            shore.knot.transform.position = rest;
            rope.Step(0.016f, 1.066f);
            float energy = SidewaysDeviation(shore.bowLine, rest, shore.bow.position);
            Assert.That(energy, Is.GreaterThan(0.0001f), "Release/re-arm excites a visible transverse spring");
            for (int i = 0; i < 300; i++) rope.Step(0.01f, 1.066f + i * 0.01f);
            Assert.That(SidewaysDeviation(shore.bowLine, rest, shore.bow.position), Is.LessThan(energy * 0.05f));
            Assert.That(Vector3.Distance(shore.boat.position, boatHome), Is.LessThan(0.001f));
            Assert.That(shore.State.KnotPulls, Is.Zero, "Visual stepping cannot award a quest pull");
        }

        private static float SidewaysDeviation(LineRenderer line, Vector3 start, Vector3 end)
        {
            Vector3 side = Vector3.Cross(end - start, Vector3.up).normalized;
            return Enumerable.Range(1, line.positionCount - 2).Max(i => Mathf.Abs(Vector3.Dot(line.GetPosition(i) - start, side)));
        }
    }
}
