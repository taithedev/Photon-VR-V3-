using UnityEngine;
namespace PhotonVR.V3 {
    public sealed class LocalVRRig:MonoBehaviour {
        public Transform head,leftHand,rightHand;
        public static LocalVRRig Current {get;private set;}
        private void OnEnable(){Current=this;}
        private void OnDisable(){if(Current==this)Current=null;}
    }
}
