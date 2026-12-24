using Fusion;
using UnityEngine;
namespace PhotonVR.V3 {
    [RequireComponent(typeof(NetworkObject))]
    public sealed class AvatarIdentity : NetworkBehaviour {
        [SerializeField] private TextMesh nameText;
        [SerializeField] private bool hideLocalName = true;
        [Networked, Capacity(32)] public string DisplayName { get; private set; }
        [Networked] private TickTimer NameCooldown { get; set; }
        private bool ready;
        private float nextRequest;
        private string displayed;
        private bool Local => ready && (Runner.GameMode==GameMode.Shared?Object.HasStateAuthority:Object.HasInputAuthority);
        public override void Spawned() {
            ready=true;displayed=null;nextRequest=0;
            if(Object.HasStateAuthority)DisplayName="Player";
            if(nameText) {
                nameText.richText=false;
                if(Local&&hideLocalName)nameText.gameObject.SetActive(false);
            }
        }
        public override void Despawned(NetworkRunner runner,bool hasState) { ready=false; }
        public override void FixedUpdateNetwork(){
            if(Local&&Runner.GameMode==GameMode.Shared&&LocalVRRig.Current&&NameCooldown.ExpiredOrNotRunning(Runner)){
                NameCooldown=TickTimer.CreateFromSeconds(Runner,.75f);
                DisplayName=AvatarNamePolicy.Normalize(LocalVRRig.Current.DisplayName);
            }
        }
        public override void Render() {
            if(!ready)return;
            if(Local && Runner.GameMode!=GameMode.Shared && LocalVRRig.Current && Time.unscaledTime>=nextRequest) {
                nextRequest=Time.unscaledTime+1f;
                string requested=AvatarNamePolicy.Normalize(LocalVRRig.Current.DisplayName);
                if(requested!=DisplayName) RPC_Name(requested);
            }
            string label=AvatarNamePolicy.Normalize(DisplayName);
            if(nameText&&label!=displayed) { nameText.text=label;displayed=label; }
        }
        [Rpc(RpcSources.All,RpcTargets.StateAuthority,HostMode=RpcHostMode.SourceIsHostPlayer)]
        private void RPC_Name(string requested,RpcInfo info=default) {
            var owner=Runner.GameMode==GameMode.Shared?Object.StateAuthority:Object.InputAuthority;
            if(!ready||info.Source==PlayerRef.None||info.Source!=owner||!NameCooldown.ExpiredOrNotRunning(Runner))return;
            NameCooldown=TickTimer.CreateFromSeconds(Runner,.75f);
            DisplayName=AvatarNamePolicy.Normalize(requested);
        }
    }
}
