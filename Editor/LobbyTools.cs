using UnityEditor;
using UnityEditor.Events;
using UnityEngine;
namespace PhotonVR.V3.Editor {
    public static class LobbyTools {
        public static void Build(NetworkSession session,SessionController controller){
            var root=new GameObject("O S Lobby");Undo.RegisterCreatedObjectUndo(root,"Create O S Lobby");
            root.transform.SetParent(session.transform,false);
            var terminal=new GameObject("O S Terminal");terminal.transform.SetParent(root.transform,false);
            var os=terminal.AddComponent<OSConsole>();
            var screen=Text(terminal.transform,"Screen","O S / ready",new Vector3(0,1.5f,0));
            os.Bind(controller,session,screen);
            var keys="ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789";
            for(int i=0;i<keys.Length;i++){
                string key=keys[i].ToString();
                var button=Button(terminal.transform,key,new Vector3((i%9-4)*.12f,1.15f-(i/9)*.12f,0));
                UnityEventTools.AddStringPersistentListener(button.pressed,os.Key,key);
            }
            string[] specials={"SPACE","DEL","ENTER"};
            for(int i=0;i<specials.Length;i++){
                var button=Button(terminal.transform,specials[i],new Vector3((i-1)*.24f,.64f,0),.20f);
                UnityEventTools.AddStringPersistentListener(button.pressed,os.Key,specials[i]);
            }
            string[] actions={"PUBLIC","REJOIN","ROOM","LEAVE","CANCEL"};
            for(int i=0;i<actions.Length;i++){
                var button=Button(terminal.transform,actions[i],new Vector3((i-2)*.22f,.46f,0),.20f);
                UnityEventTools.AddStringPersistentListener(button.pressed,os.Submit,actions[i]);
            }
            var station=new GameObject("Wardrobe");station.transform.SetParent(root.transform,false);station.transform.localPosition=new Vector3(1.6f,0,0);
            var wardrobe=station.AddComponent<WardrobeStation>();
            wardrobe.Bind(session,Text(station.transform,"Display","WARDROBE",new Vector3(0,1.5f,0)));
            UnityEventTools.AddPersistentListener(Button(station.transform,"PREV",new Vector3(-.24f,1.1f,0),.20f).pressed,wardrobe.Previous);
            UnityEventTools.AddPersistentListener(Button(station.transform,"EQUIP",new Vector3(0,1.1f,0),.20f).pressed,wardrobe.Equip);
            UnityEventTools.AddPersistentListener(Button(station.transform,"NEXT",new Vector3(.24f,1.1f,0),.20f).pressed,wardrobe.Next);
            EditorUtility.SetDirty(os);EditorUtility.SetDirty(wardrobe);
            UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(root.scene);
        }
        private static TextMesh Text(Transform parent,string name,string value,Vector3 pos){
            var go=new GameObject(name);go.transform.SetParent(parent,false);go.transform.localPosition=pos;
            var t=go.AddComponent<TextMesh>();t.text=value;t.anchor=TextAnchor.MiddleCenter;t.alignment=TextAlignment.Center;t.characterSize=.045f;t.fontSize=48;t.color=Color.white;return t;
        }
        private static HandButton Button(Transform parent,string label,Vector3 position,float width=.10f){
            var go=GameObject.CreatePrimitive(PrimitiveType.Cube);go.name=label;go.transform.SetParent(parent,false);go.transform.localPosition=position;go.transform.localScale=new Vector3(width,.10f,.06f);
            var collider=go.GetComponent<Collider>();collider.isTrigger=true;
            var body=go.AddComponent<Rigidbody>();body.isKinematic=true;body.useGravity=false;
            var button=go.AddComponent<HandButton>();
            var text=Text(parent,label+" Label",label,position+new Vector3(0,0,-.04f));text.characterSize=.018f;text.color=Color.black;
            return button;
        }
    }
}
