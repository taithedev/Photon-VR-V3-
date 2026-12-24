using UnityEngine;
using UnityEngine.XR;
namespace PhotonVR.V3 {
    [RequireComponent(typeof(LocalVRRig))]
    public sealed class DemoRigDriver : MonoBehaviour {
        [SerializeField] private bool useXRWhenTracked=true;
        [SerializeField] private float desktopSpeed=3;
        private LocalVRRig rig;
        public bool XRActive {get;private set;}
        private void Awake(){rig=GetComponent<LocalVRRig>();}
        private void Update(){
            if(!rig||!rig.head||!rig.leftHand||!rig.rightHand)return;
            bool wasXR=XRActive;
            XRActive=useXRWhenTracked&&XRSettings.isDeviceActive;
            if(XRActive){
                bool h=Track(XRNode.Head,rig.head),l=Track(XRNode.LeftHand,rig.leftHand),r=Track(XRNode.RightHand,rig.rightHand);
                rig.TrackingValid=h&&l&&r;
                return;
            }
            if(wasXR){
                rig.head.localPosition=new Vector3(0,1.65f,0);rig.head.localRotation=Quaternion.identity;
                rig.leftHand.localPosition=new Vector3(-.35f,1.35f,.35f);rig.leftHand.localRotation=Quaternion.identity;
                rig.rightHand.localPosition=new Vector3(.35f,1.35f,.35f);rig.rightHand.localRotation=Quaternion.identity;
            }
            rig.TrackingValid=true;
            #if ENABLE_LEGACY_INPUT_MANAGER
            if(!DemoRoomPanel.EditingText) {
                float x=(Input.GetKey(KeyCode.D)?1:0)-(Input.GetKey(KeyCode.A)?1:0);
                float z=(Input.GetKey(KeyCode.W)?1:0)-(Input.GetKey(KeyCode.S)?1:0);
                transform.Translate(Vector3.ClampMagnitude(new Vector3(x,0,z),1)*desktopSpeed*Time.deltaTime,Space.Self);
                float turn=(Input.GetKey(KeyCode.E)?1:0)-(Input.GetKey(KeyCode.Q)?1:0);
                transform.Rotate(0,turn*85*Time.deltaTime,0);
            }
            #endif
        }
        public void Step(float x,float z){
            if(!XRActive)transform.Translate(new Vector3(x,0,z)*.35f,Space.Self);
        }
        public void Turn(float angle){if(!XRActive)transform.Rotate(0,angle,0);}
        private static bool Track(XRNode node,Transform target){
            var device=InputDevices.GetDeviceAtXRNode(node);
            if(!device.isValid||!device.TryGetFeatureValue(CommonUsages.devicePosition,out Vector3 pos)||
               !device.TryGetFeatureValue(CommonUsages.deviceRotation,out Quaternion rot))return false;
            if(device.TryGetFeatureValue(CommonUsages.isTracked,out bool tracked)&&!tracked)return false;
            target.localPosition=pos;target.localRotation=rot;return true;
        }
    }
}
