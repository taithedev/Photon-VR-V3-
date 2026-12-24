using UnityEngine;
namespace PhotonVR.V3 {
    [RequireComponent(typeof(NetworkSession))]
    [RequireComponent(typeof(SessionController))]
    public sealed class DemoRoomPanel:MonoBehaviour {
        [SerializeField] private DemoRigDriver rig;
        private NetworkSession session;
        private SessionController controller;
        private string code="DEMO",label="Player",capacity="10",guestProfile="default",queueId="casual";
        private string output="Configure Fusion and PlayFab first.";
        private Vector2 scroll;
        public static bool EditingText {get;private set;}
        public void Bind(DemoRigDriver driver){rig=driver;}
        private void Awake(){session=GetComponent<NetworkSession>();controller=GetComponent<SessionController>();guestProfile=controller.DevelopmentGuestProfile;capacity=session.ConfiguredCapacity.ToString();}
        private void OnDisable(){EditingText=false;}
        private void JoinQueue(bool create){
            if(!int.TryParse(capacity,out int count)){output="Enter a valid capacity 0–255.";return;}
            _=controller.JoinQueueAsync(queueId,count,create);
        }
        private void OnGUI(){
            if(!Debug.isDebugBuild||!session||!controller)return;
            float width=Mathf.Min(380,Screen.width-16),height=Mathf.Min(620,Screen.height-16);
            if(width<80||height<80)return;
            GUILayout.BeginArea(new Rect(8,8,width,height),GUI.skin.box);
            scroll=GUILayout.BeginScrollView(scroll);
            GUILayout.Label("PHOTON VR V3 / MULTIPLAYER LAB");
            GUILayout.Label(controller.State);
            GUILayout.Label(session.Connected?$"{session.RoomName} / {session.Region} / {session.PlayerCount}/{session.Capacity}":"Offline");
            if(controller.DevelopmentLoginAllowed&&!controller.SignedIn&&!controller.Busy){
                GUILayout.Label("Development guest profile (different per client)");
                GUI.SetNextControlName("DemoProfile");guestProfile=GUILayout.TextField(guestProfile,24);
                if(GUILayout.Button("Apply guest profile")){
                    try{controller.SetDevelopmentGuestProfile(guestProfile);output="Guest profile applied.";}
                    catch(System.Exception error){output=error.Message;}
                }
            }
            GUI.SetNextControlName("DemoName");label=GUILayout.TextField(label,24);
            if(GUILayout.Button("Apply display name")&&LocalVRRig.Current)LocalVRRig.Current.DisplayName=label;
            GUI.SetNextControlName("DemoCode");code=GUILayout.TextField(code,64);
            GUI.SetNextControlName("DemoCapacity");capacity=GUILayout.TextField(capacity,3);
            EditingText=(GUI.GetNameOfFocusedControl()??"").StartsWith("Demo");
            var previous=GUI.enabled;
            GUI.enabled=previous&&!controller.Busy&&!session.Connected;
            if(GUILayout.Button("Apply room capacity (0 = default)")){
                if(int.TryParse(capacity,out int count)){
                    try{controller.SetRoomCapacity(count);output="Capacity applied.";}catch(System.Exception e){output=e.Message;}
                }else output="Enter 0–255.";
            }
            GUI.enabled=previous&&!controller.Busy;
            if(GUILayout.Button("Public room"))_=controller.JoinPublicAsync();
            GUI.SetNextControlName("DemoQueue");queueId=GUILayout.TextField(queueId,24);
            if(GUILayout.Button("Queue join/create"))JoinQueue(true);
            if(GUILayout.Button("Queue join only"))JoinQueue(false);
            GUILayout.Label("Queue: "+(session.QueueName??"Default / none"));
            if(controller.HasDefaultQueue&&GUILayout.Button("Join default queue profile"))_=controller.JoinDefaultQueueAsync();
            if(GUILayout.Button("Create or join code"))_=controller.ConnectAsync(code,true);
            if(GUILayout.Button("Find code (join only)"))_=controller.JoinExistingCodeAsync(code);
            if(GUILayout.Button("Rejoin"))_=controller.RejoinLastAsync();
            GUI.enabled=previous;
            GUILayout.BeginHorizontal();
            if(GUILayout.Button("Cancel"))controller.CancelConnection();
            if(GUILayout.Button("Leave"))_=controller.DisconnectAsync();
            GUILayout.EndHorizontal();
            GUILayout.Label(output);
            if(session.Connected&&session.Runner.TryGetPlayerObject(session.Runner.LocalPlayer,out var player)&&player){
                var color=player.GetComponent<PlayerAppearance>();
                var wardrobe=player.GetComponent<Wardrobe>();
                GUILayout.BeginHorizontal();
                if(color&&GUILayout.Button("Cyan"))color.SetColor(new Color32(45,220,230,255));
                if(color&&GUILayout.Button("Orange"))color.SetColor(new Color32(255,153,64,255));
                if(color&&GUILayout.Button("White"))color.SetColor(new Color32(255,255,255,255));
                GUILayout.EndHorizontal();
                if(wardrobe&&wardrobe.Count>0&&GUILayout.Button("Toggle demo cosmetic"))wardrobe.RequestToggle(0);
                if(GUILayout.Button("Test demo network trigger")){
                    var trigger=FindObjectOfType<NetworkTrigger>();
                    output=trigger&&trigger.RequestActivation()?"Trigger request sent":"Move within range of the demo trigger.";
                }
                var voice=player.GetComponent<VRPlayer>();
                if(session.VoiceAvailable&&voice){
                    GUILayout.BeginHorizontal();
                    if(GUILayout.Button("Mic on"))voice.SetMicrophone(true);
                    if(GUILayout.Button("Mic off"))voice.SetMicrophone(false);
                    GUILayout.EndHorizontal();
                }
            }
            if(!rig)rig=FindObjectOfType<DemoRigDriver>();
            if(rig&&!rig.XRActive){
                GUILayout.BeginHorizontal();
                if(GUILayout.Button("←"))rig.Step(-1,0);
                if(GUILayout.Button("↑"))rig.Step(0,1);
                if(GUILayout.Button("↓"))rig.Step(0,-1);
                if(GUILayout.Button("→"))rig.Step(1,0);
                GUILayout.EndHorizontal();
                GUILayout.BeginHorizontal();
                if(GUILayout.Button("Turn L"))rig.Turn(-15);
                if(GUILayout.Button("Turn R"))rig.Turn(15);
                GUILayout.EndHorizontal();
            }
            GUILayout.EndScrollView();
            GUILayout.EndArea();
        }
    }
}
