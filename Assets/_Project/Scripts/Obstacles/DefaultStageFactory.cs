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
                Section("Practice", 40f), Section("DebrisField", 70f), Section("Storm", 70f),
                Section("WaveWall", 40f), Section("Arrival", 20f)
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
                section.pattern.entries.Sort((a, b) => a.time.CompareTo(b.time));
            return sections;
        }

        private static StageSection Section(string name, float duration)
        {
            var section = ScriptableObject.CreateInstance<StageSection>();
            section.name = section.sectionName = name;
            section.duration = duration;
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
