using System;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;
namespace PhotonVR.V3 {
    public enum PlayerLoginMode { ExistingSdkOrAccount, AndroidDevice }
    [DisallowMultipleComponent,RequireComponent(typeof(SessionController))]
    public sealed class PlayFabLogin:MonoBehaviour {
        [SerializeField] private PlayerLoginMode mode=PlayerLoginMode.AndroidDevice;
        [SerializeField] private bool signInOnLaunch=true;
        // Request only the documented PlayFab client API. The title decides whether account creation is allowed.
        [SerializeField] private bool createAndroidAccountIfAllowed=true;
        [SerializeField] private bool joinPublicAfterLogin=true;
        [SerializeField] private bool showAccountPanel=true;
        private string username="",password="";
        private SessionController controller;
        private CancellationTokenSource op;
        private bool started,autoJoined,destroyed;
        public bool Busy=>op!=null;
        public string Status{get;private set;}="Waiting for player login.";
        private void Awake(){controller=GetComponent<SessionController>();}
        private void Start(){if(signInOnLaunch)_=AutomaticSignInAsync();}
        private void Update(){
            if(!controller||!controller.SignedIn||controller.Busy||Busy||autoJoined||!joinPublicAfterLogin)return;
            autoJoined=true;
            var session=GetComponent<NetworkSession>();if(session&&session.Connected)return;
            _=controller.JoinPublicAsync();
        }
        public async Task<bool> AutomaticSignInAsync(){
            if(destroyed||Busy||!controller)return false;
            if(controller.SignedIn||controller.TryAdoptExistingSdkLogin()){Status="Signed in using existing player session.";return true;}
            if(mode!=PlayerLoginMode.AndroidDevice||Application.platform!=RuntimePlatform.Android){
                if(controller.DevelopmentLoginAllowed){
                    if(started)return false;started=true;
                    Status="Signing in with development guest...";
                    bool ok=await controller.DevelopmentLoginAsync();
                    Status=controller.State;return ok;
                }
                Status="Use your existing PlayFab SDK login or player username/password. Android auto-login is only available on Android.";
                controller.SetLoginStatus(Status);return false;
            }
            // One initial attempt; manual retry is explicit. No secret key, no fabricated player ID.
            if(started)return false;started=true;
            return await Run(ct=>PlayFabSession.LoginAndroidAsync(controller.TitleId,SystemInfo.deviceUniqueIdentifier,createAndroidAccountIfAllowed,ct));
        }
        public Task<bool> RetryAndroidAsync(){started=false;return AutomaticSignInAsync();}
        public Task<bool> SignInAsync(string username,string password)=>Run(ct=>PlayFabSession.LoginAccountAsync(controller.TitleId,username,password,false,ct));
        public Task<bool> RegisterAsync(string username,string password)=>Run(ct=>PlayFabSession.LoginAccountAsync(controller.TitleId,username,password,true,ct));
        private async Task<bool> Run(Func<CancellationToken,Task<PlayFabSession>> login){
            if(destroyed||Busy||!controller||controller.Busy||controller.SignedIn)return false;
            var source=new CancellationTokenSource();op=source;controller.ExternalLoginPending=true;
            Status="Signing in to PlayFab...";controller.SetLoginStatus(Status);
            try{
                var identity=await login(source.Token);source.Token.ThrowIfCancellationRequested();
                controller.SetIdentity(identity);autoJoined=false;Status="Player signed in.";return true;
            }catch(OperationCanceledException){Status="Login canceled.";controller.SetLoginStatus(Status);return false;}
            catch(Exception e){Status=e.Message;controller.SetLoginStatus(Status);return false;}
            finally{if(op==source)op=null;if(controller)controller.ExternalLoginPending=false;source.Dispose();}
        }
        public void Cancel(){op?.Cancel();}
        // Optional desktop/account form; for XR wire the same public methods to the game's keyboard.
        private void OnGUI(){
            if(!showAccountPanel||!controller||controller.SignedIn||Screen.width<200||Screen.height<180)return;
            GUILayout.BeginArea(new Rect(10,50,Mathf.Min(350,Screen.width-20),Mathf.Min(290,Screen.height-60)),GUI.skin.box);
            GUILayout.Label("Player PlayFab login");GUILayout.Label(Status);
            bool prior=GUI.enabled;GUI.enabled=prior&&!Busy;
            GUILayout.Label("Username");username=GUILayout.TextField(username,64);
            GUILayout.Label("Password");password=GUILayout.PasswordField(password,'*',128);
            if(GUILayout.Button("Sign in")){string pass=password;password="";_=SignInAsync(username,pass);}
            if(GUILayout.Button("Create player account")){string pass=password;password="";_=RegisterAsync(username,pass);}
            if(Application.platform==RuntimePlatform.Android&&GUILayout.Button("Retry Android guest login"))_=RetryAndroidAsync();
            GUI.enabled=prior;GUILayout.EndArea();
        }
        private void OnDestroy(){destroyed=true;op?.Cancel();}
    }
}
