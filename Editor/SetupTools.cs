using System;
using System.Linq;
using Fusion;
using UnityEditor;
using UnityEngine;
namespace PhotonVR.V3.Editor {
    public static class SetupTools {
        [MenuItem("Tools/Photon VR V3/Create Starter Prefabs")]
        public static void Generate(){
            if (UnityEngine.Object.FindObjectOfType<NetworkSession>() != null) {
                EditorUtility.DisplayDialog("Photon VR V3","A NetworkSession already exists in this scene. Select and configure it instead of creating a duplicate.","OK");
                return;
            }
            const string dir="Assets/PhotonVRV3Generated";
            if(!AssetDatabase.IsValidFolder(dir))AssetDatabase.CreateFolder("Assets","PhotonVRV3Generated");
            var playerPath=AssetDatabase.GenerateUniqueAssetPath(dir+"/VRPlayer.prefab");
            var runnerPath=AssetDatabase.GenerateUniqueAssetPath(dir+"/NetworkRunner.prefab");
            var player=new GameObject("VRPlayer");var runner=new GameObject("NetworkRunner");
            try{
                player.AddComponent<NetworkObject>();player.AddComponent<NetworkTransform>();
                var rig=player.AddComponent<VRPlayer>();
                var wardrobeComponent=player.AddComponent<Wardrobe>();
                var appearance=player.AddComponent<PlayerAppearance>();
                var identity=player.AddComponent<AvatarIdentity>();
                var h=Child(player.transform,"Head");
                var b=Child(player.transform,"Body");b.localPosition=new Vector3(0,-.43f,0);
                var l=Child(player.transform,"LeftHand");l.localPosition=new Vector3(-.43f,-.36f,.12f);
                var r=Child(player.transform,"RightHand");r.localPosition=new Vector3(.43f,-.36f,.12f);
                var headMesh=Visual(h,"VRHead",PrimitiveType.Sphere,new Vector3(.32f,.37f,.30f));
                var bodyMesh=Visual(b,"VRBody",PrimitiveType.Capsule,new Vector3(.43f,.30f,.31f));
                var leftMesh=Visual(l,"VRHand",PrimitiveType.Sphere,new Vector3(.16f,.19f,.13f));
                var rightMesh=Visual(r,"VRHand",PrimitiveType.Sphere,new Vector3(.16f,.19f,.13f));
                var hatSlot=Child(h,"HeadCosmetics");
                Child(h,"FaceCosmetics");Child(b,"BodyCosmetics");Child(b,"BackCosmetics");
                Child(l,"LeftHandCosmetics");Child(l,"LeftTarget");
                Child(r,"RightHandCosmetics");Child(r,"RightTarget");Child(b,"BadgeCosmetics");
                var hat=Visual(hatSlot,"Demo Halo",PrimitiveType.Cylinder,new Vector3(.34f,.035f,.34f));
                hat.transform.localPosition=new Vector3(0,.23f,0);hat.SetActive(false);
                var labelRoot=Child(player.transform,"PlayerName");
                labelRoot.localPosition=new Vector3(0,.31f,0);
                var label=labelRoot.gameObject.AddComponent<TextMesh>();
                label.text="PlayerName";label.fontSize=64;label.characterSize=.03f;
                label.anchor=TextAnchor.MiddleCenter;label.alignment=TextAlignment.Center;label.richText=false;label.color=Color.white;
                labelRoot.gameObject.AddComponent<AvatarNameBillboard>();
                var so=new SerializedObject(rig);
                so.FindProperty("head").objectReferenceValue=h;
                so.FindProperty("body").objectReferenceValue=b;
                so.FindProperty("leftHand").objectReferenceValue=l;
                so.FindProperty("rightHand").objectReferenceValue=r;
                var hidden=so.FindProperty("localHiddenObjects");hidden.arraySize=2;
                hidden.GetArrayElementAtIndex(0).objectReferenceValue=headMesh;
                hidden.GetArrayElementAtIndex(1).objectReferenceValue=bodyMesh;
                so.ApplyModifiedPropertiesWithoutUndo();
                var skin=new SerializedObject(appearance);
                var colors=skin.FindProperty("tintTargets");colors.arraySize=4;
                var meshes=new[]{headMesh,bodyMesh,leftMesh,rightMesh};
                for(int i=0;i<meshes.Length;i++)colors.GetArrayElementAtIndex(i).objectReferenceValue=meshes[i].GetComponent<Renderer>();
                skin.FindProperty("colorProperty").stringValue="_Color";skin.ApplyModifiedPropertiesWithoutUndo();
                var nameConfig=new SerializedObject(identity);
                nameConfig.FindProperty("nameText").objectReferenceValue=label;nameConfig.ApplyModifiedPropertiesWithoutUndo();
                var wardrobeConfig=new SerializedObject(wardrobeComponent);
                var items=wardrobeConfig.FindProperty("items");items.arraySize=1;
                var item=items.GetArrayElementAtIndex(0);
                item.FindPropertyRelative("id").stringValue="demo-halo";
                item.FindPropertyRelative("displayName").stringValue="Demo Halo";
                item.FindPropertyRelative("slot").enumValueIndex=(int)CosmeticSlot.Head;
                item.FindPropertyRelative("visual").objectReferenceValue=hat;
                item.FindPropertyRelative("requiresEntitlement").boolValue=false;
                wardrobeConfig.ApplyModifiedPropertiesWithoutUndo();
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
                var speaker=Child(h,"Speaker");
                var audio=speaker.gameObject.AddComponent<AudioSource>();audio.spatialBlend=1;audio.minDistance=1;audio.maxDistance=18;audio.playOnAwake=false;
                AddType(speaker.gameObject,"Speaker");
                var p=PrefabUtility.SaveAsPrefabAsset(player,playerPath);
                var n=PrefabUtility.SaveAsPrefabAsset(runner,runnerPath);
                var session=new GameObject("Photon VR V3");
                Undo.RegisterCreatedObjectUndo(session,"Create networking session");
                var config=new SerializedObject(session.AddComponent<NetworkSession>());
                config.FindProperty("runnerPrefab").objectReferenceValue=n.GetComponent<NetworkRunner>();
                config.FindProperty("playerPrefab").objectReferenceValue=p.GetComponent<NetworkObject>();
                config.FindProperty("enableVoice").boolValue=false;
                config.ApplyModifiedPropertiesWithoutUndo();
                var controller=session.AddComponent<SessionController>();
                session.AddComponent<PlayFabLogin>();
                EnsureLocalRig(session.GetComponent<NetworkSession>());
                session.AddComponent<RuntimeDeveloperPanel>();
                PhotonVRProjectSettings.instance.Apply(session.GetComponent<NetworkSession>(),controller);
                var debugTerminal=session.AddComponent<OSTerminal>();
                var debugConfig=new SerializedObject(debugTerminal);
                debugConfig.FindProperty("session").objectReferenceValue=session.GetComponent<NetworkSession>();
                debugConfig.ApplyModifiedPropertiesWithoutUndo();
                LobbyTools.Build(session.GetComponent<NetworkSession>(),controller);
                Selection.activeGameObject=session;
                EditorUtility.SetDirty(session);
                UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(session.scene);
                Debug.Log("Starter prefabs created. Configure Fusion App ID and PlayFab identity; rebuild the Fusion prefab table. Voice is optional and disabled initially.");
            }finally{UnityEngine.Object.DestroyImmediate(player);UnityEngine.Object.DestroyImmediate(runner);}
        }
        [MenuItem("Tools/Photon VR V3/Create Manager Only (Own Rig)")]
        public static void CreateManagerOnly(){
            if(EditorApplication.isPlaying)return;
            var existing=UnityEngine.Object.FindObjectOfType<NetworkSession>();
            if(existing){Selection.activeGameObject=existing.gameObject;EnsureLocalRig(existing);CustomAvatarTools.Open();return;}
            const string dir="Assets/PhotonVRV3Generated";
            if(!AssetDatabase.IsValidFolder(dir))AssetDatabase.CreateFolder("Assets","PhotonVRV3Generated");
            var runner=new GameObject("NetworkRunner");
            try{
                runner.AddComponent<NetworkRunner>();runner.AddComponent<NetworkSceneManagerDefault>();
                AddType(runner,"FusionVoiceClient");
                var runnerPath=AssetDatabase.GenerateUniqueAssetPath(dir+"/NetworkRunner.prefab");
                var prefab=PrefabUtility.SaveAsPrefabAsset(runner,runnerPath);
                var root=new GameObject("Photon VR V3");Undo.RegisterCreatedObjectUndo(root,"Create manager only");
                var session=root.AddComponent<NetworkSession>();
                var ctl=root.AddComponent<SessionController>();
                root.AddComponent<PlayFabLogin>();root.AddComponent<RuntimeDeveloperPanel>();
                var config=new SerializedObject(session);config.FindProperty("runnerPrefab").objectReferenceValue=prefab.GetComponent<NetworkRunner>();config.ApplyModifiedPropertiesWithoutUndo();
                PhotonVRProjectSettings.instance.Apply(session,ctl);EnsureLocalRig(session);
                Selection.activeGameObject=root;UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(root.scene);
                CustomAvatarTools.Open();
            }finally{UnityEngine.Object.DestroyImmediate(runner);}
        }
        public static LocalVRRig EnsureLocalRig(NetworkSession session){
            if(!session||EditorApplication.isPlaying)return null;
            var existing=session.GetComponent<LocalVRRig>();if(existing)return existing;
            var rigs=UnityEngine.Object.FindObjectsOfType<LocalVRRig>();
            if(rigs.Length==1)return rigs[0];
            if(rigs.Length>1){Debug.LogWarning("Multiple local rigs. Select and configure the desired rig; none added.");return null;}
            var rig=Undo.AddComponent<LocalVRRig>(session.gameObject);
            Undo.RecordObject(rig,"Create Photon VR manager tracking link");
            rig.MarkManagerFallback();rig.AutoBind();EditorUtility.SetDirty(rig);
            UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(session.gameObject.scene);
            return rig;
        }
        [MenuItem("Tools/Photon VR V3/Validate Scene Setup")]
        public static void ValidateScene() {
            var session=UnityEngine.Object.FindObjectOfType<NetworkSession>();
            if(!session){EditorUtility.DisplayDialog("Photon VR V3","Create Starter Prefabs first.","OK");return;}
            try {
                session.ValidateConfiguration();
                EditorUtility.DisplayDialog("Photon VR V3","Basic scene setup is valid. Confirm Fusion weaving, prefab registration and PlayFab authentication before multiplayer testing.","OK");
            } catch(Exception error) {
                EditorUtility.DisplayDialog("Photon VR V3",error.Message,"OK");
                Selection.activeGameObject=session.gameObject;
            }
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
        private static GameObject Visual(Transform parent,string name,PrimitiveType shape,Vector3 scale){
            var visual=GameObject.CreatePrimitive(shape);visual.name=name;visual.transform.SetParent(parent,false);visual.transform.localScale=scale;
            var collider=visual.GetComponent<Collider>();if(collider)UnityEngine.Object.DestroyImmediate(collider);
            return visual;
        }
        private static Transform Child(Transform root,string name){var g=new GameObject(name);g.transform.SetParent(root,false);return g.transform;}
        internal static Component AddType(GameObject root,string name){
            var type=AppDomain.CurrentDomain.GetAssemblies().SelectMany(a=>{
                try{return a.GetTypes();}catch(System.Reflection.ReflectionTypeLoadException e){return e.Types.Where(t=>t!=null).ToArray();}
            }).FirstOrDefault(t=>t.Name==name&&typeof(Component).IsAssignableFrom(t)&&t.Namespace!=null&&t.Namespace.StartsWith("Photon.Voice",StringComparison.Ordinal));
            if(type==null)return null;
            return root.GetComponent(type)??root.AddComponent(type);
        }
    }
    [CustomEditor(typeof(EasyNetwork))]
    public sealed class EasyNetworkInspector:UnityEditor.Editor {
        public override void OnInspectorGUI(){
            PhotonVRBranding.Header("EasyNetwork","Easy Network","Prepare synchronized object and child transforms");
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
