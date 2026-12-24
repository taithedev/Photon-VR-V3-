using System.Linq;
using UnityEditor;
using UnityEngine;
namespace PhotonVR.V3.Editor {
    public sealed class PhotonVRToolkit:EditorWindow {
        private static readonly string[] Tabs={"Setup","Queues","Triggers","Assets","Diagnostics","Updates"};
        private int tab;
        private Vector2 scroll;
        private RoomQueueProfile[] profiles=System.Array.Empty<RoomQueueProfile>();
        [MenuItem("Tools/Photon VR V3/Project Toolkit")]
        private static void OpenFromTools()=>Open();
        [MenuItem("Assets/Photon VR V3/Open Toolkit",false,2000)]
        private static void OpenFromAssets()=>Open();
        [MenuItem("Window/Photon VR V3/Toolkit")]
        public static void Open(){var w=GetWindow<PhotonVRToolkit>("Photon VR Toolkit");w.minSize=new Vector2(490,350);}
        private void OnEnable()=>Refresh();
        private void OnProjectChange(){Refresh();Repaint();}
        private void Refresh(){
            profiles=AssetDatabase.FindAssets("t:RoomQueueProfile").Select(g=>AssetDatabase.LoadAssetAtPath<RoomQueueProfile>(AssetDatabase.GUIDToAssetPath(g))).Where(p=>p).ToArray();
        }
        private void OnGUI(){
            PhotonVRBranding.Header("Logo","Project Toolkit","Setup • queues • triggers • assets • diagnostics • updates");
            tab=GUILayout.Toolbar(tab,Tabs);
            scroll=EditorGUILayout.BeginScrollView(scroll);
            try{
                switch(tab){
                    case 0:
                        EditorGUILayout.HelpBox("Configure project defaults, generate a modular player or a separate multiplayer lab.",MessageType.Info);
                        if(GUILayout.Button("Project Settings"))SettingsService.OpenProjectSettings("Project/Photon VR V3");
                        if(GUILayout.Button("Setup Wizard"))SetupWizard.Open();
                        using(new EditorGUI.DisabledScope(EditorApplication.isPlaying)){
                            if(GUILayout.Button("Create starter prefabs"))SetupTools.Generate();
                            if(GUILayout.Button("Generate multiplayer lab"))DemoSceneBuilder.Create();
                        }
                        break;
                    case 1:
                        EditorGUILayout.HelpBox("Each queue ID uses its own Photon custom lobby. A queue is matchmaking, not a persistent waitlist.",MessageType.Info);
                        if(GUILayout.Button("Create queue profile asset"))CreateQueue();
                        if(GUILayout.Button("Refresh assets"))Refresh();
                        var active=EditorApplication.isPlaying?Object.FindObjectOfType<SessionController>():null;
                        foreach(var profile in profiles){
                            if(!profile)continue;
                            EditorGUILayout.BeginHorizontal();
                            if(GUILayout.Button(profile.name)){Selection.activeObject=profile;EditorGUIUtility.PingObject(profile);}
                            GUILayout.Label(profile.QueueId+" • "+profile.Capacity);
                            using(new EditorGUI.DisabledScope(!active||active.Busy))
                                if(GUILayout.Button("Join",GUILayout.Width(60)))_=active.JoinQueueAsync(profile);
                            EditorGUILayout.EndHorizontal();
                        }
                        break;
                    case 2:
                        EditorGUILayout.HelpBox("NetworkTrigger replicates a toggle or timed pulse. Wire events to presentation-only objects (doors, lights, switches); do not grant currency or trusted permissions from it.",MessageType.Info);
                        using(new EditorGUI.DisabledScope(EditorApplication.isPlaying)){
                            if(GUILayout.Button("Create network trigger in scene"))NetworkTriggerEditor.Create();
                            if(GUILayout.Button("Add to selected GameObject"))NetworkTriggerEditor.AddToSelected();
                        }
                        break;
                    case 3:
                        if(GUILayout.Button("Show generated assets")){
                            var folder=AssetDatabase.LoadAssetAtPath<DefaultAsset>("Assets/PhotonVRV3Generated");
                            if(folder){Selection.activeObject=folder;EditorGUIUtility.PingObject(folder);}
                            else EditorUtility.DisplayDialog("Photon VR","Generate starter assets or demo first.","OK");
                        }
                        if(GUILayout.Button("Queue assets")){tab=1;Refresh();}
                        if(GUILayout.Button("Verify component icons"))PhotonVRBranding.VerifyIcons();
                        if(GUILayout.Button("Open Unity Package Manager"))EditorApplication.ExecuteMenuItem("Window/Package Manager");
                        break;
                    case 4:
                        if(GUILayout.Button("Project health report"))PhotonVRDiagnostics.Open();
                        if(GUILayout.Button("Validate scene setup"))SetupTools.ValidateScene();
                        if(GUILayout.Button("Developer Dashboard"))DeveloperWindow.Open();
                        if(GUILayout.Button("Fusion documentation"))Application.OpenURL("https://doc.photonengine.com/fusion/v2/manual/connection-and-matchmaking/matchmaking");
                        break;
                    case 5:PhotonVRPackageUpdater.Draw();break;
                }
            }finally{EditorGUILayout.EndScrollView();}
        }
        private static void CreateQueue(){
            if(EditorApplication.isPlaying)return;
            ProjectWindowUtil.CreateAsset(ScriptableObject.CreateInstance<RoomQueueProfile>(),"Room Queue.asset");
        }
    }
}
