using System.Collections.Generic;
using UnityEngine;

namespace EyesOnTheLight.Obstacles
{
    public static class DefaultStageFactory
    {
        // Caller owns the in-memory sections and their patterns; no project assets are created.
        public static List<StageSection> Create()
        {
            var sections = new List<StageSection>
            {
                Section("Practice", 40f, 0f, 0.12f), Section("DebrisField", 70f, 0.12f, 0.35f),
                Section("Storm", 70f, 0.35f, 0.60f), Section("WaveWall", 40f, 0.60f, 0.85f),
                Section("Arrival", 20f, 0.85f, 1f)
            };
            Add(sections[0], 5f, ObstacleType.FloatingDebris, ObstacleSide.Front);
            for (int i = 0; i < 6; i++)
                Add(sections[1], i * 10f, ObstacleType.FloatingDebris, ObstacleSide.Front);
            for (int i = 0; i < 11; i++)
                Add(sections[1], 4f + i * 6f, ObstacleType.FlyingDebris,
                    i % 2 == 0 ? ObstacleSide.Left : ObstacleSide.Right);
            for (int i = 0; i < 13; i++)
                Add(sections[2], 3f + i * 5f, i % 2 == 0 ? ObstacleType.SideWave : ObstacleType.Lightning,
                    (i / 2) % 2 == 0 ? ObstacleSide.Left : ObstacleSide.Right);
            Add(sections[3], 5f, ObstacleType.WaveWall, ObstacleSide.Front);
            Add(sections[3], 23f, ObstacleType.WaveWall, ObstacleSide.Front);
            foreach (StageSection section in sections)
            {
                section.pattern.entries.Sort((a, b) => a.time.CompareTo(b.time));
                // Keep repeat hazards at their original cadence; the first encounter of each type
                // also has a distance trigger, so a quick walker cannot skip the lesson.
                foreach (ObstacleEntry entry in section.pattern.entries)
                    entry.required = (section == sections[0] && entry.type == ObstacleType.FloatingDebris)
                        || (section == sections[1] && entry.type == ObstacleType.FlyingDebris && entry.time == 4f)
                        || (section == sections[2] && entry.time <= 8f)
                        || (section == sections[3] && entry.time == 5f);
            }
            return sections;
        }

        private static StageSection Section(string name, float duration, float startProgress, float endProgress)
        {
            var section = ScriptableObject.CreateInstance<StageSection>();
            section.name = section.sectionName = name;
            section.duration = duration;
            section.startProgress = startProgress;
            section.endProgress = endProgress;
            section.pattern = ScriptableObject.CreateInstance<ObstaclePattern>();
            section.pattern.name = name + " Pattern";
            return section;
        }

        private static void Add(StageSection section, float time, ObstacleType type, ObstacleSide side)
        {
            section.pattern.entries.Add(new ObstacleEntry { time = time, type = type, side = side });
        }
    }
}
