using UnityEngine;
namespace PhotonVR.V3 {
    public sealed class AvatarNameBillboard : MonoBehaviour {
        private void LateUpdate(){
            var cam=Camera.main;
            if(!cam)return;
            var direction=transform.position-cam.transform.position;
            if(direction.sqrMagnitude>0.001f)transform.rotation=Quaternion.LookRotation(direction,Vector3.up);
        }
    }
}
