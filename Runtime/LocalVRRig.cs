using UnityEngine;
namespace PhotonVR.V3 {
    public sealed class LocalVRRig:MonoBehaviour {
        public Transform head,body,leftHand,rightHand;
        [SerializeField] private string displayName="Player";
        public string DisplayName {get=>displayName;set=>displayName=AvatarNamePolicy.Normalize(value);}
        public bool TrackingValid {get;set;}=true;
        public bool Tracked => TrackingValid && head && leftHand && rightHand;
        public static LocalVRRig Current {get;private set;}
        private void OnEnable(){
            if(Current&&Current!=this){Debug.LogWarning("Photon VR: only one local rig should be active.");return;}
            Current=this;
        }
        private void OnDisable(){if(Current==this)Current=null;}
        public Vector3 BodyPosition => body?body.position:head.position+Vector3.down*.45f;
        public Quaternion BodyRotation => body?body.rotation:Quaternion.Euler(0,head.eulerAngles.y,0);
    }
}
