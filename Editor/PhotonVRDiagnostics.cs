using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
namespace PhotonVR.V3.Editor {
    public sealed class PhotonVRDiagnostics:EditorWindow {
        private readonly List<(string title,string detail,MessageType level)> findings=new List<(string,string,MessageType)>();
        private Vector2 scroll;
        [MenuItem("Tools/Photon VR V3/Project Health")]
        public static void Open(){
            var window=GetWindow<PhotonVRDiagnostics>("Photon VR Health");window.minSize=new Vector2(450,330);window.Scan();
        }
        [Serializable] private sealed class AssemblyName{public string name;}
        private void Add(string title,string detail,MessageType level)=>findings.Add((title,detail,level));
        private void Scan(){
            findings.Clear();
            // Report only; never remove or modify an SDK or package.
            var names=new HashSet<string>(StringComparer.Ordinal);
            foreach(string path in AssetDatabase.GetAllAssetPaths().Where(p=>p.EndsWith(".asmdef",StringComparison.OrdinalIgnoreCase))){
                // The filename detects the standard SDK layouts even when an asmdef has import problems.
                var filename=System.IO.Path.GetFileNameWithoutExtension(path);
                if(filename=="PhotonRealtime"||filename=="Photon.Realtime"||filename=="PhotonUnityNetworking")names.Add(filename);
                var asset=AssetDatabase.LoadAssetAtPath<TextAsset>(path);
                if(!asset)continue;
                try{var data=JsonUtility.FromJson<AssemblyName>(asset.text);if(!string.IsNullOrEmpty(data?.name))names.Add(data.name);}catch{}
            }
            if(names.Contains("PhotonRealtime")&&names.Contains("Photon.Realtime"))
                Add("Conflicting Realtime generations","Back up your project and import clean Fusion 2.1 with its bundled Realtime 5. Do not overlay PUN 2 or Realtime 4.",MessageType.Error);
            else Add("Realtime assembly",names.Contains("Photon.Realtime")?"Realtime 5 assembly found.":"Photon.Realtime was not found among project asmdefs; confirm clean Fusion 2.1 installation.",names.Contains("Photon.Realtime")?MessageType.Info:MessageType.Warning);
            if(names.Contains("PhotonUnityNetworking"))Add("PUN assembly detected","Photon VR V3 uses Fusion, not PUN. Mixing Photon SDK generations in one project can cause duplicate classes. Do not remove assets automatically.",MessageType.Warning);
            Add("Fusion","This package requires Fusion 2.1.x (and its matching Realtime 5); Voice is optional and must match Fusion.",MessageType.Info);
            var session=UnityEngine.Object.FindObjectOfType<NetworkSession>();
            if(session){
                try{session.ValidateConfiguration();Add("Session configuration","Basic prefab, App ID and scene checks passed.",MessageType.Info);}
                catch(Exception error){Add("Session configuration",error.Message,MessageType.Warning);}
                Add("Room capacity",session.ConfiguredCapacity==0?"Fusion project default":session.ConfiguredCapacity+" players (new rooms)",MessageType.Info);
            }else Add("Session","No active NetworkSession found. Generate starter prefabs or demo.",MessageType.Warning);
            var rigs=UnityEngine.Object.FindObjectsOfType<LocalVRRig>();
            if(rigs.Length==1&&rigs[0].head&&rigs[0].leftHand&&rigs[0].rightHand)Add("Local VR rig","One local rig with required anchors.",MessageType.Info);
            else Add("Local VR rig",rigs.Length==0?"Add LocalVRRig to your existing XR origin.":rigs.Length>1?"More than one active local rig. Use one per client.":"Head or hand anchor missing.",MessageType.Warning);
            Add("Live test","This is a read-only preflight, not a Unity build certification or real Photon multiplayer test.",MessageType.Info);
        }
        private void OnGUI(){
            PhotonVRBranding.Header("Logo","Project Health","Read-only dependency, session and local rig checks");
            if(GUILayout.Button("Rescan project"))Scan();
            scroll=EditorGUILayout.BeginScrollView(scroll);
            foreach(var row in findings){EditorGUILayout.LabelField(row.title,EditorStyles.boldLabel);EditorGUILayout.HelpBox(row.detail,row.level);}
            EditorGUILayout.EndScrollView();
            if(GUILayout.Button("Setup Wizard"))SetupWizard.Open();
            if(GUILayout.Button("Fusion SDK guide"))Application.OpenURL("https://doc.photonengine.com/fusion/v2/getting-started/sdk-download");
        }
    }
}
