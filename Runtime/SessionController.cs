using System;
using System.Threading.Tasks;
using UnityEngine;
namespace PhotonVR.V3 {
    [RequireComponent(typeof(NetworkSession))]
    public sealed class SessionController:MonoBehaviour {
        [SerializeField] private string titleId;
        [SerializeField] private bool allowDevelopmentGuest;
        private PlayFabSession identity;
        private bool busy;
        private NetworkSession Session=>GetComponent<NetworkSession>();
        public string State {get;private set;}="Sign in to connect";
        public void SetIdentity(PlayFabSession value){if(busy)throw new InvalidOperationException("Connection in progress.");identity=value;State="Signed in";}
        public async Task<bool> DevelopmentLoginAsync(){
            if(!allowDevelopmentGuest||!Debug.isDebugBuild||busy)return false;
            busy=true;
            try{
                var key="PhotonVRV3.Guest."+titleId;
                var id=PlayerPrefs.GetString(key,"");
                if(string.IsNullOrEmpty(id)){id=Guid.NewGuid().ToString("N")+Guid.NewGuid().ToString("N");PlayerPrefs.SetString(key,id);PlayerPrefs.Save();}
                identity=await PlayFabSession.LoginGuestAsync(titleId,id);State="Signed in";return true;
            }catch(Exception e){State=e.Message;return false;}finally{busy=false;}
        }
        public async Task ConnectAsync(string room,bool privateRoom){
            if(busy)return;
            if(identity==null&&!await DevelopmentLoginAsync()){State="Sign in required";return;}
            busy=true;
            try{
                if(Session.Runner)await Session.LeaveAsync();
                if(privateRoom&&string.IsNullOrWhiteSpace(room))throw new ArgumentException("Enter a room code.");
                State="Connecting";
                await Session.JoinAsync(identity,room,Fusion.GameMode.Shared,privateRoom);
                State="Connected: "+Session.Runner.SessionInfo.Name;
            }catch(Exception e){State=e.Message;}finally{busy=false;}
        }
        public async Task DisconnectAsync(){
            if(busy)return;busy=true;
            try{await Session.LeaveAsync();State="Disconnected";}catch(Exception e){State=e.Message;}finally{busy=false;}
        }
    }
}
