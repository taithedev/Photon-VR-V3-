using Fusion;
using UnityEditor;
using UnityEngine;
namespace PhotonVR.V3.Editor {
    [CustomEditor(typeof(NetworkTrigger))]
    public sealed class NetworkTriggerEditor:UnityEditor.Editor {
        [MenuItem("GameObject/Photon VR V3/Network Trigger",false,20)]
        public static void Create(){
            if(EditorApplication.isPlaying)return;
            var go=GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name="Network Trigger";go.transform.localScale=new Vector3(.3f,.3f,.3f);
            Undo.RegisterCreatedObjectUndo(go,"Create Network Trigger");
            if(Selection.activeGameObject&&Selection.activeGameObject.scene.IsValid()){
                go.transform.position=Selection.activeGameObject.transform.position+Vector3.up;
            }
            Configure(go);Selection.activeGameObject=go;
        }
        [MenuItem("GameObject/Photon VR V3/Add Network Trigger to Selected",false,21)]
        public static void AddToSelected(){
            var go=Selection.activeGameObject;
            if(EditorApplication.isPlaying||!go||!go.scene.IsValid())return;
            if(!EditorUtility.DisplayDialog("Network Trigger","Add a NetworkObject and trigger collider to this object? Its collider will become a trigger. Use a separate child object if the original collider must stay solid.","Add","Cancel"))return;
            Configure(go);
        }
        private static NetworkTrigger Configure(GameObject go){
            var collider=go.GetComponent<Collider>();
            if(!collider)collider=Undo.AddComponent<BoxCollider>(go);
            Undo.RecordObject(collider,"Set trigger collider");collider.isTrigger=true;
            var rb=go.GetComponent<Rigidbody>();
            if(!rb){rb=Undo.AddComponent<Rigidbody>(go);rb.isKinematic=true;rb.useGravity=false;}
            if(!go.GetComponent<NetworkObject>())Undo.AddComponent<NetworkObject>(go);
            var trigger=go.GetComponent<NetworkTrigger>()??Undo.AddComponent<NetworkTrigger>(go);
            var target=go.GetComponent<Renderer>();
            if(target&&!go.GetComponent<NetworkTriggerVisual>()){
                var visual=Undo.AddComponent<NetworkTriggerVisual>(go);Undo.RecordObject(visual,"Bind trigger visual");visual.Bind(target);EditorUtility.SetDirty(visual);
            }
            EditorUtility.SetDirty(go);
            UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(go.scene);
            return trigger;
        }
        public static NetworkTrigger CreateDemo(){
            var go=GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name="Network Trigger (toggle)";go.transform.position=new Vector3(-1.1f,1.25f,-2.8f);
            go.transform.localScale=new Vector3(.32f,.32f,.32f);
            return Configure(go);
        }
        public override void OnInspectorGUI(){
            PhotonVRBranding.Header("NetworkTrigger","Network Trigger","Authority-controlled toggle, pulse or one-shot");
            DrawDefaultInspector();
            var trigger=(NetworkTrigger)target;
            EditorGUILayout.HelpBox("Only attached controllers can request state changes; authority validates registered avatar proximity and cooldown. State persists for late joiners. Shared mode is not a trusted server.",MessageType.Info);
            var collider=trigger.GetComponent<Collider>();
            if(!collider||!collider.isTrigger)EditorGUILayout.HelpBox("Assign a trigger collider or invoke RequestActivation from your own local input.",MessageType.Warning);
            if(EditorApplication.isPlaying&&trigger.Ready){
                EditorGUILayout.LabelField("State",trigger.IsActive?"Active":"Inactive");
                EditorGUILayout.LabelField("Activations",trigger.ActivationCount.ToString());
                if(GUILayout.Button("Test activation (local player in range)"))trigger.RequestActivation();
            }
        }
    }
}
