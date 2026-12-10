using EyesOnTheLight.Ending;
using EyesOnTheLight.Flow;
using EyesOnTheLight.Shore;
using NUnit.Framework;
using UnityEngine;

namespace EyesOnTheLight.Tests
{
    public sealed class ResultPanelTests
    {
        [Test]
        public void OptionalBasketBadgeUsesCurrentLanguageAndClearsForTheNextRun()
        {
            var root = new GameObject("Result badge test");
            try
            {
                var panel = root.AddComponent<ResultPanel>();
                ShoreRunProgress.BeginRun();
                panel.Show();
                Assert.That(panel.SummaryText, Does.Not.Contain(Localization.Text("badge_baskets")));
                ShoreRunProgress.RecordBasket();
                panel.Show();
                Assert.That(panel.SummaryText, Does.Contain(Localization.Format("badge_format", Localization.Text("badge_baskets"))));
                ShoreRunProgress.BeginRun();
                panel.Show();
                Assert.That(panel.SummaryText, Does.Not.Contain(Localization.Text("badge_baskets")));
            }
            finally { Object.DestroyImmediate(root); ShoreRunProgress.BeginRun(); }
        }
        [TestCase(185f, "3:05")]
        [TestCase(0f, "0:00")]
        [TestCase(9.99f, "0:09")]
        [TestCase(60f, "1:00")]
        [TestCase(3599f, "59:59")]
        [TestCase(3600f, "60:00")]
        [TestCase(-1f, "0:00")]
        [TestCase(float.NaN, "0:00")]
        [TestCase(float.PositiveInfinity, "0:00")]
        public void TimeFormattingUsesWholeMinutesAndTwoDigitSeconds(float seconds, string expected)
            => Assert.That(ResultPanel.FormatTime(seconds), Is.EqualTo(expected));

        [TestCase(-1, "☆☆☆")]
        [TestCase(0, "☆☆☆")]
        [TestCase(1, "★☆☆")]
        [TestCase(2, "★★☆")]
        [TestCase(3, "★★★")]
        [TestCase(10, "★★★")]
        public void StarFormattingAlwaysHasThreeSlots(int stars, string expected)
            => Assert.That(ResultPanel.FormatStars(stars), Is.EqualTo(expected));
    }
}
