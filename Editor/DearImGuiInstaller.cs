using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace PhotonVR.V3.Editor {
    public static class DearImGuiInstaller {
        [MenuItem("Tools/Photon VR V3/Install Dear ImGui Adapter")]
        public static void Install() {
            // No hard dependency: the base Unity package compiles without native ImGui.
            bool installed = AppDomain.CurrentDomain.GetAssemblies().Any(a=>a.GetType("UImGui.UImGui",false)!=null) &&
                             AppDomain.CurrentDomain.GetAssemblies().Any(a=>a.GetType("ImGuiNET.ImGui",false)!=null);
            if(!installed) {
                EditorUtility.DisplayDialog("Dear ImGui","Install a Unity-compatible UImGui package first. Configure its camera and render pipeline. See SETUP.md.","OK");
                return;
            }
            var directory = "Assets/PhotonVRV3Generated";
            var path = directory+"/PhotonVRDearImGui.cs";
            if(File.Exists(path) || AssetDatabase.LoadAssetAtPath<MonoScript>(path)) {
                EditorUtility.DisplayDialog("Dear ImGui","Adapter already exists; no existing code was overwritten.","OK");
                return;
            }
            var candidates=AssetDatabase.FindAssets("PhotonVRDearImGui").Select(AssetDatabase.GUIDToAssetPath)
                .Where(p=>p.EndsWith("/Editor/PhotonVRDearImGui.cs.txt",StringComparison.Ordinal)).ToArray();
            if(candidates.Length!=1) {
                EditorUtility.DisplayDialog("Dear ImGui","Could not locate exactly one adapter template. Check that only one Photon VR V3 installation exists.","OK");
                return;
            }
            var template=AssetDatabase.LoadAssetAtPath<TextAsset>(candidates[0]);
            if(!template) { EditorUtility.DisplayDialog("Dear ImGui","Template unavailable.","OK");return; }
            if(!EditorUtility.DisplayDialog("Dear ImGui","Create a development-only Dear ImGui adapter script in Assets/PhotonVRV3Generated?","Create","Cancel")) return;
            if(!AssetDatabase.IsValidFolder(directory)) AssetDatabase.CreateFolder("Assets","PhotonVRV3Generated");
            // CreateNew avoids overwriting a file created since the initial check.
            using(var stream=new FileStream(path,FileMode.CreateNew,FileAccess.Write))
            using(var writer=new StreamWriter(stream)) writer.Write(template.text);
            AssetDatabase.ImportAsset(path);
            Debug.Log("Photon VR: attach PhotonVRDearImGui to your session and assign the UImGui scene component.");
        }
    }
}
