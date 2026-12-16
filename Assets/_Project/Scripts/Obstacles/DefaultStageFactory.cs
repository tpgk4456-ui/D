using System.Collections.Generic;
using UnityEngine;

namespace EyesOnTheLight.Obstacles
{
    public static class DefaultStageFactory
    {
        public const float RouteLength = 110f;
        // Time is a normalized authoring coordinate in a progress run, never a spawn clock.
        public static List<StageSection> Create()
        {
            var sections = new List<StageSection>
            {
                Section("Practice", 0f, 0.08f), Section("DebrisField", 0.08f, 0.20f),
                Section("Storm", 0.20f, 0.75f), Section("WaveWall", 0.75f, 0.92f),
                Section("Arrival", 0.92f, 1f)
            };
            Add(sections[0], 0f, ObstacleType.FloatingDebris, ObstacleSide.Front);
            Add(sections[1], 9f, ObstacleType.FloatingDebris, ObstacleSide.Front);
            Add(sections[1], 16f, ObstacleType.FloatingDebris, ObstacleSide.Front);
            Add(sections[2], 26f, ObstacleType.SideWave, ObstacleSide.Left);
            Add(sections[2], 41f, ObstacleType.Lightning, ObstacleSide.Front);
            Add(sections[2], 56f, ObstacleType.SideWave, ObstacleSide.Right);
            Add(sections[2], 71f, ObstacleType.Lightning, ObstacleSide.Front);
            Add(sections[3], 85f, ObstacleType.WaveWall, ObstacleSide.Front);
            return sections;
        }

        private static StageSection Section(string name, float startProgress, float endProgress)
        {
            var section = ScriptableObject.CreateInstance<StageSection>();
            section.name = section.sectionName = name;
            section.duration = (endProgress - startProgress) * RouteLength / ArmSwingModel.DesktopSpeed;
            section.startProgress = startProgress;
            section.endProgress = endProgress;
            section.pattern = ScriptableObject.CreateInstance<ObstaclePattern>();
            section.pattern.name = name + " Pattern";
            return section;
        }

        private static void Add(StageSection section, float metres, ObstacleType type, ObstacleSide side)
        {
            section.pattern.entries.Add(new ObstacleEntry
            {
                time = (metres / RouteLength - section.startProgress)
                    / (section.endProgress - section.startProgress) * section.duration,
                type = type, side = side, required = true,
                parameters = new ObstacleParameters { spawnDistance = type == ObstacleType.FloatingDebris ? 3f : 6f }
            });
        }
    }
}
