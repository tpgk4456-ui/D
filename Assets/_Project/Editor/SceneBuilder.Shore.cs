using System;
using System.Collections.Generic;
using System.Linq;
using EyesOnTheLight.Shore;
using Unity.Collections;
using UnityEditor;
using UnityEditor.Events;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Teleportation;
using Object = UnityEngine.Object;

namespace EyesOnTheLight.EditorTools
{
    public static partial class SceneBuilder
    {
        private static ShoreSceneController CreateShore(Rig rig, Palette palette)
        {
            var shift = new Vector3(2f, 0f, -2f);
            var shoreModel = Model("Lakeshore", null, shift, Vector3.zero, 1f, palette);
            foreach (var renderer in shoreModel.GetComponentsInChildren<Renderer>()) renderer.sharedMaterial = palette.shoreLowPoly;
            var hills = Model("Hills", null, shift, Vector3.zero, 1f, palette);
            var scene = new GameObject("Shore Departure Quests").AddComponent<ShoreSceneController>();
            scene.origin = rig.origin.transform;
            scene.head = rig.head;
            scene.leftWrist = rig.left;
            scene.sun = RenderSettings.sun;
            scene.walkArea = CreateSandArea(shoreModel, rig);
            UnityEventTools.AddPersistentListener(scene.walkArea.GetComponent<TeleportationArea>().teleporting, scene.Teleported);
            var sand = scene.walkArea.gameObject;
            CreateShoreMainland(shoreModel, hills, scene.walkArea, palette);
            rig.origin.transform.SetPositionAndRotation(new Vector3(0, ShoreHeight(sand, Vector3.zero), 0), Quaternion.Euler(0, 20, 0));

            // Bring the bow within arm's reach of dry sand while retaining the title composition.
            // Measured against Water_Day: even the end floorboards clear the lake at the bob trough.
            // The keel remains submerged; moving the root keeps hull, sockets and cargo together.
            var boat = Model("Boat_Calm", null, new Vector3(3.5f, 0.23f, 6.2f), new Vector3(0, -67, 0), 0.65f, palette);
            scene.boat = boat.transform;
            var boatBody = boat.AddComponent<Rigidbody>();
            boatBody.isKinematic = true;
            boatBody.useGravity = false;
            var boarding = boat.AddComponent<ShoreBoat>();
            boarding.shore = scene;
            boarding.colliders.Clear();
            CreateShoreBilgeLiner(boat.transform, palette);
            // Use the actual hull, leaving its interior open for basket drops and socket placement.
            foreach (var filter in boat.GetComponentsInChildren<MeshFilter>())
            {
                var collider = filter.gameObject.AddComponent<MeshCollider>();
                collider.sharedMesh = filter.sharedMesh;
                boarding.colliders.Add(collider);
            }
            scene.bow = Child("Bow Mooring Attachment", boat.transform, new Vector3(0, 1.11f, 4.85f)).transform;

            var socketGlow = Halo("S0 Socket Cream", 0.42f, intensity: 1.3f);
            var leftSocket = CreateShoreSocket(scene, boat.transform, new Vector3(-0.55f, 1.13f, 4.05f),
                ShoreItemKind.Oar, "Oar Socket Port", socketGlow);
            var rightSocket = CreateShoreSocket(scene, boat.transform, new Vector3(0.55f, 1.13f, 4.05f),
                ShoreItemKind.Oar, "Oar Socket Starboard", socketGlow);
            var basketSocket = CreateShoreSocket(scene, boat.transform, new Vector3(0, 0.13f, 3.1f),
                ShoreItemKind.Basket, "Basket Socket", socketGlow);
            scene.sockets = new[] { leftSocket, rightSocket, basketSocket };
            var cargo = Child("Basket Hull Trigger", boat.transform, new Vector3(0, 0.55f, 0.2f));
            var cargoCollider = cargo.AddComponent<BoxCollider>();
            cargoCollider.isTrigger = true;
            cargoCollider.size = new Vector3(2.6f, 1.4f, 7.4f);
            cargo.AddComponent<ShoreCargoTrigger>().basketSocket = basketSocket;

            StandingDisciple("Disciple_Standing_B", new Vector3(-1.3f, 0, 5.4f), sand, rig.head, palette);
            StandingDisciple("Disciple_Standing_D", new Vector3(0.2f, 0, 5.4f), sand, rig.head, palette);
            scene.firstOar = ShoreProp(scene, "Oar_Prop", "Oar 1 - Tree", new Vector3(-1.0f, 0, 0.95f),
                new Vector3(68, 25, 0), ShoreItemKind.Oar, sand, palette);
            scene.firstOar.oarId = 0;
            scene.hiddenOar = ShoreProp(scene, "Oar_Prop", "Oar 2 - Under Net", new Vector3(-1.645f, 0, -0.4f),
                new Vector3(0, 90, 0), ShoreItemKind.Oar, sand, palette);
            scene.hiddenOar.oarId = 1;
            scene.hiddenOar.gameObject.SetActive(false);
            scene.net = ShoreProp(scene, "Net_Pile", "Net Pile", new Vector3(-1.25f, 0, -0.4f),
                Vector3.zero, ShoreItemKind.Net, sand, palette);

            var stake = Model("Mooring_Stake", null, new Vector3(-0.15f, 0, 6.5f), Vector3.zero, 1, palette);
            GroundModel(stake, sand);
            scene.stake = stake.transform;
            var postCollider = stake.AddComponent<BoxCollider>();
            postCollider.center = new Vector3(0, 0.4f, 0);
            postCollider.size = new Vector3(0.22f, 0.8f, 0.22f);
            var knot = Model("Mooring_Knot", stake.transform, new Vector3(0, 0.55f, -0.12f), Vector3.zero, 1, palette);
            var knotCollider = knot.AddComponent<SphereCollider>();
            knotCollider.radius = 0.20f;
            var knotBody = knot.AddComponent<Rigidbody>();
            knotBody.isKinematic = true;
            knotBody.useGravity = false;
            scene.knot = knot.AddComponent<ShoreKnot>();
            scene.knot.shore = scene;
            scene.knot.stake = stake.transform;
            scene.knot.throwOnDetach = false;
            scene.knot.trackPosition = scene.knot.trackRotation = false;
            scene.knot.movementType = XRBaseInteractable.MovementType.Kinematic;
            scene.knot.colliders.Clear();
            scene.knot.colliders.Add(knotCollider);
            scene.bowLine = new GameObject("Stake to Bow Rope").AddComponent<LineRenderer>();
            scene.bowLine.sharedMaterial = palette.wood;
            scene.bowLine.startWidth = scene.bowLine.endWidth = 0.025f;
            scene.bowLine.useWorldSpace = true;
            scene.mooring = scene.bowLine.gameObject.AddComponent<ShoreMooringRope>();
            scene.mooring.shore = scene;
            scene.mooring.Step(0f, 0f);

            var groups = new[] { new Vector3(-2.2f, 0, 4.4f), new Vector3(-3.5f, 0, 4.6f),
                new Vector3(-2.4f, 0, 6.1f), new Vector3(-3.7f, 0, 6.3f) };
            for (int group = 0; group < groups.Length; group++)
                for (int level = 0; level < 3; level++)
                {
                    var basket = ShoreProp(scene, "Basket", "Basket " + (group * 3 + level + 1),
                        groups[group], new Vector3(0, group * 27, 0), ShoreItemKind.Basket, sand, palette);
                    float height = RenderBounds(basket.gameObject).size.y;
                    basket.transform.position += Vector3.up * height * level;
                }
            CreateShoreTrunks(shoreModel);
            CreateShoreLookPoints(scene, hills, sand, palette);
            return scene;
        }

        private static void StandingDisciple(string name, Vector3 position, GameObject sand, Transform head, Palette palette)
        {
            var disciple = Model(name, null, position, Vector3.zero, 1, palette);
            Vector3 away = position - head.position;
            away.y = 0;
            disciple.transform.rotation = Quaternion.LookRotation(away, Vector3.up);
            GroundModel(disciple, sand);
            disciple.AddComponent<ShoreDisciple>().head = head;
        }

        private static void CreateShoreBilgeLiner(Transform boat, Palette palette)
        {
            // Boat_Calm has 19mm gaps between its floorboards. A thin dark timber lining under
            // them closes the bilge without filling the open cargo space or changing shared art.
            // Match wooden_boat's inner hull sections at this height (local metres).
            var sections = new[] { new Vector3(-5.15f, 0.14f, 0.97f), new Vector3(-4.38f, 0.98f, 0.80f),
                new Vector3(-3.20f, 1.43f, 0.72f), new Vector3(-1.65f, 1.69f, 0.68f), new Vector3(0, 1.77f, 0.69f),
                new Vector3(1.70f, 1.60f, 0.76f), new Vector3(3.25f, 1.23f, 0.88f),
                new Vector3(4.42f, 0.63f, 1.05f), new Vector3(5.25f, 0.065f, 1.34f) };
            var vertices = new List<Vector3>();
            var triangles = new List<int>();
            foreach (var section in sections)
            {
                float bottom = -0.44f + 0.47f * Mathf.Pow(Mathf.Abs(section.x) / 5.25f, 2f);
                float height = Mathf.Max(-0.05f, bottom + 0.025f);
                float fraction = (height - bottom) / (section.z - bottom);
                float span = fraction <= 0.26f ? Mathf.Lerp(0, 0.61f, fraction / 0.26f)
                    : Mathf.Lerp(0.61f, 0.82f, (fraction - 0.26f) / 0.24f);
                float width = (section.y - 0.052f) * span + 0.012f; // hidden contact inside the hull sides
                vertices.Add(new Vector3(-width, height, section.x));
                vertices.Add(new Vector3(width, height, section.x));
            }
            for (int row = 0; row < sections.Length - 1; row++)
            {
                int a = row * 2;
                triangles.Add(a); triangles.Add(a + 2); triangles.Add(a + 1);
                triangles.Add(a + 1); triangles.Add(a + 2); triangles.Add(a + 3);
            }
            string path = GeneratedFolder + "/S0 Dry Bilge Liner.asset";
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (mesh == null) { mesh = new Mesh { name = "S0 Dry Bilge Liner" }; AssetDatabase.CreateAsset(mesh, path); }
            mesh.Clear(); mesh.SetVertices(vertices); mesh.SetTriangles(triangles, 0);
            mesh.RecalculateNormals(); mesh.RecalculateBounds(); EditorUtility.SetDirty(mesh);
            var liner = Child("S0 Dry Bilge Liner", boat, Vector3.zero);
            liner.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = liner.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = palette.wood;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
        }

        private static void GroundModel(GameObject model, GameObject sand)
        {
            float ground = ShoreHeight(sand, model.transform.position);
            model.transform.position += Vector3.up * (ground - RenderBounds(model).min.y);
        }

        private static ShoreItem ShoreProp(ShoreSceneController scene, string model, string name,
            Vector3 position, Vector3 euler, ShoreItemKind kind, GameObject sand, Palette palette)
        {
            var root = Model(model, null, position, euler, 1, palette);
            root.name = name;
            GroundModel(root, sand);
            // Imported pivot conventions differ: bounds are converted into the prop's own frame.
            var box = root.AddComponent<BoxCollider>();
            Bounds bounds = LocalMeshBounds(root);
            box.center = bounds.center;
            box.size = bounds.size + Vector3.one * 0.025f;
            var body = root.AddComponent<Rigidbody>();
            body.mass = kind == ShoreItemKind.Basket ? 0.6f : 1.2f;
            body.isKinematic = true; // Authored stacks stay put until picked up.
            body.useGravity = false;
            body.linearDamping = 0.6f;
            body.angularDamping = 1.5f;
            body.maxDepenetrationVelocity = 1f;
            body.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;
            var item = root.AddComponent<ShoreItem>();
            item.shore = scene;
            item.kind = kind;
            item.throwOnDetach = false;
            item.forceGravityOnDetach = true;
            item.movementType = XRBaseInteractable.MovementType.Kinematic;
            item.colliders.Clear();
            item.colliders.Add(box);
            return item;
        }

        private static Bounds LocalMeshBounds(GameObject model)
        {
            var bounds = new Bounds();
            bool first = true;
            foreach (var filter in model.GetComponentsInChildren<MeshFilter>(true))
            {
                var b = filter.sharedMesh.bounds;
                for (int x = -1; x <= 1; x += 2)
                    for (int y = -1; y <= 1; y += 2)
                        for (int z = -1; z <= 1; z += 2)
                        {
                            Vector3 point = model.transform.InverseTransformPoint(filter.transform.TransformPoint(
                                b.center + Vector3.Scale(b.extents, new Vector3(x, y, z))));
                            if (first) { bounds = new Bounds(point, Vector3.zero); first = false; }
                            else bounds.Encapsulate(point);
                        }
            }
            return bounds;
        }

        private static ShoreSocket CreateShoreSocket(ShoreSceneController scene, Transform boat, Vector3 position,
            ShoreItemKind kind, string name, Material glowMaterial)
        {
            var root = Child(name, boat, position);
            var trigger = root.AddComponent<SphereCollider>();
            trigger.radius = 0.75f;
            trigger.isTrigger = true;
            var socket = root.AddComponent<ShoreSocket>();
            socket.shore = scene;
            socket.accepts = kind;
            socket.showInteractableHoverMeshes = false;
            socket.hoverSocketSnapping = false;
            socket.attachTransform = Child("Placement", root.transform, Vector3.zero).transform;
            if (kind == ShoreItemKind.Oar) socket.attachTransform.localPosition = new Vector3(0, -0.22f, -1.25f);
            // Oars rest lengthwise along the gunwales; baskets keep their base pivot.
            socket.attachTransform.localRotation = Quaternion.identity;
            var quad = Primitive("Soft Cream Socket Glow", PrimitiveType.Quad, root.transform,
                Vector3.down * 0.025f, kind == ShoreItemKind.Oar ? new Vector3(0.45f, 3.3f, 1) : new Vector3(1.2f, 1.2f, 1),
                glowMaterial, false);
            quad.transform.localRotation = Quaternion.Euler(90, 0, 0);
            quad.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
            socket.glow = quad;
            return socket;
        }

        // The sand, trees and rocks are joined into one FBX. Extract only the original sand-colour
        // upward faces, clip them to the play bounds and dry waterline, and save a stable mesh asset.
        // This preserves the authored triangle heights without teleporting onto foliage/rocks/water.
        private static ShoreWalkArea CreateSandArea(GameObject model, Rig rig)
        {
            var vertices = new List<Vector3>();
            var triangles = new List<int>();
            var weld = new Dictionary<Vector3Int, int>();
            var colors = new[] { "#D9B27A", "#E3BC83", "#CCA36B", "#DDB67B", "#CBA36F" }
                .Select(hex => { ColorUtility.TryParseHtmlString(hex, out var value); return value; }).ToArray();
            foreach (var filter in model.GetComponentsInChildren<MeshFilter>())
            {
                using var read = MeshUtility.AcquireReadOnlyMeshData(filter.sharedMesh);
                var data = read[0];
                using var points = new NativeArray<Vector3>(data.vertexCount, Allocator.Temp);
                using var vertexColors = new NativeArray<Color>(data.vertexCount, Allocator.Temp);
                data.GetVertices(points);
                data.GetColors(vertexColors);
                for (int sub = 0; sub < data.subMeshCount; sub++)
                {
                    using var indices = new NativeArray<int>(data.GetSubMesh(sub).indexCount, Allocator.Temp);
                    data.GetIndices(indices, sub);
                    for (int i = 0; i < indices.Length; i += 3)
                    {
                        int a = indices[i], b = indices[i + 1], c = indices[i + 2];
                        if (!SandColor(vertexColors[a], colors) || !SandColor(vertexColors[b], colors) || !SandColor(vertexColors[c], colors)) continue;
                        var polygon = new List<Vector3> { filter.transform.TransformPoint(points[a]),
                            filter.transform.TransformPoint(points[b]), filter.transform.TransformPoint(points[c]) };
                        if (polygon.Any(p => p.y > 0.8f) || Vector3.Cross(polygon[1] - polygon[0], polygon[2] - polygon[0]).normalized.y < 0.8f) continue;
                        polygon = ClipSand(polygon, p => p.x + 13.5f);
                        polygon = ClipSand(polygon, p => 1.2f - p.x);
                        polygon = ClipSand(polygon, p => p.z + 5.8f);
                        polygon = ClipSand(polygon, p => 10f - p.z);
                        polygon = ClipSand(polygon, p => p.y - 0.035f);
                        for (int j = 1; j + 1 < polygon.Count; j++)
                        {
                            int first = Vertex(polygon[0]), second = Vertex(polygon[j]), third = Vertex(polygon[j + 1]);
                            if (first == second || second == third || third == first) continue;
                            triangles.Add(first); triangles.Add(second); triangles.Add(third);
                        }
                    }
                }
            }
            if (triangles.Count == 0) throw new InvalidOperationException("Lakeshore contains no dry sand triangles.");
            string path = GeneratedFolder + "/S0 Sand Walk Surface.asset";
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (mesh == null) { mesh = new Mesh { name = "S0 Dry Sand Only" }; AssetDatabase.CreateAsset(mesh, path); }
            mesh.Clear(); mesh.SetVertices(vertices); mesh.SetTriangles(triangles, 0); mesh.RecalculateBounds();
            EditorUtility.SetDirty(mesh);
            var root = new GameObject("Sand Teleport Area");
            root.AddComponent<MeshFilter>().sharedMesh = mesh; // Deliberately no renderer.
            var collider = root.AddComponent<MeshCollider>();
            collider.sharedMesh = mesh;
            var area = root.AddComponent<TeleportationArea>();
            area.colliders.Clear(); area.colliders.Add(collider);
            area.teleportationProvider = rig.origin.GetComponentInChildren<TeleportationProvider>(true);
            area.matchOrientation = MatchOrientation.WorldSpaceUp;
            area.teleportTrigger = BaseTeleportationInteractable.TeleportTrigger.OnSelectExited;
            area.interactionLayers = InteractionLayerMask.GetMask("Teleport");
            if (area.interactionLayers.value == 0) throw new InvalidOperationException("Starter Assets Teleport interaction layer is missing.");
            var walk = root.AddComponent<ShoreWalkArea>();
            walk.sand = collider;
            CreateSandBoundaries(vertices, triangles);
            return walk;

            int Vertex(Vector3 point)
            {
                var key = Vector3Int.RoundToInt(point * 10000f);
                if (weld.TryGetValue(key, out int index)) return index;
                index = vertices.Count; weld.Add(key, index); vertices.Add(point); return index;
            }
        }

        private static bool SandColor(Color color, Color[] palette) => palette.Any(value =>
            ColorDistance(color, value) < 0.025f || ColorDistance(color, value.linear) < 0.025f);
        private static float ColorDistance(Color a, Color b) => Mathf.Max(Mathf.Abs(a.r - b.r), Mathf.Abs(a.g - b.g), Mathf.Abs(a.b - b.b));

        private static List<Vector3> ClipSand(List<Vector3> input, Func<Vector3, float> signedDistance)
        {
            var result = new List<Vector3>();
            if (input.Count == 0) return result;
            Vector3 previous = input[input.Count - 1];
            float before = signedDistance(previous);
            foreach (Vector3 current in input)
            {
                float after = signedDistance(current);
                if ((before >= 0) != (after >= 0)) result.Add(Vector3.Lerp(previous, current, before / (before - after)));
                if (after >= 0) result.Add(current);
                previous = current; before = after;
            }
            return result;
        }

        private static void CreateSandBoundaries(List<Vector3> vertices, List<int> triangles)
        {
            var edges = new Dictionary<(int, int), int>();
            for (int i = 0; i < triangles.Count; i += 3)
                for (int edge = 0; edge < 3; edge++)
                {
                    int a = triangles[i + edge], b = triangles[i + (edge + 1) % 3];
                    var key = a < b ? (a, b) : (b, a);
                    edges.TryGetValue(key, out int count); edges[key] = count + 1;
                }
            var root = new GameObject("Shore Boundary Colliders").transform;
            foreach (var pair in edges.Where(pair => pair.Value == 1))
            {
                Vector3 a = vertices[pair.Key.Item1], b = vertices[pair.Key.Item2];
                Vector3 delta = b - a; delta.y = 0;
                if (delta.magnitude < 0.02f) continue;
                var wall = Child("Invisible Bank Boundary", root, (a + b) * 0.5f + Vector3.up * 1.3f);
                wall.transform.rotation = Quaternion.LookRotation(delta);
                wall.AddComponent<BoxCollider>().size = new Vector3(0.12f, 2.6f, delta.magnitude + 0.02f);
            }
        }

        private static void CreateShoreTrunks(GameObject shoreModel)
        {
            var anchors = shoreModel.GetComponentsInChildren<Transform>()
                .Where(t => t.name.StartsWith("S0_Trunk_", StringComparison.Ordinal)).ToArray();
            if (anchors.Length != 8) throw new InvalidOperationException("Re-export Lakeshore with its eight S0 trunk anchors.");
            foreach (var anchor in anchors)
            {
                // plant_tree's trunk extends from -0.18 to 0.77, radius 0.115, before anchor scale.
                var capsule = anchor.gameObject.AddComponent<CapsuleCollider>();
                capsule.center = Vector3.up * 0.295f;
                capsule.radius = 0.115f;
                capsule.height = 0.95f;
            }
        }

        private static void CreateShoreLookPoints(ShoreSceneController scene, GameObject hills, GameObject sand, Palette palette)
        {
            var crowd = Model("Crowd", null, new Vector3(-13, 0, 56.5f), Vector3.zero, 1, palette);
            GroundModel(crowd, hills);
            var crowdMotion = crowd.AddComponent<ShorePathMotion>();
            crowdMotion.shore = scene; crowdMotion.loop = true;
            crowdMotion.localForward = Vector3.right;
            crowdMotion.path = HillPath(hills, new Vector3(-13, 0, 56.5f), new Vector3(-5, 0, 57.5f), crowd.transform.position.y - ShoreHeight(hills, crowd.transform.position));
            var light = Model("Jesus_Standing", null, new Vector3(18, 0, 90), Vector3.zero, 0.55f, palette);
            light.name = "Distant Mountain Prayer Light";
            foreach (var renderer in light.GetComponentsInChildren<Renderer>()) renderer.sharedMaterial = palette.jesus;
            GroundModel(light, hills);
            GlowQuad("Small Mountain Halo", light.transform, new Vector3(0, 1.5f, 0), new Vector3(2.6f, 2.6f, 1), palette.haloNear, false);
            var climb = light.AddComponent<ShorePathMotion>();
            climb.shore = scene; climb.speed = 0.10f;
            climb.localForward = Vector3.back;
            climb.path = HillPath(hills, new Vector3(18, 0, 90), new Vector3(21, 0, 95), light.transform.position.y - ShoreHeight(hills, light.transform.position));
            var clouds = new GameObject("Low Clouds Over Far Hills").transform;
            clouds.position = new Vector3(24, 14, 82);
            AddLookPoint("Hill Look Spot", new Vector3(-8, 0, 5), crowd.transform, "S0_30", false);
            AddLookPoint("Mountain Look Spot", new Vector3(-10, 0, -2), light.transform, "S0_31", false);
            AddLookPoint("Waterline Look Spot", new Vector3(0, 0, 4.5f), clouds, "S0_32", true);

            void AddLookPoint(string name, Vector3 position, Transform target, string bark, bool info)
            {
                position.y = ShoreHeight(sand, position);
                var point = new GameObject(name).AddComponent<ShoreLookPoint>();
                point.transform.position = position;
                point.shore = scene; point.viewTarget = target; point.barkId = bark; point.galileeCard = info;
            }
        }

        private static Vector3[] HillPath(GameObject hills, Vector3 start, Vector3 end, float pivotOffset)
        {
            return Enumerable.Range(0, 9).Select(i =>
            {
                Vector3 point = Vector3.Lerp(start, end, i / 8f);
                point.y = ShoreHeight(hills, point) + pivotOffset;
                return point;
            }).ToArray();
        }
    }
}
