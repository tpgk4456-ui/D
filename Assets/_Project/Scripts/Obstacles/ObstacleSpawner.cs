using System;
using System.Collections.Generic;
using UnityEngine;

namespace EyesOnTheLight.Obstacles
{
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

        public void Init(PlayerContext ctx, IEnumerable<StageSection> stageSections = null)
        {
            Stop();
            player = ctx ?? throw new ArgumentNullException(nameof(ctx));
            if (stageSections != null) sections = new List<StageSection>(stageSections);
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
            stats = resetStats ? RunStats.Reset(player.sinkController) : RunStats.Current;
            if (!resetStats) stats.AttachSink(player.sinkController);
            IsPlaying = true;
            EnterSection(0);
        }

        public void Step(float dt)
        {
            CleanupCompleted();
            if (Paused || !IsPlaying || dt < 0f || float.IsNaN(dt) || float.IsInfinity(dt)) return;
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
            SpawnDue();
        }

        private void SpawnDue()
        {
            while (nextEntry < scheduled.Count && scheduled[nextEntry].time <= sectionElapsed + 0.000001d)
            {
                ObstacleEntry entry = scheduled[nextEntry++];
                active.Add(ObstacleFactory.Create(entry.type, player, entry.side, entry.parameters));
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
            foreach (ObstacleBase obstacle in active)
            {
                if (obstacle == null) continue;
                obstacle.Cancel();
                obstacle.gameObject.SetActive(false);
                ObstacleBase.DestroyOwned(obstacle.gameObject);
            }
            active.Clear();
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
