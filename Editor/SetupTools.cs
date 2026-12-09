using System;
using System.Linq;
using Fusion;
using UnityEditor;
using UnityEngine;
namespace PhotonVR.V3.Editor {
    public static class SetupTools {
        [MenuItem("Tools/Photon VR V3/Create Starter Prefabs")]
        public static void Generate(){
            const string dir="Assets/PhotonVRV3Generated";
            if(!AssetDatabase.IsValidFolder(dir))AssetDatabase.CreateFolder("Assets","PhotonVRV3Generated");
            var playerPath=AssetDatabase.GenerateUniqueAssetPath(dir+"/VRPlayer.prefab");
            var runnerPath=AssetDatabase.GenerateUniqueAssetPath(dir+"/NetworkRunner.prefab");
            var player=new GameObject("VRPlayer");var runner=new GameObject("NetworkRunner");
            try{
                player.AddComponent<NetworkObject>();player.AddComponent<NetworkTransform>();
                var rig=player.AddComponent<VRPlayer>();
                player.AddComponent<Wardrobe>();player.AddComponent<PlayerAppearance>();
                var h=Child(player.transform,"Head");var l=Child(player.transform,"LeftHand");var r=Child(player.transform,"RightHand");
                var so=new SerializedObject(rig);
                so.FindProperty("head").objectReferenceValue=h;
                so.FindProperty("leftHand").objectReferenceValue=l;
                so.FindProperty("rightHand").objectReferenceValue=r;so.ApplyModifiedPropertiesWithoutUndo();
                var runnerComponent=runner.AddComponent<NetworkRunner>();
                runner.AddComponent<NetworkSceneManagerDefault>();
                AddType(runner,"FusionVoiceClient");
                AddType(player,"VoiceNetworkObject");
                var recorder=AddType(h.gameObject,"Recorder");
                if(recorder){
                    var rs=new SerializedObject(recorder);
                    var tx=rs.FindProperty("transmitEnabled")??rs.FindProperty("TransmitEnabled");
                    if(tx!=null){tx.boolValue=false;rs.ApplyModifiedPropertiesWithoutUndo();}
                    else Debug.LogWarning("Set Recorder Transmit Enabled OFF before testing.");
                }
                var audio=h.gameObject.AddComponent<AudioSource>();audio.spatialBlend=1;audio.minDistance=1;audio.maxDistance=18;audio.playOnAwake=false;
                AddType(h.gameObject,"Speaker");
                var p=PrefabUtility.SaveAsPrefabAsset(player,playerPath);
                var n=PrefabUtility.SaveAsPrefabAsset(runner,runnerPath);
                var session=new GameObject("Photon VR V3");
                Undo.RegisterCreatedObjectUndo(session,"Create networking session");
                var config=new SerializedObject(session.AddComponent<NetworkSession>());
                config.FindProperty("runnerPrefab").objectReferenceValue=n.GetComponent<NetworkRunner>();
                config.FindProperty("playerPrefab").objectReferenceValue=p.GetComponent<NetworkObject>();
                config.ApplyModifiedPropertiesWithoutUndo();
                var controller=session.AddComponent<SessionController>();
                session.AddComponent<OSTerminal>();
                LobbyTools.Build(session.GetComponent<NetworkSession>(),controller);
                Selection.activeGameObject=session;
                Debug.Log("Starter prefabs created. Configure App IDs, voice and Fusion weaving; rebuild object table.");
            }finally{UnityEngine.Object.DestroyImmediate(player);UnityEngine.Object.DestroyImmediate(runner);}
        }
        [MenuItem("GameObject/Photon VR V3/Prepare EasyNetwork",false,30)]
        private static void Prepare(){
            var go=Selection.activeGameObject;if(!go)return;
            var component=go.GetComponent<EasyNetwork>()??Undo.AddComponent<EasyNetwork>(go);
            Undo.RecordObject(component,"Prepare EasyNetwork hierarchy");
            component.PrepareHierarchy();EditorUtility.SetDirty(component);
            PrefabUtility.RecordPrefabInstancePropertyModifications(component);
            if(go.scene.IsValid())UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(go.scene);
        }
        private static Transform Child(Transform root,string name){var g=new GameObject(name);g.transform.SetParent(root,false);return g.transform;}
        private static Component AddType(GameObject root,string name){
            var type=AppDomain.CurrentDomain.GetAssemblies().SelectMany(a=>{
                try{return a.GetTypes();}catch(System.Reflection.ReflectionTypeLoadException e){return e.Types.Where(t=>t!=null).ToArray();}
            }).FirstOrDefault(t=>t.Name==name&&typeof(Component).IsAssignableFrom(t)&&t.Namespace!=null&&t.Namespace.StartsWith("Photon.Voice",StringComparison.Ordinal));
            if(type==null){Debug.LogWarning("Optional Voice component not installed: "+name);return null;}
            return root.GetComponent(type)??root.AddComponent(type);
        }
    }
    [CustomEditor(typeof(EasyNetwork))]
    public sealed class EasyNetworkInspector:UnityEditor.Editor {
        public override void OnInspectorGUI(){
            DrawDefaultInspector();
            if(GUILayout.Button("Prepare hierarchy")){
                var c=(EasyNetwork)target;Undo.RecordObject(c,"Prepare hierarchy");
                try{c.PrepareHierarchy();EditorUtility.SetDirty(c);PrefabUtility.RecordPrefabInstancePropertyModifications(c);}
                catch(Exception e){Debug.LogError(e.Message,c);}
            }
            EditorGUILayout.HelpBox("Prepare before baking. Only root and child transforms/active state are synchronized. Arbitrary scripts need explicit network state.",MessageType.Info);
        }
    }
}
