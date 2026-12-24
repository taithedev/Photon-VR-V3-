using System;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace PhotonVR.V3.Editor {
    // Each inspector keeps all original serialized settings and uses Unity's normal Undo and prefab overrides.
    public abstract class BrandedInspector:UnityEditor.Editor {
        protected abstract string Title {get;}
        protected abstract string Subtitle {get;}
        protected virtual string IconName=>target?target.GetType().Name:"Logo";
        protected virtual void Extra(){}
        public override void OnInspectorGUI(){
            PhotonVRBranding.Header(IconName,Title,Subtitle);
            DrawDefaultInspector();
            Extra();
        }
    }
    [CustomEditor(typeof(NetworkSession)),CanEditMultipleObjects]
    public sealed class NetworkSessionInspector:BrandedInspector {
        protected override string Title=>"Network Session";
        protected override string Subtitle=>"Fusion connection • room capacity • player spawning";
        private string validation;
        public override void OnInspectorGUI(){
            PhotonVRBranding.Header("NetworkSession",Title,Subtitle);
            serializedObject.Update();
            using(new EditorGUI.DisabledScope(true))PhotonVRBranding.Field(serializedObject,"m_Script");
            using(new EditorGUI.DisabledScope(EditorApplication.isPlaying)){
                PhotonVRBranding.Section("01 / Prefabs");
                PhotonVRBranding.Field(serializedObject,"runnerPrefab");
                PhotonVRBranding.Field(serializedObject,"playerPrefab");
                PhotonVRBranding.Field(serializedObject,"spawnPoint");
                PhotonVRBranding.Section("02 / Connection");
                PhotonVRBranding.Field(serializedObject,"fusionAppId","Fusion App ID (optional override)");
                PhotonVRBranding.Field(serializedObject,"voiceAppId","Voice App ID (optional override)");
                PhotonVRBranding.Field(serializedObject,"enableVoice","Enable optional voice");
                PhotonVRBranding.Field(serializedObject,"persistAcrossScenes");
                PhotonVRBranding.Field(serializedObject,"autoCreateLocalRig","Auto-add local rig if missing");
                PhotonVRBranding.Field(serializedObject,"autoCreateDeveloperPanel","Auto-add draggable dev tools");
                PhotonVRBranding.Field(serializedObject,"autoCreatePlayFabLogin","Auto-add PlayFab player login");
                PhotonVRBranding.Field(serializedObject,"maxPlayers","Room capacity (0 = Fusion default)");
                PhotonVRBranding.Field(serializedObject,"connectTimeoutSeconds");
                if(GUILayout.Button("Set capacity to default (10)"))serializedObject.FindProperty("maxPlayers").intValue=PhotonVRVersion.DefaultRoomCapacity;
                serializedObject.ApplyModifiedProperties();
            }
            Extra();
        }
        protected override void Extra(){
            if(targets.Length!=1)return;
            var session=(NetworkSession)target;
            PhotonVRBranding.Section("03 / Hardware tracking (Gorilla Locomotion / XR)");
            var rig=session.GetComponent<LocalVRRig>();
            if(!rig){
                var rigs=UnityEngine.Object.FindObjectsOfType<LocalVRRig>();
                if(rigs.Length==1)rig=rigs[0];
            }
            if(rig){
                var tracking=new SerializedObject(rig);tracking.Update();
                using(new EditorGUI.DisabledScope(EditorApplication.isPlaying)){
                    PhotonVRBranding.Field(tracking,"head","Head / Camera");
                    PhotonVRBranding.Field(tracking,"leftHand","Left Hand Controller");
                    PhotonVRBranding.Field(tracking,"rightHand","Right Hand Controller");
                    PhotonVRBranding.Field(tracking,"body","Body (optional)");
                    PhotonVRBranding.Field(tracking,"autoFindLocomotion","Auto-find local tracking");
                    PhotonVRBranding.Field(tracking,"locomotionSource","Locomotion Player (optional)");
                    PhotonVRBranding.Field(tracking,"locomotionRoot","Local rig root (optional)");
                    PhotonVRBranding.Field(tracking,"useCollisionFollowingHands");
                    tracking.ApplyModifiedProperties();
                    if(GUILayout.Button("Auto-find empty tracking slots")){
                        Undo.RecordObject(rig,"Auto-bind local rig");rig.AutoBind();EditorUtility.SetDirty(rig);
                        PrefabUtility.RecordPrefabInstancePropertyModifications(rig);
                        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(rig.gameObject.scene);
                    }
                }
                EditorGUILayout.HelpBox(rig.BindingStatus,MessageType.None);
            }else EditorGUILayout.HelpBox("Add / find local rig slots below. Do not use a remote network avatar as the hardware rig.",MessageType.Warning);
            PhotonVRBranding.Section("04 / Diagnostics");
            if(GUILayout.Button("Validate configuration")){
                try{session.ValidateConfiguration();validation="Basic configuration passed. Verify SDK weaving and cloud login separately.";}
                catch(Exception error){validation=error.Message;}
            }
            if(!string.IsNullOrEmpty(validation))EditorGUILayout.HelpBox(validation,MessageType.Info);
            if(EditorApplication.isPlaying){
                PhotonVRBranding.Status("Connection",session.CurrentStatus);
                PhotonVRBranding.Status("Room",session.RoomName);
                PhotonVRBranding.Status("Region",session.Region);
                PhotonVRBranding.Status("Queue",session.QueueName??"Default / none");
                PhotonVRBranding.Status("Players",session.Connected?$"{session.PlayerCount}/{session.Capacity}":"—");
                PhotonVRBranding.Status("Voice",session.VoiceAvailable?"Available":"Unavailable");
                if(GUILayout.Button("Open live Developer Dashboard"))DeveloperWindow.Open();
            }
            if(!EditorApplication.isPlaying&&GUILayout.Button("Add / find local rig slots")){
                var rig=SetupTools.EnsureLocalRig(session);
                if(rig)Selection.activeGameObject=rig.gameObject;
            }
            if(!EditorApplication.isPlaying&&!session.GetComponent<RuntimeDeveloperPanel>()&&GUILayout.Button("Add draggable developer panel"))
                Undo.AddComponent<RuntimeDeveloperPanel>(session.gameObject);
            if(!EditorApplication.isPlaying&&GUILayout.Button("Use my own network avatar prefab"))CustomAvatarTools.Open();
            if(!EditorApplication.isPlaying&&!session.GetComponent<PlayFabLogin>()&&GUILayout.Button("Add PlayFab Login component"))Undo.AddComponent<PlayFabLogin>(session.gameObject);
            if(GUILayout.Button("Open setup wizard"))SetupWizard.Open();
        }
        public override bool RequiresConstantRepaint()=>EditorApplication.isPlaying;
    }
    [CustomEditor(typeof(SessionController)),CanEditMultipleObjects]
    public sealed class SessionControllerInspector:BrandedInspector {
        protected override string Title=>"Session Controller";
        protected override string Subtitle=>"PlayFab identity • public, code and queue rooms";
        protected override void Extra(){
            EditorGUILayout.HelpBox("Use your public PlayFab Title ID. No developer secrets. Development guest login is for testing only.",MessageType.Info);
            if(targets.Length==1&&EditorApplication.isPlaying){
                var session=(SessionController)target;
                PhotonVRBranding.Section("Live connection");
                PhotonVRBranding.Status("Status",session.State);
                PhotonVRBranding.Status("Identity",session.SignedIn?"Signed in":"Not signed in");
                EditorGUILayout.HelpBox(session.AuthStatus,MessageType.Info);
                using(new EditorGUI.DisabledScope(session.Busy)){
                    if(session.DevelopmentLoginAllowed&&!session.SignedIn&&GUILayout.Button("Development sign-in"))_=session.DevelopmentLoginAsync();
                    if(GUILayout.Button("Join public room"))_=session.JoinPublicAsync();
                    if(session.HasDefaultQueue&&GUILayout.Button("Join default queue"))_=session.JoinDefaultQueueAsync();
                    if(GUILayout.Button("Rejoin previous"))_=session.RejoinLastAsync();
                }
                if(GUILayout.Button("Cancel connection"))session.CancelConnection();
                if(GUILayout.Button("Leave room"))_=session.DisconnectAsync();
            }
            if(GUILayout.Button("Project Settings"))SettingsService.OpenProjectSettings("Project/Photon VR V3");
        }
        public override bool RequiresConstantRepaint()=>EditorApplication.isPlaying;
    }
    [CustomEditor(typeof(LocalVRRig)),CanEditMultipleObjects]
    public sealed class LocalRigInspector:BrandedInspector {
        protected override string Title=>"Local VR Rig";
        protected override string Subtitle=>"Hardware head, body and hand tracking references";
        private string result;
        protected override void Extra(){
            if(targets.Length!=1)return;
            var rig=(LocalVRRig)target;
            EditorGUILayout.HelpBox(rig.head&&rig.leftHand&&rig.rightHand?"Required anchors assigned. The body anchor is optional.":"Assign Head, LeftHand and RightHand on your local XR origin.",rig.head&&rig.leftHand&&rig.rightHand?MessageType.Info:MessageType.Warning);
            using(new EditorGUI.DisabledScope(EditorApplication.isPlaying)){
                if(GUILayout.Button("Auto-find Gorilla / XR references (empty only)")){
                    Undo.RecordObject(rig,"Auto-bind local VR rig");result=rig.AutoBind();EditorUtility.SetDirty(rig);
                    PrefabUtility.RecordPrefabInstancePropertyModifications(rig);
                    UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(rig.gameObject.scene);
                }
                if(GUILayout.Button("Bind unique named child anchors (empty fields only)")){
                    serializedObject.Update();
                    var children=rig.GetComponentsInChildren<Transform>(true);
                    int assigned=0;
                    foreach(var entry in new[]{("head","Head"),("body","Body"),("leftHand","LeftHand"),("rightHand","RightHand")}){
                        var property=serializedObject.FindProperty(entry.Item1);
                        if(property.objectReferenceValue)continue;
                        var matches=children.Where(t=>t!=rig.transform&&GorillaRigResolver.IsLocalAnchor(t)&&string.Equals(t.name,entry.Item2,StringComparison.OrdinalIgnoreCase)).ToArray();
                        if(matches.Length==1){property.objectReferenceValue=matches[0];assigned++;}
                    }
                    serializedObject.ApplyModifiedProperties();
                    result="Assigned "+assigned+" unique empty anchors. Ambiguous or missing anchors remain unchanged.";
                }
            }
            if(result!=null)EditorGUILayout.HelpBox(result,MessageType.None);
        }
    }
    [CustomEditor(typeof(VRPlayer)),CanEditMultipleObjects]
    public sealed class VRPlayerInspector:BrandedInspector {
        protected override string Title=>"Network VR Player";
        protected override string Subtitle=>"Replicated avatar and PUN-style rig hierarchy";
        protected override void Extra(){
            serializedObject.Update();
            bool complete=new[]{"head","leftHand","rightHand"}.All(n=>serializedObject.FindProperty(n)?.objectReferenceValue!=null);
            EditorGUILayout.HelpBox(complete?"Head and both hands assigned. Body is optional. Hide local meshes, not tracking anchors.":"Assign Head, LeftHand and RightHand to the avatar prefab.",complete?MessageType.Info:MessageType.Warning);
            if(targets.Length==1&&EditorApplication.isPlaying)PhotonVRBranding.Status("Local authority",((VRPlayer)target).IsLocal?"Local":"Remote / not spawned");
        }
    }
    [CustomEditor(typeof(RoomQueueProfile)),CanEditMultipleObjects]
    public sealed class RoomQueueProfileInspector:BrandedInspector {
        protected override string Title=>"Room Queue";
        protected override string Subtitle=>"Dedicated Photon custom lobby • matchmaking profile";
        protected override void Extra(){
            if(targets.Length!=1)return;
            var profile=(RoomQueueProfile)target;
            try{PhotonVRBranding.Status("Photon lobby",profile.LobbyName);}
            catch(Exception error){EditorGUILayout.HelpBox(error.Message,MessageType.Warning);return;}
            var controller=EditorApplication.isPlaying?UnityEngine.Object.FindObjectOfType<SessionController>():null;
            using(new EditorGUI.DisabledScope(!controller||controller.Busy)){
                if(GUILayout.Button("Test this queue in Play Mode"))_=controller.JoinQueueAsync(profile);
            }
        }
    }
    [CustomEditor(typeof(AvatarIdentity)),CanEditMultipleObjects]public sealed class AvatarIdentityInspector:BrandedInspector{protected override string Title=>"Avatar Identity";protected override string Subtitle=>"Synchronized display name (not account identity)";}
    [CustomEditor(typeof(AvatarNameBillboard)),CanEditMultipleObjects]public sealed class AvatarNameBillboardInspector:BrandedInspector{protected override string Title=>"Player Name Billboard";protected override string Subtitle=>"Face the local camera";}
    [CustomEditor(typeof(PlayerAppearance)),CanEditMultipleObjects]public sealed class PlayerAppearanceInspector:BrandedInspector{protected override string Title=>"Player Appearance";protected override string Subtitle=>"Networked color and renderer targets";}
    [CustomEditor(typeof(Wardrobe)),CanEditMultipleObjects]public sealed class WardrobeInspector:BrandedInspector{protected override string Title=>"Wardrobe";protected override string Subtitle=>"Cosmetic slots and verified entitlement restrictions";}
    [CustomEditor(typeof(WardrobeStation)),CanEditMultipleObjects]public sealed class WardrobeStationInspector:BrandedInspector{protected override string Title=>"Wardrobe Station";protected override string Subtitle=>"Local previews and equipment controls";}
    [CustomEditor(typeof(HandTag)),CanEditMultipleObjects]public sealed class HandTagInspector:BrandedInspector{
        protected override string Title=>"Hand Tag";protected override string Subtitle=>"Local input identifier";
        protected override void Extra()=>EditorGUILayout.HelpBox("Attach to local tracked hands only, never to remote avatar colliders.",MessageType.Info);
    }
    [CustomEditor(typeof(HandButton)),CanEditMultipleObjects]public sealed class HandButtonInspector:BrandedInspector{
        protected override string Title=>"Hand Button";protected override string Subtitle=>"Collider interaction and local UnityEvent";
        protected override void Extra(){if(targets.Length==1&&EditorApplication.isPlaying&&GUILayout.Button("Test local press"))((HandButton)target).Press();}
    }
    [CustomEditor(typeof(NetworkTriggerVisual)),CanEditMultipleObjects]public sealed class TriggerVisualInspector:BrandedInspector{protected override string Title=>"Trigger Visual";protected override string Subtitle=>"Replicated active/inactive indicator";}
    [CustomEditor(typeof(OSConsole)),CanEditMultipleObjects]public sealed class OSConsoleInspector:BrandedInspector{protected override string Title=>"OS Console";protected override string Subtitle=>"Physical room terminal and commands";}
    [CustomEditor(typeof(OSTerminal)),CanEditMultipleObjects]public sealed class OSTerminalInspector:BrandedInspector{protected override string Title=>"Developer Terminal";protected override string Subtitle=>"Local development command history";}
    [CustomEditor(typeof(GlobalTitleState)),CanEditMultipleObjects]public sealed class GlobalTitleStateInspector:BrandedInspector{protected override string Title=>"Global Title State";protected override string Subtitle=>"Read-only HTTPS cross-session feed";}
    [CustomEditor(typeof(DemoRigDriver)),CanEditMultipleObjects]public sealed class DemoRigInspector:BrandedInspector{protected override string Title=>"Demo Rig Driver";protected override string Subtitle=>"Desktop movement and optional XR pose input";}
    [CustomEditor(typeof(DemoRoomPanel)),CanEditMultipleObjects]public sealed class DemoRoomPanelInspector:BrandedInspector{protected override string Title=>"Demo Room Panel";protected override string Subtitle=>"Multiplayer lab test controls";}
    [CustomEditor(typeof(RuntimeDeveloperPanel)),CanEditMultipleObjects]public sealed class RuntimeDeveloperPanelInspector:BrandedInspector{protected override string Title=>"Runtime Developer Panel";protected override string Subtitle=>"Draggable, development-only room and diagnostic tools";}
    [CustomEditor(typeof(PlayFabLogin)),CanEditMultipleObjects]public sealed class PlayFabLoginInspector:BrandedInspector{
        protected override string Title=>"PlayFab Login";protected override string Subtitle=>"Android / existing SDK / player account login";
        protected override void Extra(){EditorGUILayout.HelpBox("Automatic Android login requests the documented PlayFab API. New titles may restrict anonymous creation; use an existing verified login or player account instead. Never add a developer secret to an APK.",MessageType.Info);
            if(targets.Length==1&&EditorApplication.isPlaying)EditorGUILayout.HelpBox(((PlayFabLogin)target).Status,MessageType.Info);
        }
    }
}
