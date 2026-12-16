using System.Collections.Generic;
using System.Linq;
using EyesOnTheLight.Flow;
using EyesOnTheLight.Obstacles;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace EyesOnTheLight.Tests
{
    public sealed class DefaultStageFactoryTests
    {
        private List<StageSection> sections;
        [SetUp] public void SetUp() => sections = DefaultStageFactory.Create();
        [TearDown] public void TearDown()
        { foreach (var section in sections) { Object.DestroyImmediate(section.pattern); Object.DestroyImmediate(section); } }

        [Test]
        public void FiveProgressSectionsCoverTheSameOneHundredTenMetres()
        {
            Assert.That(sections.Select(s => s.sectionName), Is.EqualTo(new[] { "Practice", "DebrisField", "Storm", "WaveWall", "Arrival" }));
            Assert.That(sections.Select(s => s.startProgress), Is.EqualTo(new[] { 0f, .08f, .20f, .75f, .92f }));
            Assert.That(sections.Select(s => s.endProgress), Is.EqualTo(new[] { .08f, .20f, .75f, .92f, 1f }));
            Assert.That(sections.Sum(s => s.duration), Is.EqualTo(110f / 4.2f).Within(.00001f));
        }
        [Test]
        public void ExactlyEightRequiredEncountersHaveNoFlyingDebrisAndStormIsFifteenMetresApart()
        {
            Assert.That(sections.Select(s => s.pattern.entries.Count), Is.EqualTo(new[] { 1, 2, 4, 1, 0 }));
            var entries = sections.SelectMany(s => s.pattern.entries).ToArray();
            Assert.That(entries.All(e => e.required), Is.True);
            Assert.That(entries.Select(e => e.type), Is.EqualTo(new[] { ObstacleType.FloatingDebris,
                ObstacleType.FloatingDebris, ObstacleType.FloatingDebris, ObstacleType.SideWave,
                ObstacleType.Lightning, ObstacleType.SideWave, ObstacleType.Lightning, ObstacleType.WaveWall }));
            Assert.That(sections[2].pattern.entries.Where(e => e.type == ObstacleType.SideWave).Select(e => e.side),
                Is.EqualTo(new[] { ObstacleSide.Left, ObstacleSide.Right }));
            float[] metres = sections.SelectMany(s => s.pattern.entries.Select(e =>
                Mathf.Lerp(s.startProgress, s.endProgress, e.time / s.duration) * 110f)).ToArray();
            Assert.That(metres, Is.EqualTo(new[] { 0f, 9f, 16f, 26f, 41f, 56f, 71f, 85f }).Within(.0001f));
            // Three tutorial barrels occupy the first 22 m; the four storm encounters then have 15 m spacing.
        }
        [Test]
        public void SavedStageAssetsMatchFactoryIncludingEveryParameter()
        {
            foreach (var expected in sections)
            {
                var saved = AssetDatabase.LoadAssetAtPath<StageSection>("Assets/_Project/Generated/Stages/" + expected.sectionName + ".asset");
                Assert.That(saved, Is.Not.Null);
                Assert.That(saved.duration, Is.EqualTo(expected.duration).Within(.00001f));
                Assert.That(saved.startProgress, Is.EqualTo(expected.startProgress));
                Assert.That(saved.endProgress, Is.EqualTo(expected.endProgress));
                Assert.That(saved.pattern.entries.Count, Is.EqualTo(expected.pattern.entries.Count));
                for (int i = 0; i < expected.pattern.entries.Count; i++)
                {
                    var a = saved.pattern.entries[i]; var b = expected.pattern.entries[i];
                    Assert.That(a.time, Is.EqualTo(b.time).Within(.00001f));
                    Assert.That(a.type, Is.EqualTo(b.type)); Assert.That(a.side, Is.EqualTo(b.side));
                    Assert.That(a.required, Is.EqualTo(b.required));
                    // The pure factory has no asset dependency; migration binds catalog warning clips.
                    b.parameters.telegraphSound = GameAudio.Clip(GameAudio.WarningId(b.type));
                    Assert.That(b.parameters.telegraphSound, Is.Not.Null, b.type + " warning clip");
                    Assert.That(JsonUtility.ToJson(a.parameters), Is.EqualTo(JsonUtility.ToJson(b.parameters)));
                }
            }
        }
        [Test]
        public void EntriesAreSortedWithinEachSectionAndHaveIndependentParameters()
        {
            var parameters = new HashSet<ObstacleParameters>();
            foreach (var section in sections)
            {
                float previous = -1f;
                foreach (var entry in section.pattern.entries)
                {
                    Assert.That(entry.time, Is.InRange(0f, section.duration - .00001f));
                    Assert.That(entry.time, Is.GreaterThanOrEqualTo(previous));
                    Assert.That(parameters.Add(entry.parameters), Is.True); previous = entry.time;
                }
            }
        }
    }
}
