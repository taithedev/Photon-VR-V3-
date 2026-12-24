using UnityEditor;
using UnityEngine;
namespace PhotonVR.V3.Editor {
    internal static class PhotonVRBranding {
        // Fixed folder GUID works in both Git UPM and Assets-based .unitypackage imports.
        private const string FolderGuid="ed4edd5728255d449fbee629b88c1a8e";
        private static readonly System.Collections.Generic.Dictionary<string,Texture2D> cache=new System.Collections.Generic.Dictionary<string,Texture2D>();
        internal static Texture2D Icon(string name){
            if(cache.TryGetValue(name,out var ready)&&ready)return ready;
            var folder=AssetDatabase.GUIDToAssetPath(FolderGuid);
            if(string.IsNullOrEmpty(folder))return null;
            var tex=AssetDatabase.LoadAssetAtPath<Texture2D>(folder+"/"+name+".png");
            if(tex)cache[name]=tex;
            return tex;
        }
        internal static void Header(string icon,string title,string subtitle){
            EditorGUILayout.BeginHorizontal(EditorStyles.helpBox);
            var tex=Icon(icon)??Icon("Logo");
            if(tex)GUILayout.Label(tex,GUILayout.Width(46),GUILayout.Height(46));
            EditorGUILayout.BeginVertical();
            EditorGUILayout.LabelField(title,EditorStyles.boldLabel);
            EditorGUILayout.LabelField(subtitle,EditorStyles.wordWrappedMiniLabel);
            EditorGUILayout.LabelField("PHOTON VR V3  •  "+PhotonVRVersion.Current,EditorStyles.miniLabel);
            EditorGUILayout.EndVertical();
            // Only an explicit user-selected authorized asset, never a copy of SDK logos.
            var mark=PhotonVRProjectSettings.instance.AuthorizedLogo;
            if(mark){
                var rect=GUILayoutUtility.GetRect(62,42,GUILayout.Width(62),GUILayout.Height(42));
                GUI.DrawTexture(rect,mark,ScaleMode.ScaleToFit,true);
            }
            EditorGUILayout.EndHorizontal();
        }
        internal static void Section(string label){EditorGUILayout.Space(5);EditorGUILayout.LabelField(label,EditorStyles.boldLabel);}
        internal static void Field(SerializedObject so,string path,string title=null){
            var property=so.FindProperty(path);
            if(property!=null){
                if(title==null)EditorGUILayout.PropertyField(property,true);
                else EditorGUILayout.PropertyField(property,new GUIContent(title),true);
            }
        }
        [MenuItem("Tools/Photon VR V3/Verify Component Icons")]
        public static void VerifyIcons(){
            var folder=AssetDatabase.GUIDToAssetPath(FolderGuid);
            if(string.IsNullOrEmpty(folder)){EditorUtility.DisplayDialog("Photon VR","Branding assets not found. Reimport the package.","OK");return;}
            var runtime=folder.Substring(0,folder.Length-"/Editor/Branding".Length)+"/Runtime";
            int linked=0,missing=0;
            foreach(var id in AssetDatabase.FindAssets("t:MonoScript",new[]{runtime})){
                var path=AssetDatabase.GUIDToAssetPath(id);
                var key=System.IO.Path.GetFileNameWithoutExtension(path);
                var icon=Icon(key);if(!icon)continue;
                var importer=AssetImporter.GetAtPath(path) as MonoImporter;
                if(importer&&importer.GetIcon()==icon)linked++;else missing++;
            }
            string message=linked+" linked component icons; "+missing+" missing icon imports. Expected 20 components.";
            if(missing>0&&runtime.StartsWith("Assets/",System.StringComparison.Ordinal)&&
               EditorUtility.DisplayDialog("Photon VR",message+" Repair only Photon VR package script icons? This can trigger a script reimport.","Repair","Cancel")){
                EditorApplication.delayCall+=()=>RepairIcons(runtime);
            }else EditorUtility.DisplayDialog("Photon VR",message+" Git packages ship persistent metadata; do not edit Package Cache.","OK");
        }
        private static void RepairIcons(string runtime){
            if(EditorApplication.isPlayingOrWillChangePlaymode||!runtime.StartsWith("Assets/",System.StringComparison.Ordinal))return;
            int count=0;
            AssetDatabase.StartAssetEditing();
            try{
                foreach(var id in AssetDatabase.FindAssets("t:MonoScript",new[]{runtime})){
                    var path=AssetDatabase.GUIDToAssetPath(id);
                    var script=AssetDatabase.LoadAssetAtPath<MonoScript>(path);
                    if(!script||script.GetClass()?.Namespace!="PhotonVR.V3")continue;
                    var icon=Icon(System.IO.Path.GetFileNameWithoutExtension(path));if(!icon)continue;
                    var importer=AssetImporter.GetAtPath(path) as MonoImporter;
                    if(!importer||importer.GetIcon()==icon)continue;
                    importer.SetIcon(icon);importer.SaveAndReimport();count++;
                }
            }finally{AssetDatabase.StopAssetEditing();}
            Debug.Log("Photon VR: repaired "+count+" component icons.");
        }
        internal static void ToolkitButton(){if(GUILayout.Button("Open Photon VR Toolkit"))PhotonVRToolkit.Open();}
        internal static void Status(string label,string value){EditorGUILayout.LabelField(label,value??"—");}
    }
}
