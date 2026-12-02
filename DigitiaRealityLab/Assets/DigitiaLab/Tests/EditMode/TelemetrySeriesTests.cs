using Digitia.Lab.Telemetry;
using NUnit.Framework;

namespace Digitia.Lab.Tests
{
    public class TelemetrySeriesTests
    {
        [Test]
        public void KeepsInsertionOrderBeforeWrapping()
        {
            var s = new TelemetrySeries<int>(4);
            s.Add(1); s.Add(2); s.Add(3);
            Assert.AreEqual(3, s.Count);
            Assert.AreEqual(1, s[0]);
            Assert.AreEqual(3, s[2]);
            Assert.AreEqual(3, s.Latest);
        }

        [Test]
        public void DropsOldestWhenFull()
        {
            var s = new TelemetrySeries<int>(3);
            for (int i = 1; i <= 5; i++) s.Add(i);
            Assert.AreEqual(3, s.Count);
            Assert.AreEqual(3, s[0]);
            Assert.AreEqual(4, s[1]);
            Assert.AreEqual(5, s[2]);
            Assert.AreEqual(5, s.Latest);
        }

        [Test]
        public void ClearEmptiesSeries()
        {
            var s = new TelemetrySeries<float>(3);
            s.Add(1f); s.Add(2f); s.Add(3f); s.Add(4f);
            s.Clear();
            Assert.AreEqual(0, s.Count);
            Assert.AreEqual(0f, s.Latest);
            s.Add(7f);
            Assert.AreEqual(7f, s[0]);
        }
    }
}
