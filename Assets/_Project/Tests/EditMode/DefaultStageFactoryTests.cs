using System.Collections.Generic;
using System.Linq;
using EyesOnTheLight.Obstacles;
using NUnit.Framework;
using UnityEngine;

namespace EyesOnTheLight.Tests
{
    public sealed class DefaultStageFactoryTests
    {
        private List<StageSection> sections;

        [SetUp]
        public void SetUp() => sections = DefaultStageFactory.Create();

        [TearDown]
        public void TearDown()
        {
            foreach (StageSection section in sections)
            {
                Object.DestroyImmediate(section.pattern);
                Object.DestroyImmediate(section);
            }
        }

        [Test]
        public void FiveSectionsMatchDesignNamesAndDurationsAndTotalFourMinutes()
        {
            Assert.That(sections.Select(s => s.sectionName), Is.EqualTo(new[]
                { "Practice", "DebrisField", "Storm", "WaveWall", "Arrival" }));
            Assert.That(sections.Select(s => s.duration), Is.EqualTo(new[] { 40f, 70f, 70f, 40f, 20f }));
            Assert.That(sections.Sum(s => s.duration), Is.EqualTo(240f));
            Assert.That(sections.All(s => s.name == s.sectionName), Is.True);
        }

        [Test]
        public void ProgressSectionsCoverTheWalkAndRequireEveryTypeBeforeFinalApproach()
        {
            Assert.That(sections.Select(s => s.startProgress), Is.EqualTo(new[] { 0f, 0.12f, 0.35f, 0.60f, 0.85f }));
            Assert.That(sections.Select(s => s.endProgress), Is.EqualTo(new[] { 0.12f, 0.35f, 0.60f, 0.85f, 1f }));
            var required = sections.SelectMany(s => s.pattern.entries).Where(e => e.required).ToArray();
            Assert.That(required.Select(e => e.type), Is.EquivalentTo(System.Enum.GetValues(typeof(ObstacleType))));
            Assert.That(sections[3].pattern.entries.First().required, Is.True, "WaveWall precedes Arrival");
            Assert.That(sections[4].pattern.entries, Is.Empty);
        }

        [Test]
        public void PracticeHasExactlyOneFloatingDebris()
        {
            Assert.That(sections[0].pattern.entries.Select(e => e.type), Is.EqualTo(new[] { ObstacleType.FloatingDebris }));
        }

        [Test]
        public void DebrisFieldCombinesFloatingDebrisAndFlyingDebrisEverySixSeconds()
        {
            List<ObstacleEntry> entries = sections[1].pattern.entries;
            Assert.That(entries.Select(e => e.type).Distinct(), Is.EquivalentTo(new[]
                { ObstacleType.FloatingDebris, ObstacleType.FlyingDebris }));
            Assert.That(entries.Count(e => e.type == ObstacleType.FloatingDebris), Is.GreaterThan(1));
            float[] flyingTimes = entries.Where(e => e.type == ObstacleType.FlyingDebris).Select(e => e.time).ToArray();
            Assert.That(flyingTimes.Length, Is.EqualTo(11));
            for (int i = 1; i < flyingTimes.Length; i++)
                Assert.That(flyingTimes[i] - flyingTimes[i - 1], Is.EqualTo(6f));
        }

        [Test]
        public void StormAlternatesSideWaveAndLightningEveryFiveSeconds()
        {
            List<ObstacleEntry> entries = sections[2].pattern.entries;
            Assert.That(entries.Count, Is.GreaterThan(2));
            for (int i = 0; i < entries.Count; i++)
            {
                Assert.That(entries[i].type, Is.EqualTo(i % 2 == 0 ? ObstacleType.SideWave : ObstacleType.Lightning));
                if (i > 0) Assert.That(entries[i].time - entries[i - 1].time, Is.EqualTo(5f));
            }
            Assert.That(entries.Where(e => e.type == ObstacleType.SideWave).Select(e => e.side).Distinct(),
                Is.EquivalentTo(new[] { ObstacleSide.Left, ObstacleSide.Right }));
        }

        [Test]
        public void WallSectionHasTwoWaveWallsAndArrivalHasNoObstacles()
        {
            Assert.That(sections[3].pattern.entries.Select(e => e.type), Is.EqualTo(new[]
                { ObstacleType.WaveWall, ObstacleType.WaveWall }));
            Assert.That(sections[4].pattern.entries, Is.Empty);
        }

        [Test]
        public void EntriesAreSortedAndWithinTheirSectionWithIndependentParameters()
        {
            var parameters = new HashSet<ObstacleParameters>();
            foreach (StageSection section in sections)
            {
                float previous = -1f;
                foreach (ObstacleEntry entry in section.pattern.entries)
                {
                    Assert.That(entry.time, Is.GreaterThanOrEqualTo(0f).And.LessThan(section.duration));
                    Assert.That(entry.time, Is.GreaterThanOrEqualTo(previous));
                    Assert.That(parameters.Add(entry.parameters), Is.True);
                    previous = entry.time;
                }
            }
        }
    }
}
