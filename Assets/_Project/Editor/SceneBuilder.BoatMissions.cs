using EyesOnTheLight.Boat;
using EyesOnTheLight.Flow;
using EyesOnTheLight.Obstacles;
using UnityEngine;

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

            var balance = Child("Boat Balance Mission", boat, Vector3.zero).AddComponent<BalanceController>();
            balance.boat = boat; balance.progress = progress; balance.head = rig.head;
            balance.trackingSpace = rig.origin.CameraFloorOffsetObject.transform;
            balance.rocker = boat.GetComponent<BoatRocker>();
            balance.rocker.balance = balance; balance.rocker.progress = progress;
            balance.rocker.stableRig = rig.origin.transform;
            barrel.balance = balance;
            storm.balance = balance;
            var gauge = Child("Balance Gauge", boat, new Vector3(0f, 1.15f, -2.35f)).transform;
            balance.gauge = gauge;
            var dark = Material("Balance Dark", "Universal Render Pipeline/Unlit", new Color(0.035f, 0.055f, 0.08f));
            var safe = Material("Balance Safe", "Universal Render Pipeline/Unlit", new Color(0.25f, 0.65f, 0.48f));
            var gold = Material("Balance Needle", "Universal Render Pipeline/Unlit", new Color(1f, 0.8f, 0.4f));
            Primitive("Balance Track", PrimitiveType.Cube, gauge, Vector3.zero, new Vector3(1.2f, 0.13f, 0.025f), dark, false);
            balance.safeZone = Primitive("Balance Safe Zone", PrimitiveType.Cube, gauge, new Vector3(0f, 0f, -0.016f),
                new Vector3(1.12f * BalanceModel.SafeRoll / BalanceModel.MaxRoll, 0.12f, 0.025f), safe, false).transform;
            balance.needle = Primitive("Balance Needle", PrimitiveType.Cube, gauge, new Vector3(0f, 0f, -0.035f),
                new Vector3(0.035f, 0.19f, 0.035f), gold, false).transform;
            Primitive("Balance Progress Track", PrimitiveType.Cube, gauge, new Vector3(0f, -0.12f, 0f),
                new Vector3(1.12f, 0.035f, 0.025f), dark, false);
            balance.progressFill = Primitive("Balance Safe Time", PrimitiveType.Cube, gauge, new Vector3(-0.56f, -0.12f, -0.025f),
                new Vector3(0.001f, 0.035f, 0.025f), gold, false).transform;
            var canvas = WorldSpaceUI.CreateCanvas("Balance Label", gauge, new Vector2(800f, 70f), rig.head.GetComponent<Camera>());
            canvas.transform.localScale = Vector3.one * 0.0015f;
            canvas.transform.localPosition = new Vector3(0f, 0.18f, -0.04f);
            balance.label = WorldSpaceUI.CreateText(canvas.transform, "Balance Phase and Time", "", Vector2.zero, new Vector2(800f, 70f), 48);
            gauge.gameObject.SetActive(false);

            var spray = Child("Balance Wave Spray", boat, Vector3.zero).AddComponent<ParticleSystem>();
            spray.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = spray.main;
            main.playOnAwake = false; main.loop = false; main.maxParticles = 64;
            main.startLifetime = 0.5f; main.startSpeed = 1.5f; main.startSize = 0.045f;
            main.startColor = new Color(0.5f, 0.8f, 1f, 0.8f); main.gravityModifier = 0.8f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            var emission = spray.emission; emission.enabled = false;
            spray.GetComponent<ParticleSystemRenderer>().sharedMaterial = palette.rain;
            balance.splash = spray;

            // CreateEnvironment gives the imported lake this scene name before building the boat.
            var lake = GameObject.Find("Water (" + WaterModels[1] + ")");
            if (lake == null) throw new System.InvalidOperationException("S1 hull masking requires the storm lake.");
            var mask = boat.gameObject.AddComponent<HullWaterMask>();
            mask.boat = boat; mask.water = lake.GetComponentsInChildren<Renderer>();
            var water = Material("S1 Hull Masked Water", "EyesOnTheLight/BoatMaskedWater", Color.white);
            water.CopyPropertiesFromMaterial(palette.lowPoly);
            foreach (var renderer in mask.water) renderer.sharedMaterial = water;
            mask.Apply();
        }

        private static void ConfigureBoatReveal(GameObject target, Palette palette)
        {
            var fade = target.GetComponent<BeaconFade>();
            if (fade != null) Object.DestroyImmediate(fade);
            var column = Find(target.transform, "Cream Light Column");
            if (column != null) Object.DestroyImmediate(column.gameObject);
            var figure = Find(target.transform, "Jesus (glowing low-poly figure)");
            var visual = target.AddComponent<BoatLightReveal>();
            visual.figure = figure.GetComponentsInChildren<Renderer>();
            var figureMaterial = Material("S1 Revealed Figure", "EyesOnTheLight/BoatRevealFigure", new Color(1.4f, 1.4f, 1.4f, 0f));
            foreach (var renderer in visual.figure) renderer.sharedMaterial = figureMaterial;
            var halo = Find(target.transform, "Soft Cream Halo");
            halo.localScale = new Vector3(3f, 3f, 1f);
            var core = Find(target.transform, "Bright Cream Core");
            core.localScale = new Vector3(0.8f, 0.8f, 1f);
            visual.glow = new[] { halo.GetComponent<Renderer>(), core.GetComponent<Renderer>() };
            visual.pointLight = target.GetComponentInChildren<Light>();
            visual.Apply(0f, 0f);
        }
    }
}
