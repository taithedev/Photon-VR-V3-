using UnityEditor;
using UnityEngine;
namespace PhotonVR.V3.Editor {
    [FilePath("ProjectSettings/PhotonVRV3Settings.asset",FilePathAttribute.Location.ProjectFolder)]
    public sealed class PhotonVRProjectSettings:ScriptableSingleton<PhotonVRProjectSettings> {
        [SerializeField] private string playFabTitleId="";
        [SerializeField,Range(0,RoomPolicy.MaxCapacity)] private int defaultCapacity=PhotonVRVersion.DefaultRoomCapacity;
        [SerializeField,Range(15,120)] private int connectTimeout=60;
        [SerializeField] private bool enableDevelopmentGuest=false;
        [SerializeField] private bool enableVoice=false;
        [SerializeField] private bool persistSession=true;
        [SerializeField] private RoomQueueProfile defaultQueue;
        [SerializeField] private bool automaticUpdateChecks=true;
        [SerializeField] private bool automaticGitUpdates=true;
        [SerializeField] private bool automaticArchiveDownloads=true;
        [SerializeField] private bool includePreviewUpdates=true;
        [SerializeField] private Texture2D authorizedLogo;
        public Texture2D AuthorizedLogo=>authorizedLogo;
        public bool AutomaticUpdateChecks=>automaticUpdateChecks;
        public bool AutomaticGitUpdates=>automaticGitUpdates;
        public bool AutomaticArchiveDownloads=>automaticArchiveDownloads;
        public bool IncludePreviewUpdates=>includePreviewUpdates;
        public void SaveSettings()=>Save(true);

        public void Apply(NetworkSession session,SessionController controller){
            if(!session||!controller||session.gameObject!=controller.gameObject)return;
            Undo.RecordObjects(new UnityEngine.Object[]{session,controller},"Apply Photon VR project defaults");
            var net=new SerializedObject(session);
            net.FindProperty("maxPlayers").intValue=Mathf.Clamp(defaultCapacity,0,RoomPolicy.MaxCapacity);
            net.FindProperty("connectTimeoutSeconds").intValue=Mathf.Clamp(connectTimeout,15,120);
            net.FindProperty("enableVoice").boolValue=enableVoice;
            net.FindProperty("persistAcrossScenes").boolValue=persistSession;
            net.ApplyModifiedProperties();
            var identity=new SerializedObject(controller);
            identity.FindProperty("titleId").stringValue=playFabTitleId?.Trim()??"";
            identity.FindProperty("allowDevelopmentGuest").boolValue=enableDevelopmentGuest;
            identity.FindProperty("defaultQueue").objectReferenceValue=defaultQueue;
            identity.ApplyModifiedProperties();
            PrefabUtility.RecordPrefabInstancePropertyModifications(session);
            PrefabUtility.RecordPrefabInstancePropertyModifications(controller);
            if(session.gameObject.scene.IsValid())UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(session.gameObject.scene);
        }
        [SettingsProvider]
        public static SettingsProvider CreateProvider(){
            return new SettingsProvider("Project/Photon VR V3",SettingsScope.Project){
                label="Photon VR V3",
                guiHandler=_=>Draw(),
                keywords=new System.Collections.Generic.HashSet<string>{"Photon","Fusion","Voice","VR","Room","Queue","Capacity","PlayFab"}
            };
        }
        public static void Draw(){
            PhotonVRBranding.Header("Logo","Project Defaults","Project-level configuration and update preferences");
            EditorGUILayout.HelpBox("Saved in this project's ProjectSettings folder. Defaults apply to new starter sessions. Existing sessions change only when explicitly applied. Keep SDK App IDs in Fusion Realtime Settings; no secret keys here.",MessageType.Info);
            var settings=instance;
            settings.hideFlags &= ~HideFlags.NotEditable;
            var so=new SerializedObject(settings);so.Update();
            foreach(var path in new[]{"playFabTitleId","defaultCapacity","connectTimeout","enableDevelopmentGuest","enableVoice","persistSession","defaultQueue","automaticUpdateChecks","automaticGitUpdates","automaticArchiveDownloads","includePreviewUpdates"})
                EditorGUILayout.PropertyField(so.FindProperty(path),true);
            PhotonVRBranding.Field(so,"authorizedLogo","Optional authorized SDK logo (editor only)");
            if(so.ApplyModifiedProperties())settings.SaveSettings();
            var selected=Selection.activeGameObject?Selection.activeGameObject.GetComponent<NetworkSession>():null;
            var controller=selected?selected.GetComponent<SessionController>():null;
            using(new EditorGUI.DisabledScope(EditorApplication.isPlaying||!selected||!controller)){
                if(GUILayout.Button("Apply defaults to selected session")&&EditorUtility.DisplayDialog("Photon VR","Apply these project defaults to the selected session?","Apply","Cancel"))settings.Apply(selected,controller);
            }
            if(GUILayout.Button("Open Photon VR Toolkit"))PhotonVRToolkit.Open();
            EditorGUILayout.Space();PhotonVRPackageUpdater.Draw();
        }
    }
}
