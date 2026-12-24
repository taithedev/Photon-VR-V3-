// Minimal field-shape fixtures for optional integration; not the GorillaLocomotion code.
namespace GorillaLocomotion {
    public sealed class Player:UnityEngine.MonoBehaviour {
        public UnityEngine.SphereCollider headCollider;
        public UnityEngine.CapsuleCollider bodyCollider;
        public UnityEngine.Transform leftHandTransform,rightHandTransform,leftHandFollower,rightHandFollower;
    }
}
namespace Unity.XR.CoreUtils {
    public sealed class XROrigin:UnityEngine.MonoBehaviour {
        public UnityEngine.Camera Camera {get;set;}
    }
}
