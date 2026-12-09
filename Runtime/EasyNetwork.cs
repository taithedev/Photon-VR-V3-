using System;
using Fusion;
using UnityEngine;
namespace PhotonVR.V3 {
    [DisallowMultipleComponent,RequireComponent(typeof(NetworkObject),typeof(NetworkTransform))]
    public sealed class EasyNetwork:NetworkBehaviour {
        public const int MaxChildren=24;
        [SerializeField] private InteractionMode mode=InteractionMode.OwnerOnly;
        [SerializeField] private bool includeChildren=true;
        [SerializeField,Min(0.1f)] private float maxGrabDistance=3f,maxSpeed=12f;
        [SerializeField] private Transform[] nodes=Array.Empty<Transform>();
        [Networked] public PlayerRef Owner {get;private set;}
        [Networked] public PlayerRef Holder {get;private set;}
        [Networked] private NetworkBool Initialized {get;set;}
        [Networked] private TickTimer Lease {get;set;}
        [Networked,Capacity(MaxChildren)] private NetworkArray<Vector3> Positions=>default;
        [Networked,Capacity(MaxChildren)] private NetworkArray<Quaternion> Rotations=>default;
        [Networked,Capacity(MaxChildren)] private NetworkArray<Vector3> Scales=>default;
        [Networked,Capacity(MaxChildren)] private NetworkArray<NetworkBool> Active=>default;
        private bool ready;
        [Networked] private TickTimer PoseCooldown {get;set;}
        private float nextSend;
        public InteractionMode Mode=>mode;
        public bool IsHeldLocally=>ready&&Holder==Runner.LocalPlayer&&Holder!=PlayerRef.None;
        public void PrepareHierarchy(){
            var list=new System.Collections.Generic.List<Transform>();
            if(includeChildren) Collect(transform,list);
            if(list.Count>MaxChildren) throw new InvalidOperationException("EasyNetwork supports up to "+MaxChildren+" children. Split the hierarchy.");
            nodes=list.ToArray();
        }
        private static void Collect(Transform parent,System.Collections.Generic.List<Transform> result){
            foreach(Transform child in parent){
                if(child.GetComponent<NetworkObject>()) continue;
                result.Add(child);Collect(child,result);
            }
        }
        private void Reset(){PrepareHierarchy();}
        public override void Spawned(){
            if(nodes==null||nodes.Length>MaxChildren){Debug.LogError("Invalid EasyNetwork hierarchy.",this);return;}
            ready=true;
            if(Object.HasStateAuthority&&!Initialized){
                Owner=Runner.GameMode==GameMode.Shared?Object.StateAuthority:Object.InputAuthority;
                Holder=PlayerRef.None; Capture();Initialized=true;
            }
        }
        public override void Despawned(NetworkRunner runner,bool hasState){ready=false;}
        public override void FixedUpdateNetwork(){
            if(!ready||!Object.HasStateAuthority)return;
            if(Holder!=PlayerRef.None&&Lease.Expired(Runner)){Holder=PlayerRef.None;Lease=default;}
            Capture();
        }
        private void Capture(){
            for(int i=0;i<nodes.Length;i++){
                var n=nodes[i];if(!n)continue;
                Positions.Set(i,n.localPosition);Rotations.Set(i,n.localRotation);
                Scales.Set(i,n.localScale);Active.Set(i,n.gameObject.activeSelf);
            }
        }
        public override void Render(){
            if(!ready||Object.HasStateAuthority||!Initialized)return;
            for(int i=0;i<nodes.Length;i++){
                var n=nodes[i];if(!n)continue;
                n.localPosition=Positions[i];n.localRotation=Rotations[i];n.localScale=Scales[i];
                if(n.gameObject.activeSelf!=Active[i])n.gameObject.SetActive(Active[i]);
            }
        }
        public bool RequestGrab(){
            if(!ready||mode==InteractionMode.ServerControlled||(mode==InteractionMode.OwnerOnly&&Owner!=Runner.LocalPlayer))return false;
            RPC_Grab();return true; // request queued; wait for IsHeldLocally
        }
        public void ReleaseGrab(){if(ready)RPC_Release();}
        public bool SendPose(Vector3 position,Quaternion rotation){
            if(!IsHeldLocally||Time.unscaledTime<nextSend||!Valid(position,rotation))return false;
            nextSend=Time.unscaledTime+1f/30f;
            RPC_Pose(position,rotation);return true;
        }
        public bool SetAuthoritativePose(Vector3 position,Quaternion rotation){
            if(!ready||!Object.HasStateAuthority||!Valid(position,rotation))return false;
            if(mode==InteractionMode.ServerControlled&&!Runner.IsServer)return false;
            transform.SetPositionAndRotation(position,rotation.normalized);return true;
        }
        [Rpc(RpcSources.All,RpcTargets.StateAuthority,HostMode=RpcHostMode.SourceIsHostPlayer)]
        private void RPC_Grab(RpcInfo info=default){
            var p=info.Source;
            if(!ready||p==PlayerRef.None||!InteractionPolicy.Allows(mode,p==Owner,false))return;
            if(Holder!=PlayerRef.None&&Holder!=p&&!Lease.Expired(Runner))return;
            if(!NearPlayer(p,transform.position))return;
            Holder=p;Lease=TickTimer.CreateFromSeconds(Runner,1.5f);
        }
        [Rpc(RpcSources.All,RpcTargets.StateAuthority,HostMode=RpcHostMode.SourceIsHostPlayer)]
        private void RPC_Release(RpcInfo info=default){
            if(info.Source!=PlayerRef.None&&info.Source==Holder){Holder=PlayerRef.None;Lease=default;}
        }
        [Rpc(RpcSources.All,RpcTargets.StateAuthority,Channel=RpcChannel.Unreliable,HostMode=RpcHostMode.SourceIsHostPlayer)]
        private void RPC_Pose(Vector3 p,Quaternion q,RpcInfo info=default){
            if(info.Source==PlayerRef.None||info.Source!=Holder||Lease.Expired(Runner)||!Valid(p,q)||!NearPlayer(info.Source,p))return;
            // Limit movement per simulation tick, even if the sender floods requests.
            if(!PoseCooldown.ExpiredOrNotRunning(Runner))return;
            PoseCooldown=TickTimer.CreateFromTicks(Runner,1);
            var step=Mathf.Max(.01f,maxSpeed)*Runner.DeltaTime;
            transform.SetPositionAndRotation(Vector3.MoveTowards(transform.position,p,step),q.normalized);
            Lease=TickTimer.CreateFromSeconds(Runner,1.5f);
        }
        private bool NearPlayer(PlayerRef p,Vector3 target){
            return Runner.TryGetPlayerObject(p,out var player)&&player&&
                (player.transform.position-target).sqrMagnitude<=maxGrabDistance*maxGrabDistance;
        }
        private static bool Finite(float v)=>!float.IsNaN(v)&&!float.IsInfinity(v);
        private static bool Valid(Vector3 p,Quaternion q)=>Finite(p.x)&&Finite(p.y)&&Finite(p.z)&&
            Finite(q.x)&&Finite(q.y)&&Finite(q.z)&&Finite(q.w)&&
            Mathf.Abs(p.x)<100000&&Mathf.Abs(p.y)<100000&&Mathf.Abs(p.z)<100000&&
            Mathf.Abs(Quaternion.Dot(q,q)-1f)<.1f;
    }
}
