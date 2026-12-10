using System;
using System.Collections.Generic;
using EyesOnTheLight.Obstacles;
using UnityEngine;

namespace EyesOnTheLight.Flow
{
    public sealed class WalkOnWaterDirector : MonoBehaviour
    {
        public PlayerContext player = new PlayerContext();
        public ObstacleSpawner spawner;
        public Transform lightTarget;
        public SceneFlow flow;
        public float lightDistance = 60f;
        public float reachDistance = 1.5f;
        public bool playOnStart = true;
        public bool HasArrived { get; private set; }
        public WalkingStoryController story;
        public bool Paused { get; set; }
        public event Action<float> OnRunStep;
        public event Action OnNearLight;
        public event Action OnArrived;
        private bool nearLight;
        private List<StageSection> ownedSections;
        private GameObject ownedTarget;
        private bool playing;

        public void Init(PlayerContext context, ObstacleSpawner obstacleSpawner = null,
            SceneFlow sceneFlow = null, Transform target = null, float distance = 60f)
        {
            if (context == null || context.head == null || context.originRoot == null)
                throw new ArgumentException("Walking requires a head and originRoot.", nameof(context));
            Stop();
            player = context;
            flow = sceneFlow;
            lightDistance = Mathf.Max(0f, distance);
            lightTarget = target != null ? target : context.lightTarget;
            if (lightTarget == null)
            {
                ownedTarget = new GameObject("Static Arrival Light Target");
                lightTarget = ownedTarget.transform;
                Vector3 forward = Vector3.ProjectOnPlane(player.head.forward, Vector3.up).normalized;
                if (forward.sqrMagnitude < 0.001f) forward = Vector3.forward;
                // Independent of the player hierarchy so the target never recedes as the rig moves.
                lightTarget.position = player.head.position + forward * lightDistance;
            }
            player.lightTarget = lightTarget;
            if (player.gauge != null)
            {
                player.gauge.head = player.head;
                player.gauge.lightTarget = lightTarget;
            }
            if (player.sinkController != null) player.sinkController.lightTarget = lightTarget;
            spawner = obstacleSpawner != null ? obstacleSpawner : GetComponent<ObstacleSpawner>();
            if (spawner == null) spawner = gameObject.AddComponent<ObstacleSpawner>();
            spawner.playOnStart = false;
            spawner.driveRunTimer = false;
            ownedSections = DefaultStageFactory.Create();
            spawner.Init(player, ownedSections);
            HasArrived = false;
        }

        private void Start()
        {
            if (!playOnStart || playing) return;
            if (ownedSections == null) Init(player, spawner, flow, lightTarget, lightDistance);
            if (story != null) story.BeginOpening();
            else Begin();
        }

        public void Begin()
        {
            if (playing) return;
            if (ownedSections == null) Init(player, spawner, flow, lightTarget, lightDistance);
            if (flow == null) flow = SceneFlow.EnsureInstance();
            HasArrived = false;
            nearLight = false;
            spawner.Play(false);
            playing = true;
        }

        private void Update() => Step(Time.deltaTime);
        public void Step(float dt)
        {
            if (Paused || !playing || HasArrived || dt < 0f || float.IsNaN(dt) || float.IsInfinity(dt)) return;
            // Continue timing after Arrival's schedule ends if the player still needs to reach the light.
            RunStats.Current.Tick(dt);
            OnRunStep?.Invoke(dt);
            if (!nearLight && IsWithinReach(player.head.position, lightTarget.position, 8f))
            {
                nearLight = true;
                OnNearLight?.Invoke();
            }
            if (!IsWithinReach(player.head.position, lightTarget.position, reachDistance)) return;
            HasArrived = true;
            OnArrived?.Invoke();
            playing = false;
            spawner.Stop();
            RunStats.Current.StopTimer();
            RunStats.Current.Dispose();
            (flow != null ? flow : SceneFlow.EnsureInstance()).GoTo(SceneNames.S3_ReachJesus);
        }

        public static bool IsWithinReach(Vector3 position, Vector3 target, float radius = 1.5f)
        {
            Vector3 delta = Vector3.ProjectOnPlane(target - position, Vector3.up);
            return radius >= 0f && delta.sqrMagnitude <= radius * radius;
        }

        public void Stop()
        {
            playing = false;
            if (spawner != null) spawner.Stop();
            if (ownedSections != null)
            {
                foreach (StageSection section in ownedSections)
                {
                    ObstacleBase.DestroyOwned(section.pattern);
                    ObstacleBase.DestroyOwned(section);
                }
                ownedSections = null;
            }
            if (ownedTarget != null)
            {
                if (player != null && player.lightTarget == ownedTarget.transform) player.lightTarget = null;
                if (lightTarget == ownedTarget.transform) lightTarget = null;
                ObstacleBase.DestroyOwned(ownedTarget);
                ownedTarget = null;
            }
        }

        private void OnDisable() => Stop();
        private void OnDestroy() => Stop();
    }
}
