using NUnit.Framework;
using UnityEngine;
namespace PhotonVR.V3.Tests {
    public class HandTagTests {
        [Test] public void OnlyMatchingLocalHands(){
            var go=new GameObject("Hand");
            try{
                var collider=go.AddComponent<BoxCollider>();var tag=go.AddComponent<HandTag>();
                tag.label="FC";tag.side=HandSide.Left;
                Assert.IsTrue(HandTag.Matches(collider,"FC",HandSide.Left,false));
                Assert.IsFalse(HandTag.Matches(collider,"Other",HandSide.Left,false));
                Assert.IsFalse(HandTag.Matches(collider,"FC",HandSide.Right,false));
                tag.localInput=false;Assert.IsFalse(HandTag.Matches(collider,"FC",HandSide.Either,true));
            }finally{Object.DestroyImmediate(go);}
        }
    }
}
