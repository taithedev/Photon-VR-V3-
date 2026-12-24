using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
namespace PhotonVR.V3.Editor {
    public static class DemoSceneBuilder {
        [MenuItem("Tools/Photon VR V3/Create Multiplayer Demo Scene")]
        public static void Create(){
            if(EditorApplication.isPlaying){EditorUtility.DisplayDialog("Photon VR","Exit Play Mode first.","OK");return;}
            if(!EditorUtility.DisplayDialog("Multiplayer Lab","Create a new, separate demo scene? Your existing scene and prefabs will not be overwritten.","Create","Cancel"))return;
            if(!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())return;
            const string directory="Assets/PhotonVRV3Generated";
            if(!AssetDatabase.IsValidFolder(directory))AssetDatabase.CreateFolder("Assets","PhotonVRV3Generated");
            var path=AssetDatabase.GenerateUniqueAssetPath(directory+"/MultiplayerLab.unity");
            var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
            Block("Test floor",new Vector3(0,-.1f,0),new Vector3(18,.2f,18));
            Block("West wall",new Vector3(-9,1,0),new Vector3(.3f,2,18));
            Block("East wall",new Vector3(9,1,0),new Vector3(.3f,2,18));
            Block("Back wall",new Vector3(0,1,9),new Vector3(18,2,.3f));
            for(int i=0;i<4;i++)Block("Test platform "+(i+1),new Vector3(-4+i*2.5f,.15f,5),new Vector3(1.5f,.3f,1.5f));
            var light=new GameObject("Sun").AddComponent<Light>();light.type=LightType.Directional;light.intensity=1.15f;
            light.transform.rotation=Quaternion.Euler(50,-35,0);
            var driver=CreateDemoRig();
            SetupTools.Generate();
            var session=Object.FindObjectOfType<NetworkSession>();
            if(!session){Debug.LogError("Create Starter Prefabs failed. No demo scene was saved.");return;}
            // Keep the persistent session alive if Fusion reloads the active scene.
            var settings=new SerializedObject(session);
            settings.FindProperty("persistAcrossScenes").boolValue=true;
            settings.FindProperty("maxPlayers").intValue=2;
            settings.ApplyModifiedPropertiesWithoutUndo();
            var panel=session.gameObject.AddComponent<DemoRoomPanel>();panel.Bind(driver);
            NetworkTriggerEditor.CreateDemo();
            var marker=new GameObject("Multiplayer Lab Guide");marker.transform.position=new Vector3(0,2.6f,1);
            var text=marker.AddComponent<TextMesh>();text.text="PHOTON VR V3\nMULTIPLAYER LAB";text.anchor=TextAnchor.MiddleCenter;
            text.alignment=TextAlignment.Center;text.fontSize=52;text.characterSize=.06f;
            if(!EditorSceneManager.SaveScene(scene,path)){Debug.LogError("Demo could not be saved.");return;}
            if(EditorUtility.DisplayDialog("Build Settings","Add the demo scene to Build Settings (required for Fusion)?","Add","Not now")){
                var existing=EditorBuildSettings.scenes.ToList();
                if(!existing.Any(s=>s.path==path)){existing.Add(new EditorBuildSettingsScene(path,true));EditorBuildSettings.scenes=existing.ToArray();}
            }
            Selection.activeGameObject=session.gameObject;
            SetupWizard.Open();
            Debug.Log("Photon VR Multiplayer Lab saved at "+path+". Configure App ID, PlayFab title, prefab table and Fusion weaving before connecting.");
        }
        private static GameObject Block(string name,Vector3 pos,Vector3 scale){
            var go=GameObject.CreatePrimitive(PrimitiveType.Cube);go.name=name;go.transform.position=pos;go.transform.localScale=scale;return go;
        }
        private static DemoRigDriver CreateDemoRig(){
            var root=new GameObject("Local VR Rig");root.transform.position=new Vector3(0,0,-4);
            var rig=root.AddComponent<LocalVRRig>();
            rig.head=Anchor(root.transform,"Head",new Vector3(0,1.65f,0));
            rig.leftHand=Anchor(root.transform,"LeftHand",new Vector3(-.35f,1.35f,.35f));
            rig.rightHand=Anchor(root.transform,"RightHand",new Vector3(.35f,1.35f,.35f));
            AddHandInput(rig.leftHand,HandSide.Left);AddHandInput(rig.rightHand,HandSide.Right);
            var cam=rig.head.gameObject.AddComponent<Camera>();cam.nearClipPlane=.05f;cam.farClipPlane=100;cam.tag="MainCamera";
            cam.gameObject.AddComponent<AudioListener>();
            return root.AddComponent<DemoRigDriver>();
        }
        private static void AddHandInput(Transform anchor,HandSide side){
            var tag=anchor.gameObject.AddComponent<HandTag>();tag.side=side;
            var collider=anchor.gameObject.AddComponent<SphereCollider>();collider.radius=.065f;collider.isTrigger=true;
            var rb=anchor.gameObject.AddComponent<Rigidbody>();rb.isKinematic=true;rb.useGravity=false;
        }
        private static Transform Anchor(Transform parent,string name,Vector3 position){
            var go=new GameObject(name);go.transform.SetParent(parent,false);go.transform.localPosition=position;return go.transform;
        }
    }
}
