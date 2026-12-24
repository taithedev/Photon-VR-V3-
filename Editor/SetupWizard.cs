using UnityEditor;
using UnityEngine;
namespace PhotonVR.V3.Editor {
    public sealed class SetupWizard:EditorWindow {
        private Vector2 scroll;
        private NetworkSession session;
        private SessionController controller;
        private LocalVRRig rig;
        [MenuItem("Tools/Photon VR V3/Setup Wizard")]
        public static void Open(){var w=GetWindow<SetupWizard>("Photon VR Setup");w.minSize=new Vector2(460,500);}
        private void OnEnable(){FindSceneObjects();}
        private void FindSceneObjects(){
            session=Object.FindObjectOfType<NetworkSession>();controller=session?session.GetComponent<SessionController>():null;
            rig=Object.FindObjectOfType<LocalVRRig>();
        }
        private void OnGUI(){
            PhotonVRBranding.Header("Logo","Setup Studio","Step-by-step Fusion and VR rig setup");
            EditorGUILayout.HelpBox("Fusion 2.1 + Realtime 5. PUN-like avatar hierarchy, not a PUN SDK replacement. Back up and rebuild the Fusion prefab table after an upgrade.",MessageType.Info);
            scroll=EditorGUILayout.BeginScrollView(scroll);
            try{
                EditorGUILayout.LabelField("01 / Create",EditorStyles.boldLabel);
                using(new EditorGUI.DisabledScope(EditorApplication.isPlaying)){
                    if(GUILayout.Button("Create manager only (my own Gorilla rig/avatar)"))SetupTools.CreateManagerOnly();
                    if(GUILayout.Button("Create starter prefabs in current scene"))SetupTools.Generate();
                    if(GUILayout.Button("Create separate multiplayer demo"))DemoSceneBuilder.Create();
                }
                EditorGUILayout.Space();
                EditorGUILayout.LabelField("02 / Configure network",EditorStyles.boldLabel);
                if(GUILayout.Button("Find current scene objects"))FindSceneObjects();
                session=(NetworkSession)EditorGUILayout.ObjectField("Network session",session,typeof(NetworkSession),true);
                if(session)controller=session.GetComponent<SessionController>();
                using(new EditorGUI.DisabledScope(EditorApplication.isPlaying)){
                    if(controller){
                        var s=new SerializedObject(controller);
                        s.Update();
                        EditorGUILayout.PropertyField(s.FindProperty("titleId"),new GUIContent("PlayFab Title ID"));
                        EditorGUILayout.PropertyField(s.FindProperty("adoptExistingSdkLogin"));
                        EditorGUILayout.PropertyField(s.FindProperty("allowDevelopmentGuest"),new GUIContent("Allow dev guest (test only)"));
                        EditorGUILayout.PropertyField(s.FindProperty("developmentGuestProfile"),new GUIContent("Development guest profile"));
                        s.ApplyModifiedProperties();
                    }
                    if(session){
                        var s=new SerializedObject(session);s.Update();
                        EditorGUILayout.PropertyField(s.FindProperty("maxPlayers"),new GUIContent("Next room capacity (0 = default)"));
                        EditorGUILayout.PropertyField(s.FindProperty("enableVoice"));
                        s.ApplyModifiedProperties();
                    }
                }
                EditorGUILayout.HelpBox("Set Fusion App ID and fixed region in Fusion Realtime Settings. Configure PlayFab custom authentication; never put secret keys in Unity. Use the same SDK, app, version and region on both clients.",MessageType.Info);
                if(GUILayout.Button("Open Fusion SDK documentation"))Application.OpenURL("https://doc.photonengine.com/fusion/v2/getting-started/sdk-download");
                EditorGUILayout.LabelField("03 / Bind local rig",EditorStyles.boldLabel);
                rig=(LocalVRRig)EditorGUILayout.ObjectField("Local rig",rig,typeof(LocalVRRig),true);
                if(!EditorApplication.isPlaying&&session&&GUILayout.Button("Add / find local rig on scene manager"))rig=SetupTools.EnsureLocalRig(session);
                using(new EditorGUI.DisabledScope(EditorApplication.isPlaying)){
                    if(rig){
                        var s=new SerializedObject(rig);s.Update();
                        foreach(var field in new[]{"head","body","leftHand","rightHand","displayName","autoFindLocomotion","locomotionSource","locomotionRoot","useCollisionFollowingHands"})EditorGUILayout.PropertyField(s.FindProperty(field));
                        s.ApplyModifiedProperties();
                        if(GUILayout.Button("Auto-find Gorilla / XR anchors")){
                            Undo.RecordObject(rig,"Auto-bind local rig");rig.AutoBind();EditorUtility.SetDirty(rig);
                            PrefabUtility.RecordPrefabInstancePropertyModifications(rig);
                            UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(rig.gameObject.scene);
                        }
                        EditorGUILayout.HelpBox(rig.BindingStatus,MessageType.None);
                        EditorGUILayout.HelpBox(rig.head&&rig.leftHand&&rig.rightHand?"Required anchors assigned. Body is optional.":"Assign head and both hands.",rig.head&&rig.leftHand&&rig.rightHand?MessageType.Info:MessageType.Warning);
                    }else EditorGUILayout.HelpBox("Add LocalVRRig to your existing XR origin and assign its tracking transforms. The generated demo includes a tracking driver.",MessageType.Info);
                }
                EditorGUILayout.LabelField("04 / Validate & test",EditorStyles.boldLabel);
                if(GUILayout.Button("Validate setup"))SetupTools.ValidateScene();
                if(GUILayout.Button("Open Developer Dashboard"))DeveloperWindow.Open();
                EditorGUILayout.HelpBox("Add scene to Build Settings. Add PhotonVR.V3.Runtime to Assemblies To Weave, rebuild prefab table, then test two clients: FIND absent code, create, join, occupancy, leave/rejoin, cancel. Voice and Dear ImGui are optional; test separately.",MessageType.Info);
            }finally{EditorGUILayout.EndScrollView();}
        }
    }
}
