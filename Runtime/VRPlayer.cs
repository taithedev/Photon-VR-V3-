using System;
using Fusion;
using UnityEngine;
namespace PhotonVR.V3 {
    [RequireComponent(typeof(NetworkObject),typeof(NetworkTransform))]
    public sealed class VRPlayer:NetworkBehaviour {
        [SerializeField] private Transform head,leftHand,rightHand;
        [SerializeField] private GameObject[] localHiddenObjects=Array.Empty<GameObject>();
        [SerializeField] private GameObject[] freeCosmetics=Array.Empty<GameObject>();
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
            ready=true;
            if(Object.HasStateAuthority)CosmeticIndex=-1;
            if(IsLocal){
                foreach(var item in localHiddenObjects)if(item)item.SetActive(false);
                VoiceBridge.SetTransmit(gameObject,false);
            }
        }
        public override void Despawned(NetworkRunner runner,bool hasState){ready=false;}
        public override void Render(){
            if(!ready)return;
            if(IsLocal){
                var rig=LocalVRRig.Current;
                if(rig&&rig.head&&rig.leftHand&&rig.rightHand&&Time.unscaledTime>=nextSend){
                    nextSend=Time.unscaledTime+1f/30f;
                    var h=rig.head;
                    RPC_Pose(h.position,h.rotation,rig.leftHand.position-h.position,rig.leftHand.rotation,rig.rightHand.position-h.position,rig.rightHand.rotation);
                }
            }
            if(PoseReady){
                var a=1f-Mathf.Exp(-22f*Time.deltaTime);
                if(head)head.rotation=Quaternion.Slerp(head.rotation,HeadRotation,a);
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
        private void RPC_Pose(Vector3 h,Quaternion hr,Vector3 l,Quaternion lr,Vector3 r,Quaternion rr,RpcInfo info=default){
            if(!IsOwner(info.Source)||!Good(h,100000)||!Good(l,3)||!Good(r,3)||!Good(hr)||!Good(lr)||!Good(rr)||!PoseCooldown.ExpiredOrNotRunning(Runner))return;
            PoseCooldown=TickTimer.CreateFromTicks(Runner,1);
            transform.position=PoseReady?Vector3.MoveTowards(transform.position,h,12f*Runner.DeltaTime):h;
            HeadRotation=hr.normalized;LeftPosition=l;RightPosition=r;LeftRotation=lr.normalized;RightRotation=rr.normalized;PoseReady=true;
        }
        private static bool Good(Vector3 p,float max)=>p.sqrMagnitude<=max*max;
        private static bool Good(Quaternion q)=>Mathf.Abs(Quaternion.Dot(q,q)-1)<.1f;
    }
}
