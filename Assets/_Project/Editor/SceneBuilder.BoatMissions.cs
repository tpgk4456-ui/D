using EyesOnTheLight.Boat;
using EyesOnTheLight.Flow;
using EyesOnTheLight.Obstacles;
using UnityEditor;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace EyesOnTheLight.EditorTools
{
    public static partial class SceneBuilder
    {
        private static void CreateBoatMissions(Transform boat, Rig rig, BoatProgress progress, StormEvents storm, Palette palette)
        {
            var barrel = Child("Rolling Barrel Controller", boat, Vector3.zero).AddComponent<RollingBarrel>();
            barrel.boat = boat;
            barrel.head = rig.head;
            barrel.pose = rig.pose;
            barrel.progress = progress;
            barrel.rocker = boat.GetComponent<BoatRocker>();
            var rolling = Child("Loose Barrel", boat, new Vector3(0.8f, 0.34f, -1.8f));
            barrel.visual = rolling.transform;
            var art = Model("Barrel", rolling.transform, Vector3.zero, new Vector3(0, 0, 90), 0.6f, palette);
            Bounds bounds = RenderBounds(art);
            art.transform.position += rolling.transform.position - bounds.center;
            var collider = rolling.AddComponent<SphereCollider>();
            collider.radius = 0.3f;
            collider.isTrigger = true;
            var body = rolling.AddComponent<Rigidbody>();
            body.isKinematic = true; body.useGravity = false;
            body.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;
            rolling.AddComponent<BarrelContact>().barrel = barrel;
            barrel.rollingAudio = GameAudio.Source(rolling, GameAudio.Clip("barrel_roll"), true, GameAudio.WarningVolume, true);
            barrel.indicator = barrel.gameObject.AddComponent<ThreatIndicator>();
            barrel.indicator.head = rig.head;
            barrel.indicator.threat = rolling.transform;
            barrel.indicator.lightTarget = storm.LightTarget;
            barrel.indicator.tint = new Color(0.9f, 0.55f, 0.25f);
            rolling.SetActive(false);
            foreach (Transform hand in new[] { rig.left, rig.right })
            {
                var contact = Child("Barrel Hand Blocker", hand, Vector3.zero).AddComponent<HandDeflector>();
                contact.Configure(rig.origin.CameraFloorOffsetObject.transform);
            }

            var bailing = Child("Bailing Mission", boat, Vector3.zero).AddComponent<BailingController>();
            bailing.boat = boat; bailing.progress = progress;
            bailing.head = rig.head; bailing.rightHand = rig.right;
            // Taper the water to the authored hull stations so it never protrudes at bow/stern.
            bailing.water = Child("Water Inside Hull", boat, new Vector3(0, 0.09f, 0)).transform;
            const string waterPath = GeneratedFolder + "/Bailing Water.asset";
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(waterPath);
            if (mesh == null) { mesh = new Mesh { name = "Hull Interior Water" }; AssetDatabase.CreateAsset(mesh, waterPath); }
            mesh.Clear();
            float[] stations = { -4.55f, -3.1f, 0f, 3.1f, 4.2f };
            float[] widths = { 0.36f, 0.88f, 1.12f, 0.82f, 0.3f };
            var vertices = new Vector3[10]; var triangles = new int[24];
            for (int i = 0; i < 5; i++)
            {
                vertices[i * 2] = new Vector3(-widths[i], 0, stations[i]);
                vertices[i * 2 + 1] = new Vector3(widths[i], 0, stations[i]);
                if (i == 4) continue;
                int a = i * 2, t = i * 6;
                triangles[t] = a; triangles[t + 1] = a + 2; triangles[t + 2] = a + 1;
                triangles[t + 3] = a + 1; triangles[t + 4] = a + 2; triangles[t + 5] = a + 3;
            }
            mesh.vertices = vertices; mesh.triangles = triangles; mesh.RecalculateNormals(); mesh.RecalculateBounds();
            EditorUtility.SetDirty(mesh);
            bailing.water.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
            bailing.water.gameObject.AddComponent<MeshRenderer>().sharedMaterial = palette.water;
            bailing.water.gameObject.SetActive(false);
            var scoop = Child("Wooden Bailing Bucket", boat, new Vector3(0.55f, 0.12f, -3.5f));
            bailing.scoop = scoop.transform;
            // The rim stays above the initial flood surface while the base rests on the floor.
            scoop.transform.localScale = Vector3.one * 1.35f;
            CreateBucketArt(scoop.transform, palette);
            var outline = Child("Bucket Mission Outline", scoop.transform, Vector3.zero).AddComponent<LineRenderer>();
            outline.useWorldSpace = false; outline.loop = true; outline.positionCount = 12;
            outline.widthMultiplier = 0.012f;
            outline.sharedMaterial = Material("Bucket Outline Glow", "EyesOnTheLight/UnfoggedAdditive", new Color(1f, 0.8f, 0.4f, 0.6f));
            outline.sharedMaterial.SetFloat("_VertexColor", 1f);
            for (int i = 0; i < 12; i++) outline.SetPosition(i, Ring(i * Mathf.PI * 2f / 12, 0.194f, 0.325f));
            outline.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            outline.receiveShadows = false; outline.enabled = false;
            bailing.bucketOutline = outline;
            bailing.scoopWater = Primitive("Water In Bucket", PrimitiveType.Cylinder, scoop.transform, new Vector3(0, 0.27f, 0),
                new Vector3(0.31f, 0.006f, 0.31f), palette.water, false).transform;
            bailing.scoopWater.gameObject.SetActive(false);
            var scoopCollider = scoop.AddComponent<BoxCollider>();
            scoopCollider.size = new Vector3(0.4f, 0.52f, 0.4f);
            scoopCollider.center = new Vector3(0, 0.25f, 0);
            var scoopBody = scoop.AddComponent<Rigidbody>();
            scoopBody.isKinematic = true; scoopBody.useGravity = false;
            bailing.grab = scoop.AddComponent<XRGrabInteractable>();
            bailing.grab.throwOnDetach = false;
            bailing.grab.movementType = UnityEngine.XR.Interaction.Toolkit.Interactables.XRBaseInteractable.MovementType.Kinematic;
            bailing.grab.attachTransform = Child("Bucket Grip", scoop.transform, new Vector3(0f, 0.49f, 0f)).transform;
            bailing.grab.colliders.Add(scoopCollider);

            var spray = Child("Bailing Spray", boat, Vector3.zero).AddComponent<ParticleSystem>();
            spray.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = spray.main;
            main.playOnAwake = false; main.loop = false;
            main.startLifetime = 0.5f; main.startSpeed = 1.5f; main.startSize = 0.045f;
            main.startColor = new Color(0.5f, 0.8f, 1f, 0.8f);
            main.gravityModifier = 0.8f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            var emission = spray.emission; emission.enabled = false;
            spray.GetComponent<ParticleSystemRenderer>().sharedMaterial = palette.rain;
            bailing.splash = spray;
        }
    }
}
