using NUnit.Framework;
namespace PhotonVR.V3.Tests {
    public class InteractionPolicyTests {
        [TestCase(InteractionMode.OwnerOnly,true,false,true)]
        [TestCase(InteractionMode.OwnerOnly,false,true,false)]
        [TestCase(InteractionMode.OwnerOnly,false,false,false)]
        [TestCase(InteractionMode.SharedInteraction,false,false,true)]
        [TestCase(InteractionMode.ServerControlled,true,false,false)]
        [TestCase(InteractionMode.ServerControlled,false,true,true)]
        public void Permissions(InteractionMode mode,bool owner,bool trusted,bool expected){
            Assert.AreEqual(expected,InteractionPolicy.Allows(mode,owner,trusted));
        }
    }
}
