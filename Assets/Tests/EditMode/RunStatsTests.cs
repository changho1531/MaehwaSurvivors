using Game.Progression;
using NUnit.Framework;

namespace Game.Tests.EditMode
{
    public class RunStatsTests
    {
        [TestCase(0f, "00:00")]
        [TestCase(5.9f, "00:05")]
        [TestCase(65f, "01:05")]
        [TestCase(599.99f, "09:59")]
        [TestCase(3725f, "62:05")]
        [TestCase(-3f, "00:00")]
        public void Format(float seconds, string expected)
        {
            Assert.AreEqual(expected, RunStats.Format(seconds));
        }
    }
}
