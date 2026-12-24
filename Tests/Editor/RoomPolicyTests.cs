using NUnit.Framework;
using System;

namespace PhotonVR.V3.Tests {
    public sealed class RoomPolicyTests {
        [TestCase("abc12","ABC12")]
        [TestCase(" VR123_ ","VR123_")]
        [TestCase("foo-bar","FOO-BAR")]
        public void NormalizesHiddenCode(string text,string expected) => Assert.AreEqual(expected,RoomPolicy.NormalizeCode(text));
        [TestCase("")]
        [TestCase("bad code")]
        [TestCase("a/b")]
        public void RefusesInvalidCode(string text) => Assert.Throws<ArgumentException>(() => RoomPolicy.NormalizeCode(text));
        [Test]
        public void CapacityRules() {
            Assert.IsNull(RoomPolicy.ToFusionCapacity(0));
            Assert.AreEqual(1,RoomPolicy.ToFusionCapacity(1));
            Assert.AreEqual(255,RoomPolicy.ToFusionCapacity(255));
            Assert.Throws<ArgumentOutOfRangeException>(()=>RoomPolicy.ToFusionCapacity(-1));
            Assert.Throws<ArgumentOutOfRangeException>(()=>RoomPolicy.ToFusionCapacity(256));
        }
        [Test]
        public void JoinOnlyAndRegionRules() {
            Assert.IsFalse(RoomPolicy.CreateIfMissing(true,false));
            Assert.IsTrue(RoomPolicy.CreateIfMissing(true,null));
            Assert.IsFalse(RoomPolicy.CreateIfMissing(false,null));
            Assert.IsTrue(RoomPolicy.SameRegion("us","US"));
            Assert.IsFalse(RoomPolicy.SameRegion("us","eu"));
            Assert.IsFalse(RoomPolicy.SameRegion("us",""));
            Assert.IsNull(RoomPolicy.NormalizeSession(null,false));
            Assert.AreEqual("Exact-Name",RoomPolicy.NormalizeSession("Exact-Name",false));
        }
    }
}
