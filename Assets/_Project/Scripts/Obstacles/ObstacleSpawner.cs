using System;
using System.Collections.Generic;
using UnityEngine;

namespace EyesOnTheLight.Obstacles
{
    [DefaultExecutionOrder(100)] // Constrain forward travel after locomotion, before arrival checks.
    public sealed class ObstacleSpawner : MonoBehaviour
    {
        public PlayerContext player = new PlayerContext();
        public List<StageSection> sections = new List<StageSection>();
        public bool playOnStart = true;
        public bool driveRunTimer = true;
        public StageSection CurrentSection { get; private set; }
        public int CurrentSectionIndex { get; private set; } = -1;
        public float SectionElapsed => (float)sectionElapsed;
        public bool IsPlaying { get; private set; }
        public bool Paused { get; set; }
        public bool UsesWalkProgress { get; private set; }
        public float WalkProgress => UsesWalkProgress
            ? Mathf.Clamp01(Vector3.Dot(player.head.position - walkStart, walkForward) / walkLength) : 0f;
        public bool RequiredEncountersComplete => requiredTypes.IsSubsetOf(completedRequiredTypes);
        public IReadOnlyList<ObstacleBase> ActiveObstacles => active;
        public event Action<StageSection> OnSectionChanged;
        public event Action OnAllSectionsFinished;

        private readonly List<ObstacleBase> active = new List<ObstacleBase>();
        private readonly List<HandDeflector> hands = new List<HandDeflector>();
        private readonly List<ObstacleEntry> scheduled = new List<ObstacleEntry>();
        private double sectionElapsed;
        private int nextEntry;
        private RunStats stats;
        private bool ownsStats;
        private ObstacleBase actionObstacle;
        private float actionGap;
        private float spawnGap;
        private Vector3 walkStart, walkForward;
        private float walkLength;
        private sealed class RequiredEncounter
        {
            public ObstacleEntry entry;
            public ObstacleBase obstacle;
        }
        private readonly List<RequiredEncounter> required = new List<RequiredEncounter>();
        private readonly HashSet<ObstacleType> requiredTypes = new HashSet<ObstacleType>();
        private readonly HashSet<ObstacleType> completedRequiredTypes = new HashSet<ObstacleType>();

        public void ConfigureWalkProgress(Vector3 start, Vector3 target)
        {
            Vector3 path = Vector3.ProjectOnPlane(target - start, Vector3.up);
            if (path.magnitude < 1f) throw new ArgumentException("Walk path must be at least one metre.");
            float previousEnd = 0f;
            foreach (StageSection section in sections)
            {
                Validate(section);
                if (!Mathf.Approximately(section.startProgress, previousEnd)
                    || section.endProgress <= section.startProgress || section.endProgress > 1f)
                    throw new ArgumentException("Walk sections must cover 0-100% without gaps or overlaps.");
                previousEnd = section.endProgress;
            }
            if (!Mathf.Approximately(previousEnd, 1f))
                throw new ArgumentException("Walk sections must end at 100%.");
            walkStart = start;
            walkForward = path.normalized;
            walkLength = path.magnitude;
            UsesWalkProgress = true;
        }

        public void Init(PlayerContext ctx, IEnumerable<StageSection> stageSections = null)
        {
            Stop();
            player = ctx ?? throw new ArgumentNullException(nameof(ctx));
            if (stageSections != null) sections = new List<StageSection>(stageSections);
            UsesWalkProgress = false;
        }

        private void Start() { if (playOnStart && !IsPlaying) Play(); }
        private void Update() => Step(Time.deltaTime);

        public void Play() => Play(true);

        public void Play(bool resetStats)
        {
            Stop();
            if (player == null || player.head == null || player.originRoot == null)
                throw new InvalidOperationException("Initialize the spawner with a head and originRoot before Play.");
            foreach (StageSection section in sections) Validate(section);
            AddHand(player.leftHand);
            AddHand(player.rightHand);
            ownsStats = resetStats;
            actionObstacle = null;
            actionGap = 0f;
            spawnGap = 0f;
            stats = resetStats ? RunStats.Reset(player.sinkController) : RunStats.Current;
            if (!resetStats) stats.AttachSink(player.sinkController);
            IsPlaying = true;
            completedRequiredTypes.Clear();
            requiredTypes.Clear();
            foreach (StageSection section in sections)
                if (section.pattern != null)
                    foreach (ObstacleEntry entry in section.pattern.entries)
                        if (entry.required) requiredTypes.Add(entry.type);
            EnterSection(0);
        }

        public void Step(float dt)
        {
            if (Paused || !IsPlaying || dt < 0f || float.IsNaN(dt) || float.IsInfinity(dt)) return;
            actionGap = Mathf.Max(0f, actionGap - dt);
            spawnGap = Mathf.Max(0f, spawnGap - dt);
            if (actionObstacle != null && actionObstacle.IsComplete)
            {
                actionObstacle = null;
                actionGap = ObstacleJudge.MinimumGap;
            }
            ResolveRequired();
            CleanupCompleted();
            if (UsesWalkProgress) { StepProgress(dt); return; }
            double remaining = dt;
            while (IsPlaying)
            {
                double consumed = Math.Min(remaining, CurrentSection.duration - sectionElapsed);
                sectionElapsed += consumed;
                remaining -= consumed;
                if (driveRunTimer) stats.Tick((float)consumed);
                SpawnDue();
                if (sectionElapsed + 0.000001d < CurrentSection.duration) break;
                EnterSection(CurrentSectionIndex + 1);
                if (remaining <= 0d) break;
            }
        }

        private float TriggerDistance(ObstacleEntry entry) => walkLength * Mathf.Lerp(
            CurrentSection.startProgress, CurrentSection.endProgress, entry.time / CurrentSection.duration);

        private void StepProgress(float dt)
        {
            // Cap travel four metres past the live hazard's far edge. Pending lessons
            // and section boundaries must allow stopping short or running through.
            float limit = walkLength; // The endpoint must remain reachable when the last hazard resolves.
            foreach (RequiredEncounter encounter in required)
                if (encounter.obstacle != null && !encounter.obstacle.IsComplete)
                    limit = Mathf.Min(limit, encounter.obstacle.ForwardFarEdge(walkForward)
                        - Vector3.Dot(walkStart, walkForward) + 4f);
            float distance = Vector3.Dot(player.head.position - walkStart, walkForward);
            if (distance > limit)
            {
                // This is a route constraint, not a collision response. Preserve lateral dodging,
                // ducking and backward rescue displacement while removing excess forward travel.
                var controller = player.originRoot.GetComponent<CharacterController>();
                bool enabledController = controller != null && controller.enabled;
                if (enabledController) controller.enabled = false;
                player.originRoot.position -= walkForward * (distance - limit);
                if (enabledController) controller.enabled = true;
            }
            sectionElapsed += dt;
            if (driveRunTimer) stats.Tick(dt);
            for (int i = 0; i < scheduled.Count;)
            {
                ObstacleEntry entry = scheduled[i];
                bool progressDue = WalkProgress * walkLength + 0.001f >= TriggerDistance(entry);
                if (!progressDue) { i++; continue; }
                if (!CanSpawn(entry)) { i++; continue; }
                scheduled.RemoveAt(i);
                Spawn(entry);
            }
            if (WalkProgress + 0.00001f >= CurrentSection.endProgress && required.Count == 0
                && scheduled.Count == 0 && active.Count == 0) EnterSection(CurrentSectionIndex + 1);
        }

        private void ResolveRequired()
        {
            for (int i = required.Count - 1; i >= 0; i--)
            {
                RequiredEncounter encounter = required[i];
                if (encounter.obstacle != null && !encounter.obstacle.IsComplete) continue;
                if (encounter.obstacle != null && encounter.obstacle.IsResolved)
                    completedRequiredTypes.Add(encounter.entry.type);
                else scheduled.Add(encounter.entry); // Cancellation is not a completed encounter.
                required.RemoveAt(i);
            }
        }

        // Preserve F9's existing scene-objective shortcut; normal walking always uses the gates.
        public void DebugCompleteWalk()
        {
            if (!(Debug.isDebugBuild || Application.isEditor) || !UsesWalkProgress || !IsPlaying) return;
            foreach (ObstacleType type in requiredTypes) completedRequiredTypes.Add(type);
            EnterSection(sections.Count - 1);
        }

        private void Spawn(ObstacleEntry entry)
        {
            ObstacleBase obstacle = ObstacleFactory.Create(entry.type, player, entry.side, entry.parameters);
            active.Add(obstacle);
            spawnGap = ObstacleJudge.MinimumGap;
            actionObstacle = obstacle;
            if (UsesWalkProgress && entry.required)
                required.Add(new RequiredEncounter { entry = entry, obstacle = obstacle });
        }

        // Finish the entire live hazard, then leave a recovery gap before another warning.
        private bool CanSpawn(ObstacleEntry entry) => spawnGap <= 0f && actionObstacle == null && actionGap <= 0f
            && (player.sinkController == null || !player.sinkController.IsSinking);

        private static void Validate(StageSection section)
        {
            if (section == null || section.duration <= 0f || float.IsNaN(section.duration) || float.IsInfinity(section.duration))
                throw new ArgumentException("Each stage section needs a finite positive duration.");
            if (section.pattern == null) return;
            foreach (ObstacleEntry entry in section.pattern.entries)
            {
                if (entry == null || entry.time < 0f || entry.time >= section.duration || float.IsNaN(entry.time))
                    throw new ArgumentException("Obstacle times must be within their section.");
            }
        }

        private void EnterSection(int index)
        {
            ClearObstacles();
            CurrentSectionIndex = index;
            sectionElapsed = 0d;
            scheduled.Clear();
            nextEntry = 0;
            if (index >= sections.Count)
            {
                IsPlaying = false;
                CurrentSection = null;
                if (ownsStats) stats.Dispose();
                ClearHands();
                OnAllSectionsFinished?.Invoke();
                return;
            }
            CurrentSection = sections[index];
            if (CurrentSection.pattern != null) scheduled.AddRange(CurrentSection.pattern.entries);
            scheduled.Sort((a, b) => a.time.CompareTo(b.time));
            OnSectionChanged?.Invoke(CurrentSection);
            if (!UsesWalkProgress) SpawnDue();
        }

        private void SpawnDue()
        {
            while (nextEntry < scheduled.Count && scheduled[nextEntry].time <= sectionElapsed + 0.000001d)
            {
                ObstacleEntry entry = scheduled[nextEntry++];
                if (!CanSpawn(entry)) { nextEntry--; break; }
                Spawn(entry);
            }
        }

        private void AddHand(Transform hand)
        {
            if (hand == null) return;
            var hitbox = new GameObject("Obstacle hand deflector");
            hitbox.layer = player.originRoot.gameObject.layer;
            hitbox.transform.SetParent(hand, false);
            var deflector = hitbox.AddComponent<HandDeflector>();
            deflector.Configure(player.TrackingSpace);
            hands.Add(deflector);
        }

        private void CleanupCompleted()
        {
            for (int i = active.Count - 1; i >= 0; i--)
            {
                if (active[i] != null && !active[i].IsComplete) continue;
                if (active[i] != null) ObstacleBase.DestroyOwned(active[i].gameObject);
                active.RemoveAt(i);
            }
        }

        private void ClearObstacles()
        {
            if (actionObstacle != null) actionGap = Mathf.Max(actionGap, ObstacleJudge.MinimumGap);
            actionObstacle = null;
            foreach (ObstacleBase obstacle in active)
            {
                if (obstacle == null) continue;
                obstacle.Cancel();
                obstacle.gameObject.SetActive(false);
                ObstacleBase.DestroyOwned(obstacle.gameObject);
            }
            active.Clear();
            required.Clear();
        }

        private void ClearHands()
        {
            foreach (HandDeflector hand in hands)
            {
                if (hand == null) continue;
                hand.gameObject.SetActive(false);
                ObstacleBase.DestroyOwned(hand.gameObject);
            }
            hands.Clear();
        }

        public void Stop()
        {
            IsPlaying = false;
            ClearObstacles();
            ClearHands();
            if (ownsStats) stats?.Dispose();
            stats = null;
            ownsStats = false;
            CurrentSection = null;
            CurrentSectionIndex = -1;
            scheduled.Clear();
        }

        private void OnDisable() => Stop();
        private void OnDestroy() => Stop();
    }
}
