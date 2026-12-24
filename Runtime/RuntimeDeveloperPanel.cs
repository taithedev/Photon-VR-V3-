using UnityEngine;
namespace PhotonVR.V3 {
    [DisallowMultipleComponent,RequireComponent(typeof(NetworkSession)),RequireComponent(typeof(SessionController))]
    public sealed class RuntimeDeveloperPanel:MonoBehaviour {
        [SerializeField] private bool showOnStart=false;
        [SerializeField] private bool showToggleButton=true;
        private static readonly string[] Pages={"Overview","Rooms","Identity","Checks","Events"};
        private DeveloperTools tools;
        private Rect window=new Rect(36,70,440,500);
        private Vector2 scroll;
        private int page,capacity;
        private string code="TEST",queue="casual";
        private bool visible,positioned;
        public bool Visible=>visible;
        public void SetVisible(bool value){if(Debug.isDebugBuild)visible=value;}
        private void OnEnable(){
            if(!Debug.isDebugBuild)return;
            var session=GetComponent<NetworkSession>();var controller=GetComponent<SessionController>();
            if(!session||!controller)return;
            tools=new DeveloperTools(session,controller);capacity=session.ConfiguredCapacity;visible=showOnStart;
        }
        private void OnDisable(){tools?.Dispose();tools=null;visible=false;}
        private void Update(){
            #if ENABLE_LEGACY_INPUT_MANAGER
            if(Debug.isDebugBuild&&Input.GetKeyDown(KeyCode.F9))SetVisible(!visible);
            #endif
        }
        public static Rect ClampWindow(Rect rect,int width,int height){
            float w=Mathf.Min(rect.width,Mathf.Max(1,width-8)),h=Mathf.Min(rect.height,Mathf.Max(1,height-8));
            return new Rect(Mathf.Clamp(rect.x,0,Mathf.Max(0,width-w)),Mathf.Clamp(rect.y,0,Mathf.Max(0,height-h)),w,h);
        }
        private void OnGUI(){
            if(!Debug.isDebugBuild||tools==null||!tools.Available||Screen.width<120||Screen.height<100)return;
            if(showToggleButton&&GUI.Button(new Rect(Screen.width-128,6,122,28),visible?"Hide developer":"Developer tools"))visible=!visible;
            if(!visible)return;
            if(!positioned){window.x=Screen.width-window.width-16;positioned=true;}
            window=ClampWindow(new Rect(window.x,window.y,440,500),Screen.width,Screen.height);
            window=GUI.Window(GetInstanceID(),window,DrawWindow,"PHOTON VR V3 / Developer");
            window=ClampWindow(window,Screen.width,Screen.height);
        }
        private void DrawWindow(int id){
            var session=tools.Session;var controller=tools.Controller;
            page=GUILayout.Toolbar(page,Pages);
            scroll=GUILayout.BeginScrollView(scroll);
            GUILayout.Label(controller.State);
            switch(page){
                case 0:
                    GUILayout.Label(session.Connected?"Connected":"Offline");
                    GUILayout.Label("Room: "+session.RoomName+" / "+session.Region);
                    GUILayout.Label("Queue: "+(session.QueueName??"Default"));
                    GUILayout.Label(session.Connected?$"Players: {session.PlayerCount}/{session.Capacity}":"No active room");
                    var rig=LocalVRRig.Current;
                    GUILayout.Label(rig&&rig.Tracked?"Local rig: tracking anchors ready":"Local rig: missing, ambiguous or untracked");
                    if(Time.unscaledDeltaTime>0)GUILayout.Label($"FPS: {1f/Time.unscaledDeltaTime:0}");
                    break;
                case 1:
                    var enabled=GUI.enabled;
                    GUI.enabled=enabled&&tools.CanConfigure;
                    GUILayout.Label("Next capacity (0 = Fusion default): "+capacity);
                    capacity=Mathf.RoundToInt(GUILayout.HorizontalSlider(capacity,0,RoomPolicy.MaxCapacity));
                    if(GUILayout.Button("Apply capacity"))tools.SetCapacity(capacity);
                    GUI.enabled=enabled&&tools.CanConnect;
                    if(GUILayout.Button("Public join/create"))_=tools.PublicRoom();
                    GUILayout.Label("Hidden code");code=GUILayout.TextField(code,64);
                    if(GUILayout.Button("Join/create code"))_=tools.CodeRoom(code,false);
                    if(GUILayout.Button("Find code only"))_=tools.CodeRoom(code,true);
                    GUILayout.Label("Queue");queue=GUILayout.TextField(queue,24);
                    if(GUILayout.Button("Join/create queue"))_=tools.QueueRoom(queue,capacity,true);
                    if(GUILayout.Button("Find queue only"))_=tools.QueueRoom(queue,capacity,false);
                    if(GUILayout.Button("Rejoin previous room"))_=tools.Rejoin();
                    GUI.enabled=enabled;
                    if(GUILayout.Button("Cancel connection"))tools.Cancel();
                    if(GUILayout.Button("Leave room"))_=tools.Leave();
                    break;
                case 2:
                    GUILayout.Label(controller.SignedIn?"Signed in":"Not signed in");
                    GUILayout.Label(controller.AuthStatus);
                    if(tools.CanConnect&&controller.DevelopmentLoginAllowed&&!controller.SignedIn&&GUILayout.Button("Development guest sign-in"))_=tools.SignIn();
                    GUILayout.Label("Voice configured: "+session.VoiceEnabled);
                    GUILayout.Label("Voice available: "+session.VoiceAvailable);
                    break;
                case 3:
                    if(GUILayout.Button("Validate setup"))tools.Validate();
                    if(LocalVRRig.Current&&GUILayout.Button("Auto-find empty rig anchors"))LocalVRRig.Current.AutoBind();
                    if(LocalVRRig.Current)GUILayout.Label(LocalVRRig.Current.BindingStatus);
                    GUILayout.Label("Last room: "+session.LastRoom);
                    GUILayout.Label("Last region: "+session.LastRegion);
                    break;
                case 4:
                    if(GUILayout.Button("Clear events"))tools.ClearEvents();
                    foreach(var item in tools.Events)GUILayout.Label(item);
                    break;
            }
            GUILayout.Label(tools.Result);
            GUILayout.EndScrollView();
            if(GUILayout.Button("Close"))visible=false;
            GUI.DragWindow(new Rect(0,0,window.width,22));
        }
    }
}
