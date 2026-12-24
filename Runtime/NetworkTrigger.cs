using Fusion;
using UnityEngine;
using UnityEngine.Events;
namespace PhotonVR.V3 {
    [RequireComponent(typeof(NetworkObject))]
    [DisallowMultipleComponent]
    public sealed class NetworkTrigger:NetworkBehaviour {
        [SerializeField] private NetworkTriggerMode mode=NetworkTriggerMode.Toggle;
        [SerializeField] private string acceptedTag="FC";
        [SerializeField] private HandSide handSide=HandSide.Either;
        [SerializeField,Range(0.1f,5f)] private float cooldown=.35f;
        [SerializeField,Range(.1f,30f)] private float pulseSeconds=2;
        [SerializeField,Range(.5f,8f)] private float maxPlayerDistance=3;
        [SerializeField] private UnityEvent onActivated=new UnityEvent();
        [SerializeField] private UnityEvent onDeactivated=new UnityEvent();
        [Networked] public NetworkBool Active{get;private set;}
        [Networked] public NetworkBool Consumed{get;private set;}
        [Networked] public int ActivationCount{get;private set;}
        [Networked] private TickTimer Cooldown{get;set;}
        [Networked] private TickTimer PulseTimer{get;set;}
        private bool ready,presented,lastState;
        private float nextLocalRequest;
        public bool Ready=>ready;
        public bool IsActive=>ready&&Active;
        public UnityEvent Activated=>onActivated;
        public UnityEvent Deactivated=>onDeactivated;
        public override void Spawned(){ready=true;presented=false;nextLocalRequest=0;}
        public override void Despawned(NetworkRunner runner,bool hasState){ready=false;presented=false;}
        private void OnTriggerEnter(Collider other){
            if(HandTag.Matches(other,acceptedTag,handSide,false))RequestActivation();
        }
        public bool RequestActivation(){
            if(!ready||!Runner.IsRunning||Runner.LocalPlayer==PlayerRef.None||Time.unscaledTime<nextLocalRequest)return false;
            if(!Runner.TryGetPlayerObject(Runner.LocalPlayer,out var avatar)||!avatar)return false;
            float distance=(avatar.transform.position-transform.position).sqrMagnitude;
            if(float.IsNaN(distance)||float.IsInfinity(distance)||distance>Mathf.Clamp(maxPlayerDistance,.5f,8)*Mathf.Clamp(maxPlayerDistance,.5f,8))return false;
            nextLocalRequest=Time.unscaledTime+Mathf.Clamp(cooldown,.1f,5f);
            RPC_Activate();return true;
        }
        [Rpc(RpcSources.All,RpcTargets.StateAuthority,HostMode=RpcHostMode.SourceIsHostPlayer)]
        private void RPC_Activate(RpcInfo info=default){
            if(!ready||!Object.HasStateAuthority||info.Source==PlayerRef.None)return;
            bool hasAvatar=Runner.TryGetPlayerObject(info.Source,out var avatar)&&avatar;
            if(!hasAvatar)return;
            float squared=(avatar.transform.position-transform.position).sqrMagnitude;
            if(!NetworkTriggerPolicy.CanActivate(mode,Active,Consumed,Cooldown.ExpiredOrNotRunning(Runner),true,squared,Mathf.Clamp(maxPlayerDistance,.5f,8)))return;
            Cooldown=TickTimer.CreateFromSeconds(Runner,Mathf.Clamp(cooldown,.1f,5));
            Active=NetworkTriggerPolicy.NextState(mode,Active);
            if(ActivationCount<int.MaxValue)ActivationCount++;
            if(mode==NetworkTriggerMode.Once)Consumed=true;
            if(mode==NetworkTriggerMode.Pulse)PulseTimer=TickTimer.CreateFromSeconds(Runner,Mathf.Clamp(pulseSeconds,.1f,30));
        }
        public override void FixedUpdateNetwork(){
            if(ready&&Object.HasStateAuthority&&mode==NetworkTriggerMode.Pulse&&Active&&PulseTimer.ExpiredOrNotRunning(Runner)){
                Active=false;PulseTimer=default;
            }
        }
        public override void Render(){
            if(!ready)return;
            bool state=Active;
            if(presented&&state==lastState)return;
            presented=true;lastState=state;
            // Initial and changed state, on every peer, including late joiners. Presentation only.
            if(state)onActivated.Invoke();else onDeactivated.Invoke();
        }
    }
}
