using UnityEditor;
using UnityEngine;

namespace PhotonVR.V3.Editor {
    public sealed class DeveloperWindow : EditorWindow {
        private static readonly string[] Pages = {"Overview","Rooms","Identity & Voice","Diagnostics","Events"};
        private int page, capacity;
        private string roomCode = "",queueId="casual";
        private NetworkSession session;
        private SessionController controller;
        private DeveloperTools tools;
        private Vector2 scroll;

        [MenuItem("Tools/Photon VR V3/Developer Dashboard")]
        public static void Open() {
            var window = GetWindow<DeveloperWindow>("Photon VR Dev");
            window.minSize = new Vector2(520,330);
        }
        private void OnEnable() { EditorApplication.update += Tick; }
        private void OnDisable() { EditorApplication.update -= Tick; Unbind(); }
        private void Unbind() { tools?.Dispose(); tools=null; session=null; controller=null; }
        private void Tick() {
            if (!EditorApplication.isPlaying) { if (tools!=null) Unbind(); Repaint(); return; }
            if (!session || !controller || tools==null || !tools.Available) {
                Unbind();
                var found = Object.FindObjectOfType<NetworkSession>();
                var ctl = found ? found.GetComponent<SessionController>() : null;
                if (found && ctl) { session=found;controller=ctl;tools=new DeveloperTools(found,ctl);capacity=found.ConfiguredCapacity; }
            }
            Repaint();
        }
        private void OnGUI() {
            PhotonVRBranding.Header("Logo","Developer Studio","Live Play Mode networking and room diagnostics");
            EditorGUILayout.LabelField("Play Mode tools • Local developer diagnostics",EditorStyles.miniLabel);
            page=GUILayout.Toolbar(page,Pages);
            if (!EditorApplication.isPlaying) {
                EditorGUILayout.HelpBox("Enter Play Mode with a configured NetworkSession and SessionController. This dashboard never connects in Edit Mode.",MessageType.Info);
                if (GUILayout.Button("Validate Scene Setup")) SetupTools.ValidateScene();
                return;
            }
            if (tools==null || !tools.Available) { EditorGUILayout.HelpBox("No active development session. Generate or configure the Photon VR starter setup.",MessageType.Warning); return; }
            scroll=EditorGUILayout.BeginScrollView(scroll);
            try {
                EditorGUILayout.LabelField("Status",controller.State);
                EditorGUILayout.LabelField("Operation",controller.Busy?"Working":"Idle");
                switch(page) {
                    case 0:
                        EditorGUILayout.LabelField("Connection",session.Connected?"Connected":"Offline");
                        EditorGUILayout.LabelField("Room",session.Connected?session.RoomName:"—");
                        EditorGUILayout.LabelField("Region",session.Connected?session.Region:"—");
                        EditorGUILayout.LabelField("Queue",session.QueueName??"Default / none");
                        EditorGUILayout.LabelField("Players",session.Connected?$"{session.PlayerCount} / {session.Capacity}":"—");
                        EditorGUILayout.LabelField("Local frame rate",Time.unscaledDeltaTime>0?$"{1f/Time.unscaledDeltaTime:0} FPS":"—");
                        break;
                    case 1:
                        using(new EditorGUI.DisabledScope(!tools.CanConfigure)) {
                            capacity=EditorGUILayout.IntSlider("Next room capacity",capacity,0,RoomPolicy.MaxCapacity);
                            EditorGUILayout.HelpBox(capacity==0?"0 uses the Fusion project default, not unlimited.":"Capacity applies to newly created rooms; existing room limits are respected.",MessageType.Info);
                            if(GUILayout.Button("Apply capacity")) tools.SetCapacity(capacity);
                        }
                        using(new EditorGUI.DisabledScope(!tools.CanConnect)) {
                            roomCode=EditorGUILayout.TextField("Hidden room code",roomCode);
                            if(GUILayout.Button("Public • join or create")) _=tools.PublicRoom();
                            queueId=EditorGUILayout.TextField("Queue ID",queueId);
                            if(GUILayout.Button("Queue • join or create")) _=tools.QueueRoom(queueId,capacity,true);
                            if(GUILayout.Button("Queue • join only")) _=tools.QueueRoom(queueId,capacity,false);
                            if(controller.HasDefaultQueue&&GUILayout.Button("Join default queue profile")) _=controller.JoinDefaultQueueAsync();
                            if(GUILayout.Button("Code • join or create")) _=tools.CodeRoom(roomCode,false);
                            if(GUILayout.Button("Code • join only")) _=tools.CodeRoom(roomCode,true);
                            if(GUILayout.Button("Rejoin previous room")) _=tools.Rejoin();
                        }
                        if(GUILayout.Button("Cancel connection")) tools.Cancel();
                        if(GUILayout.Button("Leave room")) _=tools.Leave();
                        break;
                    case 2:
                        EditorGUILayout.LabelField("PlayFab identity",controller.SignedIn?"Signed in":"Not signed in");
                        using(new EditorGUI.DisabledScope(!tools.CanConnect||controller.SignedIn||!controller.DevelopmentLoginAllowed))
                            if(GUILayout.Button("Sign in as configured development guest")) _=tools.SignIn();
                        EditorGUILayout.LabelField("Voice configured",session.VoiceEnabled?"Yes":"No");
                        EditorGUILayout.LabelField("Voice available",session.VoiceAvailable?"Yes":"No");
                        EditorGUILayout.HelpBox("No tokens, secrets, microphone recording or server admin actions are exposed.",MessageType.Info);
                        break;
                    case 3:
                        if(GUILayout.Button("Validate current scene configuration")) tools.Validate();
                        if(GUILayout.Button("Select session")) Selection.activeGameObject=session.gameObject;
                        EditorGUILayout.LabelField("Last room",session.LastRoom??"—");
                        EditorGUILayout.LabelField("Last region",session.LastRegion??"—");
                        EditorGUILayout.HelpBox("For a real integration test, run two authorized builds using the same app, version and region.",MessageType.Info);
                        break;
                    case 4:
                        if(GUILayout.Button("Clear local event history")) tools.ClearEvents();
                        foreach(var entry in tools.Events) EditorGUILayout.LabelField(entry,EditorStyles.wordWrappedLabel);
                        break;
                }
                EditorGUILayout.HelpBox(tools.Result,MessageType.None);
            } finally { EditorGUILayout.EndScrollView(); }
        }
    }
}
