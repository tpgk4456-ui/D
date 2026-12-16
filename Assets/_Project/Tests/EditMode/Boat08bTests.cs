using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using EyesOnTheLight.Boat;
using EyesOnTheLight.EditorTools;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

namespace EyesOnTheLight.Tests
{
    public sealed class Boat08bTests
    {
        [Test]
        public void OneJudgmentStartsBothRowersAndPlayerOarsTogetherAndAllRecover()
        {
            var root = new GameObject("08b stroke test");
            try
            {
                var progress = root.AddComponent<BoatProgress>();
                var rowing = root.AddComponent<SwingRowing>(); rowing.progress = progress;
                DiscipleRower Rower(string name)
                {
                    var host = new GameObject(name); host.transform.SetParent(root.transform, false);
                    var body = new GameObject("Body").transform; body.SetParent(host.transform, false);
                    var arms = new GameObject("Arms and held oar").transform; arms.SetParent(host.transform, false);
                    arms.localPosition = new Vector3(0f, 1.2f, 0f);
                    var rower = host.AddComponent<DiscipleRower>(); rower.torso = body;
                    rower.hipPivot = Vector3.up * 0.65f; rower.Configure(arms, null, rowing);
                    return rower;
                }
                var first = Rower("First"); var second = Rower("Second");
                var oarRoot = new GameObject("Player oar"); oarRoot.transform.SetParent(root.transform, false);
                var oar = oarRoot.AddComponent<Oar>(); oar.Configure(rowing, 1f);
                rowing.Rhythm.Tick(RhythmRowingModel.LeadSeconds);
                Assert.That(rowing.Rhythm.Stroke().Grade, Is.EqualTo(RowingGrade.Perfect));
                Assert.That(first.LastStrokeFrame, Is.EqualTo(Time.frameCount));
                Assert.That(second.LastStrokeFrame, Is.EqualTo(first.LastStrokeFrame));
                Assert.That(first.IsStroking && second.IsStroking, Is.True);
                rowing.Rhythm.Tick(0.16d); first.ApplyStroke(); second.ApplyStroke(); oar.ApplyStroke();
                Assert.That(first.BodyLeanDegrees, Is.EqualTo(18f).Within(0.001f));
                Assert.That(first.ArmPullDegrees, Is.EqualTo(-10f).Within(0.001f));
                Assert.That(second.BodyLeanDegrees, Is.EqualTo(first.BodyLeanDegrees));
                Assert.That(Quaternion.Angle(oar.transform.localRotation, Quaternion.identity), Is.GreaterThan(9f));
                rowing.Rhythm.Tick(0.34d); first.ApplyStroke(); second.ApplyStroke(); oar.ApplyStroke();
                Assert.That(first.BodyLeanDegrees, Is.EqualTo(-12f).Within(0.001f));
                Assert.That(first.ArmPullDegrees, Is.EqualTo(24f).Within(0.001f));
                Assert.That(first.leftArm.localRotation, Is.EqualTo(second.leftArm.localRotation));
                Quaternion held = first.leftArm.localRotation;
                // A second judgment in this beat is off-beat and restarts at the current pose.
                Assert.That(rowing.Rhythm.Stroke().Grade, Is.EqualTo(RowingGrade.OffBeat));
                Assert.That(Quaternion.Angle(first.leftArm.localRotation, held), Is.LessThan(0.001f));
                rowing.Rhythm.Tick(0.81d); first.ApplyStroke(); second.ApplyStroke(); oar.ApplyStroke();
                Assert.That(first.IsStroking || second.IsStroking, Is.False);
                Assert.That(first.BodyLeanDegrees, Is.Zero);
                Assert.That(first.ArmPullDegrees, Is.Zero);
                Assert.That(Quaternion.Angle(first.torso.localRotation, Quaternion.identity), Is.LessThanOrEqualTo(0.5f));
                Assert.That(Quaternion.Angle(oar.transform.localRotation, Quaternion.identity), Is.LessThan(0.001f));
                first.enabled = false;
                first.InvokeLifecycle("OnDisable"); // EditMode does not dispatch MonoBehaviour lifecycle messages.
                Assert.That(Quaternion.Angle(first.torso.localRotation, Quaternion.identity), Is.LessThan(0.001f));
                Assert.That(Vector3.Distance(first.leftArm.localPosition, Vector3.up * 1.2f), Is.LessThan(0.001f));
                rowing.Rhythm.Stroke(); Assert.That(first.IsStroking, Is.False, "Disabled rowers must unsubscribe");
            }
            finally { Object.DestroyImmediate(root); }
        }

        [Test]
        public void SingleMeshRowerIsNeverTransformedTwice()
        {
            var root = new GameObject("Single mesh rower");
            try
            {
                var progress = root.AddComponent<BoatProgress>();
                var rowing = root.AddComponent<SwingRowing>(); rowing.progress = progress;
                var mesh = new GameObject("Combined body arms oar").transform; mesh.SetParent(root.transform, false);
                var rower = root.AddComponent<DiscipleRower>(); rower.torso = mesh;
                rower.Configure(mesh, mesh, rowing);
                rowing.Rhythm.Tick(RhythmRowingModel.LeadSeconds); rowing.Rhythm.Stroke(); rowing.Rhythm.Tick(0.16d);
                rower.ApplyStroke();
                Assert.That(Quaternion.Angle(mesh.localRotation, Quaternion.Euler(18f, 0f, 0f)), Is.LessThan(0.001f));
            }
            finally { Object.DestroyImmediate(root); }
        }

        [TestCase("Boat_Calm", "ae1943a797820c444b871a22784c82a3")]
        [TestCase("Boat_Storm", "6518f0bb7da4a194f9082c51f101564b")]
        public void RepairedFbxPreservesNamesColoursAndEveryExistingPrefabFileId(string name, string guid)
        {
            string path = "Assets/_Project/Art/Models/" + name + ".fbx";
            Assert.That(AssetDatabase.AssetPathToGUID(path), Is.EqualTo(guid));
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            Assert.That(model.name, Is.EqualTo(name));
            Assert.That(model.GetComponentsInChildren<MeshFilter>(), Has.Length.EqualTo(1));
            var hull = model.GetComponentsInChildren<MeshFilter>().Single();
            Assert.That(hull.name, Is.EqualTo("Hull"));
            // Check the source names too; Unity may present a mesh under its owning node's name.
            string fbxNames = System.Text.Encoding.ASCII.GetString(File.ReadAllBytes(path));
            Assert.That(fbxNames, Does.Contain("Hull.001\0\u0001Geometry"));
            Assert.That(fbxNames, Does.Contain("Hull\0\u0001Model"));
            Assert.That(fbxNames, Does.Contain(name + "\0\u0001Model"));
            Assert.That(hull.sharedMesh.HasVertexAttribute(UnityEngine.Rendering.VertexAttribute.Color), Is.True);
            var ids = new HashSet<long>();
            foreach (var asset in AssetDatabase.LoadAllAssetsAtPath(path)
                .Concat(model.GetComponentsInChildren<Transform>(true).SelectMany(t =>
                    new Object[] { t.gameObject }.Concat(t.GetComponents<Component>().Cast<Object>()))))
                if (AssetDatabase.TryGetGUIDAndLocalFileIdentifier(asset, out string _, out long id)) ids.Add(id);
            int references = 0;
            foreach (string prefab in Directory.GetFiles("Assets/_Project/Prefabs", "*.prefab", SearchOption.AllDirectories))
                foreach (Match match in Regex.Matches(File.ReadAllText(prefab), @"fileID: (-?\d+), guid: " + guid))
                {
                    long id = long.Parse(match.Groups[1].Value);
                    if (id == 100100000) continue; // Unity's virtual Model prefab main ID.
                    references++; Assert.That(ids.Contains(id), Is.True, prefab + " lost FBX fileID " + id);
                }
            Assert.That(references, Is.GreaterThan(10));
            var importer = (ModelImporter)AssetImporter.GetAtPath(path);
            Assert.That(importer.globalScale, Is.EqualTo(1f));
            Assert.That(importer.materialImportMode, Is.EqualTo(ModelImporterMaterialImportMode.None));
        }

        [TestCase("Boat_Calm")]
        [TestCase("Boat_Storm")]
        public void StemPostsBlockInsideOutsideAndObliqueRaysAtBothEnds(string name)
        {
            var model = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Art/Models/" + name + ".fbx");
            var instance = Object.Instantiate(model);
            try
            {
                var hull = instance.GetComponentInChildren<MeshFilter>();
                var collider = hull.gameObject.AddComponent<MeshCollider>(); collider.sharedMesh = hull.sharedMesh;
                Physics.SyncTransforms();
                foreach (float z in new[] { -5.15f, 5.25f })
                    foreach (float y in new[] { 0.08f, 0.35f, 0.7f, z > 0f ? 1.2f : 0.9f })
                        foreach (Vector3 offset in new[] { Vector3.forward * Mathf.Sign(z) * 2f,
                            new Vector3(0.9f, 0.15f, Mathf.Sign(z) * 1.4f),
                            new Vector3(-0.9f, 0.15f, Mathf.Sign(z) * 1.4f),
                            new Vector3(0f, 0.2f, -Mathf.Sign(z) * 1.5f) })
                        {
                            Vector3 target = hull.transform.TransformPoint(new Vector3(0f, y, z));
                            Vector3 origin = hull.transform.TransformPoint(new Vector3(0f, y, z) + offset);
                            Assert.That(collider.Raycast(new Ray(origin, (target - origin).normalized), out _, 4f), Is.True,
                                name + " stem ray at " + z + "/" + y + "/" + offset);
                        }
            }
            finally { Object.DestroyImmediate(instance); }
        }

        [Test]
        public void SavedS1HasHeldOarsPillarSelectableSixtyMetreFigureAndClearRhythmCue()
        {
            var previous = EditorSceneManager.GetSceneManagerSetup();
            try
            {
                var scene = EditorSceneManager.OpenScene("Assets/_Project/Scenes/S1_Boat.unity", OpenSceneMode.Single);
                var roots = scene.GetRootGameObjects();
                var rowers = roots.SelectMany(r => r.GetComponentsInChildren<DiscipleRower>(true)).ToArray();
                Assert.That(rowers, Has.Length.EqualTo(2));
                var camera = roots.SelectMany(r => r.GetComponentsInChildren<Camera>(true)).Single(c => c.CompareTag("MainCamera"));
                foreach (var rower in rowers)
                {
                    Assert.That(rower.torso, Is.SameAs(rower.transform.Find("Body")));
                    Assert.That(rower.leftArm, Is.SameAs(rower.transform.Find("Arms")));
                    Assert.That(rower.rightArm, Is.Null, "The integrated Arms mesh already holds the oar");
                    Assert.That(rower.amplitude, Is.EqualTo(30f));
                    Assert.That(rower.leftArm.GetComponent<MeshFilter>().sharedMesh.bounds.size.x, Is.GreaterThan(3f));
                    rower.Configure(rower.leftArm, rower.rightArm, rower.rowing, rower.amplitude);
                }
                var rowing = rowers[0].rowing;
                rowing.Rhythm.Tick(RhythmRowingModel.LeadSeconds); rowing.Rhythm.Stroke();
                Assert.That(rowers[0].LastStrokeFrame, Is.EqualTo(rowers[1].LastStrokeFrame));
                var hud = roots.SelectMany(r => r.GetComponentsInChildren<RhythmRingHud>(true)).Single();
                Rect cue = SceneSnapshot.StoryViewportRect(camera, hud.TargetRing);
                // Test actual mesh bounds at catch, drive and rest from the seated player view.
                foreach (double dt in new[] { 0.16d, 0.34d, 0.31d })
                {
                    rowing.Rhythm.Tick(dt);
                    foreach (var rower in rowers)
                    {
                        rower.ApplyStroke();
                        foreach (var renderer in rower.GetComponentsInChildren<Renderer>())
                        {
                            var b = renderer.bounds;
                            Assert.That(Vector3.Dot(b.center - camera.transform.position, camera.transform.forward) - b.extents.magnitude,
                                Is.GreaterThan(0.25f), "Rowing assembly must stay ahead of the player's near field");
                            // Trace the central cue and its visible rim through the actual posed mesh.
                            var filter = renderer.GetComponent<MeshFilter>();
                            var blocker = renderer.gameObject.AddComponent<MeshCollider>();
                            try
                            {
                                blocker.sharedMesh = filter.sharedMesh;
                                Physics.SyncTransforms();
                                foreach (Vector3 sample in new[] { hud.TargetRing.position,
                                    hud.TargetRing.TransformPoint(new Vector3(-36f, 0f, 0f)),
                                    hud.TargetRing.TransformPoint(new Vector3(36f, 0f, 0f)),
                                    hud.TargetRing.TransformPoint(new Vector3(0f, -36f, 0f)),
                                    hud.TargetRing.TransformPoint(new Vector3(0f, 36f, 0f)) })
                                {
                                    var direction = (sample - camera.transform.position).normalized;
                                    Assert.That(blocker.Raycast(new Ray(camera.transform.position, direction), out _,
                                        Vector3.Distance(sample, camera.transform.position)), Is.False,
                                        rower.name + "/" + renderer.name + " crosses the rhythm cue's sightline");
                                }
                            }
                            finally { Object.DestroyImmediate(blocker); }
                        }
                        Vector3 head = camera.WorldToViewportPoint(rower.transform.Find("Body/Head").position);
                        Assert.That(cue.Contains(new Vector2(head.x, head.y)), Is.False, "Head must not cover rhythm ring");
                    }
                }
                var storm = roots.SelectMany(r => r.GetComponentsInChildren<StormEvents>(true)).Single();
                var target = storm.LightTarget; var visual = target.GetComponent<BoatLightReveal>();
                var column = target.Find("Cream Light Column"); Assert.That(column, Is.Not.Null);
                Assert.That(visual.glow.Contains(column.GetComponent<Renderer>()), Is.True);
                Assert.That(column.GetComponent<Renderer>().sharedMaterial.shader.name, Is.EqualTo("EyesOnTheLight/UnfoggedAdditive"));
                Assert.That(column.localScale.y, Is.EqualTo(18f));
                Assert.That(target.GetComponent<SphereCollider>().radius, Is.GreaterThanOrEqualTo(7.5f));
                Assert.That(visual.figure[0].GetComponentInParent<Transform>(true).lossyScale.x, Is.EqualTo(1.6f).Within(0.001f));
                target.gameObject.SetActive(true);
                Vector3 bearing = Quaternion.AngleAxis(LightRevealModel.BearingDegrees, Vector3.up)
                    * Vector3.ProjectOnPlane(storm.boat.forward, Vector3.up).normalized;
                target.position = storm.boat.position + Vector3.up * 1.7f + bearing * LightRevealModel.StopDistance;
                Physics.SyncTransforms();
                var selectionRay = new Ray(camera.transform.position, (target.position - camera.transform.position).normalized);
                Assert.That(target.GetComponent<SphereCollider>().Raycast(selectionRay, out _, 100f), Is.True);
                Assert.That(camera.farClipPlane, Is.GreaterThan(160f));
                foreach (var ray in roots.SelectMany(r => r.GetComponentsInChildren<XRRayInteractor>(true)))
                    Assert.That(ray.maxRaycastDistance, Is.GreaterThanOrEqualTo(100f));
                Assert.That(LightRevealModel.StopDistance, Is.EqualTo(60f));
            }
            finally
            {
                if (previous.Length > 0 && previous.All(s => !string.IsNullOrEmpty(s.path))) EditorSceneManager.RestoreSceneManagerSetup(previous);
                else EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            }
        }
    }
}
