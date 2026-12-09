using System;
using Fusion;
using UnityEngine;
namespace PhotonVR.V3 {
    public enum CosmeticSlot { Head, Face, Body, LeftHand, RightHand, Back, Badge }
    [Serializable] public sealed class WardrobeItem {
        public string id;
        public string displayName;
        public CosmeticSlot slot;
        public GameObject visual;
        public bool requiresEntitlement;
    }
    [RequireComponent(typeof(NetworkObject))]
    public sealed class Wardrobe:NetworkBehaviour {
        public const int MaxItems=64;
        [SerializeField] private WardrobeItem[] items=Array.Empty<WardrobeItem>();
        [Networked] public ulong Equipped {get;private set;}
        [Networked] private ulong Granted {get;set;}
        [Networked] private TickTimer Cooldown {get;set;}
        private bool ready;
        private ulong rendered=ulong.MaxValue;
        public int Count=>Mathf.Min(items.Length,MaxItems);
        public bool IsLocal=>ready&&(Runner.GameMode==GameMode.Shared?Object.HasStateAuthority:Object.HasInputAuthority);
        public WardrobeItem ItemAt(int index)=>index>=0&&index<Count?items[index]:null;
        public override void Spawned(){ready=true;rendered=ulong.MaxValue;Apply();}
        public override void Despawned(NetworkRunner runner,bool hasState){ready=false;}
        public override void Render(){if(ready&&rendered!=Equipped)Apply();}
        private void Apply(){
            rendered=Equipped;
            for(int i=0;i<Count;i++){var item=items[i];if(item!=null&&item.visual&&item.visual!=gameObject)item.visual.SetActive((Equipped&(1UL<<i))!=0);}
        }
        public bool CanEquip(int i){
            var item=ItemAt(i);return ready&&item!=null&&(!item.requiresEntitlement||(Runner.GameMode!=GameMode.Shared&&(Granted&(1UL<<i))!=0));
        }
        public bool IsEquipped(int i)=>ready&&i>=0&&i<Count&&(Equipped&(1UL<<i))!=0;
        public bool RequestToggle(int i){
            if(!IsLocal||!CanEquip(i))return false;RPC_Toggle(i);return true;
        }
        // Invoke exclusively on a trusted dedicated server after validating the player's PlayFab inventory.
        public bool SetVerifiedEntitlement(string id,bool granted){
            if(!ready||!Runner.IsServer||Runner.GameMode!=GameMode.Server||!Object.HasStateAuthority)return false;
            for(int i=0;i<Count;i++)if(items[i]!=null&&items[i].id==id){
                ulong bit=1UL<<i;Granted=granted?Granted|bit:Granted&~bit;
                if(!granted)Equipped&=~bit;return true;
            }
            return false;
        }
        [Rpc(RpcSources.All,RpcTargets.StateAuthority,HostMode=RpcHostMode.SourceIsHostPlayer)]
        private void RPC_Toggle(int i,RpcInfo info=default){
            var owner=Runner.GameMode==GameMode.Shared?Object.StateAuthority:Object.InputAuthority;
            if(!ready||info.Source==PlayerRef.None||info.Source!=owner||!CanEquip(i)||!Cooldown.ExpiredOrNotRunning(Runner))return;
            Cooldown=TickTimer.CreateFromSeconds(Runner,.15f);
            ulong bit=1UL<<i;
            if((Equipped&bit)!=0){Equipped&=~bit;return;}
            var selected=items[i];
            for(int n=0;n<Count;n++)if(items[n]!=null&&items[n].slot==selected.slot)Equipped&=~(1UL<<n);
            Equipped|=bit;
        }
    }
}
