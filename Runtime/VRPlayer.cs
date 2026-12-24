using System;
using Fusion;
using UnityEngine;
namespace PhotonVR.V3 {
    [RequireComponent(typeof(NetworkObject),typeof(NetworkTransform))]
    public sealed class VRPlayer:NetworkBehaviour {
        [SerializeField] private Transform head,body,leftHand,rightHand;
        [SerializeField] private GameObject[] localHiddenObjects=Array.Empty<GameObject>();
        [SerializeField] private GameObject[] freeCosmetics=Array.Empty<GameObject>();
        [Networked] public Vector3 BodyPosition {get;private set;}
        [Networked] public Quaternion BodyRotation {get;private set;}
        [Networked] public Vector3 LeftPosition {get;private set;}
        [Networked] public Vector3 RightPosition {get;private set;}
        [Networked] public Quaternion HeadRotation {get;private set;}
        [Networked] public Quaternion LeftRotation {get;private set;}
        [Networked] public Quaternion RightRotation {get;private set;}
        [Networked] public int CosmeticIndex {get;private set;}
        [Networked] private NetworkBool PoseReady {get;set;}
        [Networked] private TickTimer PoseCooldown {get;set;}
        private bool ready;private float nextSend;
        private int lastCosmetic=int.MinValue;
        public bool IsLocal=>ready&&(Runner.GameMode==GameMode.Shared?Object.HasStateAuthority:Object.HasInputAuthority);
        public override void Spawned(){
            ready=true;nextSend=0;lastCosmetic=int.MinValue;
            if(Object.HasStateAuthority)CosmeticIndex=-1;
            if(IsLocal){
                foreach(var item in localHiddenObjects)if(item)item.SetActive(false);
                VoiceBridge.SetTransmit(gameObject,false);
            }
        }
        public override void Despawned(NetworkRunner runner,bool hasState){ready=false;}
        // Shared mode owns its local avatar. Write poses directly at Fusion ticks,
        // instead of routing every pose back to itself via RPC.
        public override void FixedUpdateNetwork(){
            if(!IsLocal||Runner.GameMode!=GameMode.Shared||!Object.HasStateAuthority)return;
            var rig=LocalVRRig.Current;
            if(!rig||!rig.Tracked)return;
            var h=rig.head;
            ApplyPose(h.position,h.rotation,rig.BodyPosition-h.position,rig.BodyRotation,
                rig.leftHand.position-h.position,rig.leftHand.rotation,rig.rightHand.position-h.position,rig.rightHand.rotation,true);
        }
        public override void Render(){
            if(!ready)return;
            if(IsLocal){
                var rig=LocalVRRig.Current;
                if(rig&&rig.Tracked&&Runner.GameMode!=GameMode.Shared&&Time.unscaledTime>=nextSend){
                    nextSend=Time.unscaledTime+1f/30f;
                    var h=rig.head;
                    RPC_Pose(h.position,h.rotation,rig.BodyPosition-h.position,rig.BodyRotation,rig.leftHand.position-h.position,rig.leftHand.rotation,rig.rightHand.position-h.position,rig.rightHand.rotation);
                }
            }
            var localRig=IsLocal?LocalVRRig.Current:null;
            if(localRig&&localRig.Tracked&&ValidRigPose(localRig)){
                if(head)head.SetPositionAndRotation(localRig.head.position,localRig.head.rotation);
                if(body)body.SetPositionAndRotation(localRig.BodyPosition,localRig.BodyRotation);
                if(leftHand)leftHand.SetPositionAndRotation(localRig.leftHand.position,localRig.leftHand.rotation);
                if(rightHand)rightHand.SetPositionAndRotation(localRig.rightHand.position,localRig.rightHand.rotation);
            } else if(PoseReady){
                var a=1f-Mathf.Exp(-22f*Time.deltaTime);
                if(head){head.position=transform.position;head.rotation=Quaternion.Slerp(head.rotation,HeadRotation,a);}
                if(body){body.position=Vector3.Lerp(body.position,transform.position+BodyPosition,a);body.rotation=Quaternion.Slerp(body.rotation,BodyRotation,a);}
                if(leftHand){leftHand.position=Vector3.Lerp(leftHand.position,transform.position+LeftPosition,a);leftHand.rotation=Quaternion.Slerp(leftHand.rotation,LeftRotation,a);}
                if(rightHand){rightHand.position=Vector3.Lerp(rightHand.position,transform.position+RightPosition,a);rightHand.rotation=Quaternion.Slerp(rightHand.rotation,RightRotation,a);}
            }
            if(lastCosmetic!=CosmeticIndex){
                lastCosmetic=CosmeticIndex;
                for(int i=0;i<freeCosmetics.Length;i++)if(freeCosmetics[i])freeCosmetics[i].SetActive(i==lastCosmetic);
            }
        }
        public void SelectFreeCosmetic(int index){if(IsLocal)RPC_Cosmetic(index);}
        public bool SetMicrophone(bool enabled)=>IsLocal&&VoiceBridge.SetTransmit(gameObject,enabled);
        public void SetRemoteMuted(bool muted){
            if(!ready||IsLocal)return;
            foreach(var audio in GetComponentsInChildren<AudioSource>(true))audio.mute=muted;
        }
        private bool IsOwner(PlayerRef p)=>p!=PlayerRef.None&&p==(Runner.GameMode==GameMode.Shared?Object.StateAuthority:Object.InputAuthority);
        [Rpc(RpcSources.All,RpcTargets.StateAuthority,HostMode=RpcHostMode.SourceIsHostPlayer)]
        private void RPC_Cosmetic(int index,RpcInfo info=default){
            if(IsOwner(info.Source)&&index>=-1&&index<freeCosmetics.Length)CosmeticIndex=index;
        }
        [Rpc(RpcSources.All,RpcTargets.StateAuthority,Channel=RpcChannel.Unreliable,HostMode=RpcHostMode.SourceIsHostPlayer)]
        private void RPC_Pose(Vector3 h,Quaternion hr,Vector3 b,Quaternion br,Vector3 l,Quaternion lr,Vector3 r,Quaternion rr,RpcInfo info=default){
            if(!IsOwner(info.Source)||!PoseCooldown.ExpiredOrNotRunning(Runner))return;
            PoseCooldown=TickTimer.CreateFromTicks(Runner,1);
            ApplyPose(h,hr,b,br,l,lr,r,rr,false);
        }
        private void ApplyPose(Vector3 h,Quaternion hr,Vector3 b,Quaternion br,Vector3 l,Quaternion lr,Vector3 r,Quaternion rr,bool shared){
            if(!Good(h,100000)||!Good(b,3)||!Good(l,3)||!Good(r,3)||!Good(hr)||!Good(br)||!Good(lr)||!Good(rr))return;
            // Shared is client-authoritative; Host remains bounded per accepted update.
            transform.position=shared||!PoseReady?h:Vector3.MoveTowards(transform.position,h,12f*Mathf.Max(Runner.DeltaTime,1f/30f));
            HeadRotation=hr.normalized;BodyPosition=b;BodyRotation=br.normalized;LeftPosition=l;RightPosition=r;LeftRotation=lr.normalized;RightRotation=rr.normalized;PoseReady=true;
        }
        private static bool ValidRigPose(LocalVRRig rig){
            var h=rig.head.position;
            return Good(h,100000)&&Good(rig.BodyPosition-h,3)&&Good(rig.leftHand.position-h,3)&&Good(rig.rightHand.position-h,3)&&
                Good(rig.head.rotation)&&Good(rig.BodyRotation)&&Good(rig.leftHand.rotation)&&Good(rig.rightHand.rotation);
        }
        private static bool Good(Vector3 p,float max)=>p.sqrMagnitude<=max*max;
        private static bool Good(Quaternion q)=>Mathf.Abs(Quaternion.Dot(q,q)-1)<.1f;
    }
}
