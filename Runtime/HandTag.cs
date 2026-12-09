using UnityEngine;
namespace PhotonVR.V3 {
    public enum HandSide { Left, Right, Either }
    // Add to the local tracked hand or finger collider. Never attach to remote avatar colliders.
    [DisallowMultipleComponent]
    public sealed class HandTag:MonoBehaviour {
        public string label="FC";
        public HandSide side=HandSide.Either;
        public bool localInput=true;
        public static bool Matches(Collider other,string accepted,HandSide side,bool allowUnityTag){
            if(!other)return false;
            var hand=other.GetComponentInParent<HandTag>();
            if(hand)return hand.localInput&&(side==HandSide.Either||hand.side==side)&&
                (string.IsNullOrEmpty(accepted)||string.Equals(hand.label,accepted,System.StringComparison.Ordinal));
            // Legacy Unity tags are opt-in; developers must ensure remote colliders never use the tag.
            return allowUnityTag&&side==HandSide.Either&&!string.IsNullOrEmpty(accepted)&&other.tag==accepted;
        }
    }
}
