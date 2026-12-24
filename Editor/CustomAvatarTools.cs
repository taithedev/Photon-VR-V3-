using System.Linq;
using Fusion;
using UnityEditor;
using UnityEngine;
namespace PhotonVR.V3.Editor {
    public sealed class CustomAvatarTools:EditorWindow {
        private NetworkSession session;
        private GameObject visualPrefab;
        private string status="Select a visual-only avatar prefab from the Project window.";
        [MenuItem("Tools/Photon VR V3/Use My Avatar Prefab")]
        public static void Open(){
            var w=GetWindow<CustomAvatarTools>("Use My Avatar");w.minSize=new Vector2(410,300);
            w.session=Object.FindObjectOfType<NetworkSession>();
        }
        private void OnGUI(){
            PhotonVRBranding.Header("VRPlayer","Use your own avatar","Keep your Gorilla Locomotion hardware rig in the scene");
            session=(NetworkSession)EditorGUILayout.ObjectField("Scene manager",session,typeof(NetworkSession),true);
            visualPrefab=(GameObject)EditorGUILayout.ObjectField("Own visual prefab",visualPrefab,typeof(GameObject),false);
            EditorGUILayout.HelpBox("Your local Gorilla rig handles camera, physics and movement. The separate network avatar is a visual prefab for other players. A new copy is made; the original is not modified.",MessageType.Info);
            using(new EditorGUI.DisabledScope(EditorApplication.isPlaying||!session||!visualPrefab)){
                if(GUILayout.Button("Use existing prepared network prefab"))AssignExisting();
                if(GUILayout.Button("Make a networked copy of my visual prefab"))PrepareCopy();
            }
            EditorGUILayout.HelpBox(status,MessageType.None);
            if(GUILayout.Button("Rebuild Fusion object table"))EditorApplication.ExecuteMenuItem("Fusion/Rebuild Object Table");
        }
        private bool ValidateVisual(GameObject root){
            if(!root||!PrefabUtility.IsPartOfPrefabAsset(root)){status="Select a Project prefab asset, not the scene hardware rig.";return false;}
            if(root.GetComponentInChildren<LocalVRRig>(true)||root.GetComponentInChildren<Camera>(true)||root.GetComponentInChildren<AudioListener>(true)||
               root.GetComponentsInChildren<MonoBehaviour>(true).Any(c=>c&&c.GetType().FullName=="GorillaLocomotion.Player")){
                status="This contains local hardware/locomotion. Use your visual-only avatar prefab; keep the Gorilla Player in the scene.";return false;
            }
            return true;
        }
        private void AssignExisting(){
            if(!ValidateVisual(visualPrefab))return;
            var net=visualPrefab.GetComponent<NetworkObject>();var rig=visualPrefab.GetComponent<VRPlayer>();
            if(!net||!rig){status="This prefab needs NetworkObject and VRPlayer on the root. Use Make a networked copy.";return;}
            Assign(net);status="Assigned your network avatar. Rebuild Fusion Object Table then verify tracking slots in VRPlayer.";
        }
        private void PrepareCopy(){
            if(!ValidateVisual(visualPrefab))return;
            string source=AssetDatabase.GetAssetPath(visualPrefab);
            if(!source.EndsWith(".prefab",System.StringComparison.OrdinalIgnoreCase)){status="Make your visual model a prefab first.";return;}
            const string dir="Assets/PhotonVRV3Generated";
            if(!AssetDatabase.IsValidFolder(dir))AssetDatabase.CreateFolder("Assets","PhotonVRV3Generated");
            var path=AssetDatabase.GenerateUniqueAssetPath(dir+"/"+visualPrefab.name+"-Network.prefab");
            if(!EditorUtility.DisplayDialog("Prepare avatar","Create a separate networked COPY at "+path+"?","Create","Cancel"))return;
            var root=PrefabUtility.LoadPrefabContents(source);
            try{
                if(!root.GetComponent<NetworkObject>())root.AddComponent<NetworkObject>();
                if(!root.GetComponent<NetworkTransform>())root.AddComponent<NetworkTransform>();
                var rig=root.GetComponent<VRPlayer>()??root.AddComponent<VRPlayer>();
                var so=new SerializedObject(rig);var children=root.GetComponentsInChildren<Transform>(true);
                foreach(var pair in new[]{("head","Head"),("body","Body"),("leftHand","LeftHand"),("rightHand","RightHand")}){
                    var field=so.FindProperty(pair.Item1);if(field.objectReferenceValue)continue;
                    var matches=children.Where(t=>t!=root.transform&&string.Equals(t.name,pair.Item2,System.StringComparison.OrdinalIgnoreCase)).ToArray();
                    if(matches.Length==1)field.objectReferenceValue=matches[0];
                }
                so.ApplyModifiedPropertiesWithoutUndo();
                AttachVoiceIfAvailable(root,so.FindProperty("head").objectReferenceValue as Transform);
                var prefab=PrefabUtility.SaveAsPrefabAsset(root,path);
                if(!prefab){status="Unable to save the network prefab.";return;}
                Assign(prefab.GetComponent<NetworkObject>());Selection.activeObject=prefab;
                status="Created and assigned your avatar copy. Open its VRPlayer and fill any empty head/hand fields, then rebuild the Fusion Object Table.";
            }finally{PrefabUtility.UnloadPrefabContents(root);}
        }
        private static void AttachVoiceIfAvailable(GameObject root,Transform head){
            if(!head||!SetupTools.AddType(root,"VoiceNetworkObject"))return;
            var recorder=SetupTools.AddType(head.gameObject,"Recorder");
            if(recorder){
                var settings=new SerializedObject(recorder);
                var transmit=settings.FindProperty("transmitEnabled")??settings.FindProperty("TransmitEnabled");
                if(transmit!=null){transmit.boolValue=false;settings.ApplyModifiedPropertiesWithoutUndo();}
            }
            var speaker=SetupTools.AddType(head.gameObject,"Speaker");
            if(speaker){
                var audio=head.GetComponent<AudioSource>()??head.gameObject.AddComponent<AudioSource>();
                audio.spatialBlend=1;audio.minDistance=1;audio.maxDistance=18;audio.playOnAwake=false;
            }
        }
        private void Assign(NetworkObject prefab){
            Undo.RecordObject(session,"Assign custom network avatar");
            var so=new SerializedObject(session);
            so.FindProperty("playerPrefab").objectReferenceValue=prefab;so.ApplyModifiedProperties();
            EditorUtility.SetDirty(session);UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(session.gameObject.scene);
        }
    }
}
