using System;
using EyesOnTheLight.Flow;
using UnityEngine;

namespace EyesOnTheLight.Obstacles
{
    public static class ObstacleFactory
    {
        public static ObstacleBase Create(ObstacleType type, PlayerContext ctx,
            ObstacleSide side = ObstacleSide.Auto, ObstacleParameters parameters = null, Transform parent = null)
        {
            if (ctx == null || ctx.head == null || ctx.originRoot == null)
                throw new ArgumentException("Obstacle creation requires a head and originRoot.", nameof(ctx));
            parameters = parameters ?? new ObstacleParameters();
            var root = new GameObject(type.ToString());
            try
            {
                root.transform.SetParent(parent, false);
                Vector3 forward = ctx.Forward;
                Vector3 centre = new Vector3(ctx.head.position.x, ctx.WaterHeight, ctx.head.position.z);
                float distance = Mathf.Max(0.5f, parameters.spawnDistance);
                if (ctx.lightTarget != null && (type == ObstacleType.FloatingDebris || type == ObstacleType.WaveWall))
                {
                    float lightDistance = Vector3.ProjectOnPlane(ctx.lightTarget.position - centre, Vector3.up).magnitude;
                    distance = Mathf.Min(distance, Mathf.Max(0.5f, lightDistance * 0.5f));
                }
                side = side == ObstacleSide.Left || side == ObstacleSide.Right ? side
                    : UnityEngine.Random.value < 0.5f ? ObstacleSide.Left : ObstacleSide.Right;
                root.layer = CollisionLayer(ctx.originRoot.gameObject.layer);
                root.transform.rotation = Quaternion.LookRotation(forward, Vector3.up);
                ObstacleBase obstacle;
                switch (type)
                {
                    case ObstacleType.FloatingDebris:
                    {
                        var debris = root.AddComponent<FloatingDebris>();
                        obstacle = debris;
                        debris.pathForward = forward;
                        root.transform.position = centre + forward * distance;
                        debris.activeVisual = Primitive(debris, "Solid debris", PrimitiveType.Cube,
                            new Vector3(0f, 0.65f, 0f), new Vector3(1.5f, 1.3f, 1.5f), new Color(0.25f, 0.15f, 0.08f), true);
                        Dress(debris.activeVisual, Art?.barrel, new Vector3(0f, 0.35f, 0f), new Vector3(0f, 30f, 0f), Vector3.one * 1.3f);
                        break;
                    }
                    case ObstacleType.FlyingDebris:
                    {
                        var debris = root.AddComponent<FlyingDebris>();
                        obstacle = debris;
                        debris.telegraphDuration = 1.5f;
                        debris.speed = Mathf.Max(0.01f, parameters.speed);
                        debris.flightLifetime = Mathf.Max(0.1f, parameters.flightLifetime);
                        float angle = Mathf.Clamp(parameters.sideAngle, 60f, 120f) * (side == ObstacleSide.Left ? -1f : 1f);
                        root.transform.position = ctx.head.position + Quaternion.AngleAxis(angle, Vector3.up) * forward * distance;
                        debris.activeVisual = Primitive(debris, "Flying debris", PrimitiveType.Sphere,
                            Vector3.zero, Vector3.one * 0.45f, new Color(0.35f, 0.20f, 0.1f), true);
                        debris.activeVisual.GetComponent<Collider>().isTrigger = true;
                        Dress(debris.activeVisual, Art?.plank, Vector3.zero, new Vector3(20f, 35f, 10f), Vector3.one * 0.6f);
                        debris.visualCue = Primitive(debris, "Wind cue", PrimitiveType.Sphere,
                            Vector3.zero, Vector3.one * 0.65f, new Color(0.6f, 0.8f, 1f));
                        break;
                    }
                    case ObstacleType.SideWave:
                    {
                        var wave = root.AddComponent<SideWave>();
                        obstacle = wave;
                        wave.telegraphDuration = 2.5f;
                        wave.side = side;
                        centre = ctx.PredictHazard(1.3f, 3.2f);
                        Vector3 right = Vector3.Cross(Vector3.up, forward).normalized;
                        Vector3 offset = right * (SideWave.LaneLength * 0.5f) * (side == ObstacleSide.Left ? -1f : 1f);
                        root.transform.position = centre + offset;
                        wave.sweepEnd = centre - offset;
                        wave.visualCue = wave.activeVisual = Primitive(wave, "Sweeping wave", PrimitiveType.Cube,
                            Vector3.up, new Vector3(1f, 2f, 4f), new Color(0.05f, 0.3f, 0.5f));
                        // The wave model curls toward its local -Z; turn it to curl along the sweep direction.
                        DressWave(wave.activeVisual, Art?.sideWaveMesh, 4f,
                            side == ObstacleSide.Left ? -90f : 90f);
                        break;
                    }
                    case ObstacleType.Lightning:
                    {
                        var lightning = root.AddComponent<Lightning>();
                        obstacle = lightning;
                        lightning.telegraphDuration = 2.5f;
                        lightning.radius = Mathf.Max(0.01f, parameters.radius);
                        centre = ctx.PredictHazard(1.3f);
                        root.transform.position = centre;
                        lightning.activeVisual = Primitive(lightning, "Strike", PrimitiveType.Cylinder,
                            Vector3.up * 3f, new Vector3(0.15f, 3f, 0.15f), new Color(1f, 0.95f, 0.5f));
                        Dress(lightning.activeVisual, Art?.lightning, Vector3.zero, Vector3.zero, Vector3.one * 0.25f);
                        break;
                    }
                    case ObstacleType.WaveWall:
                    {
                        var wall = root.AddComponent<WaveWall>();
                        obstacle = wall;
                        wall.telegraphDuration = 2.5f;
                        centre = ctx.PredictHazard(3f, 4f);
                        wall.crossingCentre = centre;
                        root.transform.position = centre + forward * 6f;
                        wall.approachEnd = centre + forward * 0.8f;
                        wall.passEnd = centre - forward * 5.2f;
                        // The same opaque wall is visible during both approach and passage, hiding the light.
                        wall.visualCue = wall.activeVisual = Primitive(wall, "Opaque wave wall", PrimitiveType.Cube,
                            Vector3.up * (wall.bottomEdge + 1.3f), new Vector3(12f, 2.6f, wall.thickness), new Color(0.02f, 0.15f, 0.25f));
                        DressWave(wall.activeVisual, Art?.wallMesh, 12f, 0f);
                        break;
                    }
                    default: throw new ArgumentOutOfRangeException(nameof(type), type, null);
                }
                // Floating debris always has no warning phase.
                if (parameters.telegraphDuration >= 0f && type != ObstacleType.FloatingDebris)
                    obstacle.telegraphDuration = Mathf.Clamp(parameters.telegraphDuration,
                        ObstacleJudge.MinimumTelegraph, ObstacleJudge.MaximumTelegraph);
                obstacle.telegraphAudio = GameAudio.Source(root,
                    parameters.telegraphSound != null ? parameters.telegraphSound : GameAudio.Clip(GameAudio.WarningId(type)),
                    true, GameAudio.WarningVolume);
                var indicator = root.AddComponent<ThreatIndicator>();
                indicator.head = ctx.head;
                indicator.threat = root.transform;
                indicator.lightTarget = ctx.lightTarget;
                indicator.obstacle = obstacle;
                indicator.tint = ThreatIndicator.ColorFor(type);
                obstacle.Init(ctx);
                // A single sea-conforming mesh remains visible through the warning and passage.
                if (type == ObstacleType.SideWave || type == ObstacleType.Lightning || type == ObstacleType.WaveWall)
                    GroundHazardMarker.Create(obstacle, centre, forward, side);
                var warning = root.AddComponent<HazardWarning>();
                warning.Configure(obstacle, ctx.head, side);
                ObstacleEvents.Warning(obstacle, side);
                return obstacle;
            }
            catch
            {
                ObstacleBase.DestroyOwned(root);
                throw;
            }
        }

        private static ObstacleArt Art => ObstacleArt.Current;

        /// <summary>
        /// Adds a model beside a primitive visual (same parent, so it moves with the obstacle) and hides the
        /// primitive's renderer; the primitive keeps its collider and stays the visual the obstacle toggles.
        /// Offsets are in metres from the primitive's ground point (its position projected to the water).
        /// </summary>
        private static void Dress(GameObject visual, GameObject model, Vector3 offset, Vector3 euler, Vector3 scale,
            bool hidePrimitive = true)
        {
            ObstacleArt art = Art;
            if (visual == null || model == null || art == null) return;
            var instance = UnityEngine.Object.Instantiate(model, visual.transform.parent, false);
            instance.name = model.name + " (art)";
            Vector3 ground = visual.transform.localPosition;
            ground.y = 0f;
            instance.transform.localPosition = ground + offset;
            instance.transform.localRotation = Quaternion.Euler(euler);
            instance.transform.localScale = scale;
            foreach (Transform child in instance.GetComponentsInChildren<Transform>(true)) child.gameObject.layer = visual.layer;
            if (art.material != null)
                foreach (Renderer renderer in instance.GetComponentsInChildren<Renderer>(true))
                {
                    renderer.sharedMaterial = art.material;
                    renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                }
            foreach (Collider collider in instance.GetComponentsInChildren<Collider>(true)) ObstacleBase.DestroyOwned(collider);
            var proxy = visual.GetComponent<ObstacleArtProxy>();
            if (proxy == null) proxy = visual.AddComponent<ObstacleArtProxy>();
            if (proxy.art != null)
            {
                // A second model for the same visual: group them under the first one's toggle.
                instance.transform.SetParent(proxy.art.transform, true);
            }
            else proxy.art = instance;
            instance.SetActive(visual.activeInHierarchy);
            if (hidePrimitive) visual.GetComponent<Renderer>().enabled = false;
        }

        private static void DressWave(GameObject visual, Mesh mesh, float length, float yaw)
        {
            if (mesh == null || Art?.waveMaterial == null) return;
            var wave = new GameObject(mesh.name + " (art)");
            wave.layer = visual.layer;
            wave.transform.SetParent(visual.transform.parent, false);
            wave.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
            wave.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = wave.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = Art.waveMaterial;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            wave.AddComponent<EyesOnTheLight.Scenery.StormWave>().length = length;
            visual.AddComponent<ObstacleArtProxy>().art = wave;
            wave.SetActive(visual.activeInHierarchy);
            visual.GetComponent<Renderer>().enabled = false;
        }

        private static int CollisionLayer(int playerLayer)
        {
            if (!Physics.GetIgnoreLayerCollision(playerLayer, playerLayer)) return playerLayer;
            for (int layer = 0; layer < 32; layer++)
                if (!Physics.GetIgnoreLayerCollision(playerLayer, layer)) return layer;
            throw new InvalidOperationException("The player's layer does not collide with any layer.");
        }

        private static GameObject Primitive(ObstacleBase owner, string name, PrimitiveType type,
            Vector3 position, Vector3 scale, Color color, bool keepCollider = false)
        {
            GameObject visual = GameObject.CreatePrimitive(type);
            visual.name = name;
            visual.layer = owner.gameObject.layer;
            visual.transform.SetParent(owner.transform, false);
            visual.transform.localPosition = position;
            visual.transform.localScale = scale;
            if (!keepCollider)
            {
                Collider collider = visual.GetComponent<Collider>();
                collider.enabled = false;
                ObstacleBase.DestroyOwned(collider);
            }
            var renderer = visual.GetComponent<Renderer>();
            renderer.sharedMaterial = Material(owner, color);
            renderer.enabled = renderer.sharedMaterial != null;
            return visual;
        }

        private static Material Material(ObstacleBase owner, Color color, bool emissive = false)
        {
            var material = EyesOnTheLight.Flow.RuntimeMaterials.Lit("Obstacle", color);
            if (material == null) return null;
            owner.Own(material);
            if (emissive)
            {
                material.EnableKeyword("_EMISSION");
                material.SetColor("_EmissionColor", color * 3f);
            }
            return material;
        }

    }
}
