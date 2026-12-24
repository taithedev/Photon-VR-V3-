using Fusion;
using UnityEngine;
namespace PhotonVR.V3 {
    [RequireComponent(typeof(NetworkObject))]
    public sealed class PlayerAppearance:NetworkBehaviour {
        [SerializeField] private Renderer[] tintTargets;
        [SerializeField] private string colorProperty="_BaseColor";
        [Networked] public Color32 Tint {get;private set;}
        [Networked] private TickTimer Cooldown {get;set;}
        private MaterialPropertyBlock block;
        private Color32 previous;
        private bool ready,applied;
        public override void Spawned(){ready=true;applied=false;if(Object.HasStateAuthority)Tint=new Color32(255,255,255,255);}
        public override void Despawned(NetworkRunner runner,bool hasState){ready=false;}
        public bool SetColor(Color32 value){
            if(!ready||!(Runner.GameMode==GameMode.Shared?Object.HasStateAuthority:Object.HasInputAuthority))return false;
            RPC_Color(value);return true;
        }
        [Rpc(RpcSources.All,RpcTargets.StateAuthority,HostMode=RpcHostMode.SourceIsHostPlayer)]
        private void RPC_Color(Color32 value,RpcInfo info=default){
            var owner=Runner.GameMode==GameMode.Shared?Object.StateAuthority:Object.InputAuthority;
            if(info.Source==PlayerRef.None||info.Source!=owner||!Cooldown.ExpiredOrNotRunning(Runner))return;
            Cooldown=TickTimer.CreateFromSeconds(Runner,.25f);value.a=255;Tint=value;
        }
        public override void Render(){
            if(!ready||(applied&&previous.Equals(Tint)))return;previous=Tint;applied=true;
            if(block==null)block=new MaterialPropertyBlock();
            if(tintTargets==null)return;
            foreach(var target in tintTargets)if(target){target.GetPropertyBlock(block);block.SetColor(colorProperty,Tint);block.SetColor("_Color",Tint);block.SetColor("_BaseColor",Tint);target.SetPropertyBlock(block);}
        }
    }
}
