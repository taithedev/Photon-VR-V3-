using System.Collections.Generic;
using UnityEngine;
namespace PhotonVR.V3 {
    [DisallowMultipleComponent]
    public sealed class LocalVRRig:MonoBehaviour {
        public Transform head,body,leftHand,rightHand;
        [SerializeField] private string displayName="Player";
        [SerializeField] private bool autoFindLocomotion=true;
        [SerializeField] private MonoBehaviour locomotionSource;
        [SerializeField] private Transform locomotionRoot;
        [SerializeField] private bool useCollisionFollowingHands;
        [SerializeField] private bool managerFallback;
        public MonoBehaviour LocomotionSource=>locomotionSource;
        public Transform LocomotionRoot=>locomotionRoot;
        public bool UseCollisionFollowingHands=>useCollisionFollowingHands;
        public string BindingStatus{get;private set;}="Not scanned";
        public string DisplayName {get=>displayName;set=>displayName=AvatarNamePolicy.Normalize(value);}
        public bool TrackingValid {get;set;}=true;
        public bool HasRequiredAnchors=>head&&leftHand&&rightHand&&head!=leftHand&&head!=rightHand&&leftHand!=rightHand&&
            GorillaRigResolver.IsLocalAnchor(head)&&GorillaRigResolver.IsLocalAnchor(leftHand)&&GorillaRigResolver.IsLocalAnchor(rightHand);
        public bool Tracked=>TrackingValid&&HasRequiredAnchors;
        private static readonly List<LocalVRRig> Active=new List<LocalVRRig>();
        public static LocalVRRig Current {
            get{
                LocalVRRig best=null;int bestScore=-1;bool tied=false;
                foreach(var rig in Active){
                    if(!rig||!rig.isActiveAndEnabled)continue;
                    int score=(rig.Tracked?4:0)+(rig.managerFallback?0:2);
                    if(score>bestScore){best=rig;bestScore=score;tied=false;}
                    else if(score==bestScore)tied=true;
                }
                return tied?null:best;
            }
        }
        private float nextScan;
        private void OnEnable(){
            if(!Active.Contains(this))Active.Add(this);
            if(autoFindLocomotion&&!HasRequiredAnchors)AutoBind();
        }
        private void OnDisable(){Active.Remove(this);}
        private void Update(){
            if(!autoFindLocomotion||HasRequiredAnchors||Time.unscaledTime<nextScan)return;
            nextScan=Time.unscaledTime+2;
            AutoBind();
        }
        public string AutoBind(){
            nextScan=Time.unscaledTime+2;
            BindingStatus=GorillaRigResolver.Bind(this,locomotionSource?System.Array.Empty<MonoBehaviour>():FindObjectsOfType<MonoBehaviour>());
            return BindingStatus;
        }
        public void MarkManagerFallback(){managerFallback=true;}
        public Vector3 BodyPosition => GorillaRigResolver.IsLocalAnchor(body)?body.position:head.position+Vector3.down*.45f;
        public Quaternion BodyRotation => GorillaRigResolver.IsLocalAnchor(body)?body.rotation:Quaternion.Euler(0,head.eulerAngles.y,0);
    }
}
