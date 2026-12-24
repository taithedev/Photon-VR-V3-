using System;
using System.IO;
using UnityEditor;
using UnityEditor.PackageManager;
using UnityEditor.PackageManager.Requests;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.SceneManagement;
namespace PhotonVR.V3.Editor {
    // Editor-only; no updater, HTTP polling or file installation in the built game.
    [InitializeOnLoad]
    public static class PhotonVRPackageUpdater {
        [Serializable] private sealed class Releases{public PublishedRelease[] items;}
        [Serializable] private sealed class TagRef{public RefEntry @object;}
        [Serializable] private sealed class RefEntry{public string type,sha;}
        [Serializable] private sealed class PackageMetadata{public string name,version;}
        private enum Step {None,List,Tag,Metadata,Archive}
        private static UnityWebRequest request;
        private static AddRequest install;
        private static Step step;
        private static PublishedRelease candidate;
        private static PublishedAsset archive;
        private static bool verified;
        private static string stagedPath;
        private static string status="Waiting for update check.";
        private static double nextTick;
        private const string LastCheck="PhotonVRV3.Update.LastCheck";
        private const string Attempt="PhotonVRV3.Update.Attempt";
        private static readonly long Interval=TimeSpan.FromHours(4).Ticks;
        static PhotonVRPackageUpdater(){
            EditorApplication.update+=Tick;
            AssemblyReloadEvents.beforeAssemblyReload+=DisposeRequest;
            EditorApplication.quitting+=DisposeRequest;
        }
        private static bool CanCheck()=>!Application.isBatchMode&&!EditorApplication.isPlayingOrWillChangePlaymode&&!EditorApplication.isCompiling&&!EditorApplication.isUpdating&&!BuildPipeline.isBuildingPlayer;
        private static bool Idle(){
            if(!CanCheck())return false;
            if(PrefabStageUtility.GetCurrentPrefabStage()!=null)return false;
            for(int i=0;i<SceneManager.sceneCount;i++)if(SceneManager.GetSceneAt(i).isDirty)return false;
            return true;
        }
        private static bool IsDirectGit(){
            try{
                var info=UnityEditor.PackageManager.PackageInfo.FindForAssembly(typeof(PhotonVRPackageUpdater).Assembly);
                if(info==null||info.name!=PackageUpdatePolicy.PackageName||!info.isDirectDependency||info.source!=PackageSource.Git||info.version!=PhotonVRVersion.Current)return false;
                string manifest=Path.GetFullPath(Path.Combine(Application.dataPath,"../Packages/manifest.json"));
                var file=new FileInfo(manifest);
                return file.Exists&&file.Length<=1024*1024&&PackageUpdatePolicy.IsOfficialGitDependency(File.ReadAllText(manifest));
            }catch{return false;}
        }
        private static bool IsAssetsImport(){
            try{return UnityEditor.PackageManager.PackageInfo.FindForAssembly(typeof(PhotonVRPackageUpdater).Assembly)==null;}
            catch{return false;}
        }
        [MenuItem("Tools/Photon VR V3/Check for Updates")]
        public static void CheckNow(){
            if(request!=null||install!=null)return;
            if(Application.isBatchMode||EditorApplication.isPlayingOrWillChangePlaymode){status="Exit Play Mode to check for updates.";return;}
            candidate=null;archive=null;stagedPath=null;verified=false;
            SessionState.SetString(LastCheck,DateTime.UtcNow.Ticks.ToString());
            status="Checking official GitHub releases...";
            Begin(PackageUpdatePolicy.Api+"/releases?per_page=30",Step.List);
        }
        private static void Begin(string url,Step next){
            DisposeRequest();
            try{
                var current=UnityWebRequest.Get(url);
                current.timeout=25;
                current.redirectLimit=next==Step.Archive?5:0;
                if(next!=Step.Archive)current.SetRequestHeader("Accept","application/vnd.github+json");
                request=current;step=next;current.SendWebRequest();
            }catch(Exception e){Fail("Update request could not start ("+e.GetType().Name+").");}
        }
        private static void DisposeRequest(){
            if(request!=null){request.Dispose();request=null;}
            step=Step.None;
        }
        private static void Fail(string message){
            DisposeRequest();candidate=null;archive=null;verified=false;stagedPath=null;status=message;
        }
        private static void Tick(){
            if(Application.isBatchMode)return;
            if(EditorApplication.timeSinceStartup<nextTick)return;
            nextTick=EditorApplication.timeSinceStartup+.75;
            try{
                if(install!=null){
                    if(!install.IsCompleted)return;
                    var result=install;install=null;
                    if(result.Status==StatusCode.Success){status="Package Manager installed "+result.Result.version+". Let Unity finish compiling; rebuild the game and verify Fusion weaving.";verified=false;}
                    else status="Package Manager update failed. Current project was not force-edited; see Package Manager and retry manually.";
                    return;
                }
                if(request!=null){
                    var limit=step==Step.Archive?PackageUpdatePolicy.MaxArchiveBytes:2*1024*1024;
                    if(request.downloadedBytes>(ulong)limit){request.Abort();Fail("Update response exceeded its size limit.");return;}
                    if(!request.isDone)return;
                    var done=step;
                    if(request.result!=UnityWebRequest.Result.Success){long code=request.responseCode;Fail("Update check failed (HTTP "+code+"). Retry from Updates.");return;}
                    var data=request.downloadHandler.data;
                    string body=done==Step.Archive?null:request.downloadHandler.text;
                    DisposeRequest();
                    switch(done){
                        case Step.List:
                            var response=JsonUtility.FromJson<Releases>("{\"items\":"+body+"}");
                            candidate=PackageUpdatePolicy.Select(response?.items,PhotonVRVersion.Current,PhotonVRProjectSettings.instance.IncludePreviewUpdates);
                            if(candidate==null){status="You're on the latest eligible published version.";return;}
                            status="Checking release tag and commit...";
                            Begin(PackageUpdatePolicy.Api+"/git/ref/tags/"+candidate.tag_name,Step.Tag);return;
                        case Step.Tag:
                            var reference=JsonUtility.FromJson<TagRef>(body);
                            if(!PackageUpdatePolicy.VerifiedRef(candidate,reference?.@object?.type,reference?.@object?.sha)){Fail("Release tag does not match the published commit.");return;}
                            // Raw content comes only from the expected official repository and validated SHA.
                            Begin("https://raw.githubusercontent.com/taithedev/Photon-VR-V3-/"+candidate.target_commitish+"/package.json",Step.Metadata);return;
                        case Step.Metadata:
                            var metadata=JsonUtility.FromJson<PackageMetadata>(body);
                            if(!PackageUpdatePolicy.VerifiedManifest(candidate,metadata?.name,metadata?.version)){Fail("Package metadata did not match the release.");return;}
                            verified=true;status="Verified update "+candidate.tag_name+".";
                            if(IsAssetsImport()&&PhotonVRProjectSettings.instance.AutomaticArchiveDownloads)StageArchive();
                            return;
                        case Step.Archive:
                            if(!PackageUpdatePolicy.VerifyArchive(archive,data)){Fail("Unity package checksum or size mismatch. Not imported.");return;}
                            string path=ArchivePath();
                            Directory.CreateDirectory(Path.GetDirectoryName(path));
                            if(File.Exists(path)){
                                if(!VerifyFile(path)){status="Cached update has an unexpected checksum. Not overwritten.";return;}
                            }else{
                                using(var stream=new FileStream(path,FileMode.CreateNew,FileAccess.Write))stream.Write(data,0,data.Length);
                            }
                            stagedPath=path;
                            status="Verified update downloaded. Review Import package to keep local modifications safe.";return;
                    }
                }
                if(verified&&candidate!=null&&PhotonVRProjectSettings.instance.AutomaticUpdateChecks&&PhotonVRProjectSettings.instance.AutomaticGitUpdates&&
                   (!candidate.prerelease||PhotonVRProjectSettings.instance.IncludePreviewUpdates)&&
                   SessionState.GetString(Attempt,"")!=candidate.tag_name&&Idle()&&IsDirectGit()){
                    StartInstall(false);return;
                }
                if(!PhotonVRProjectSettings.instance.AutomaticUpdateChecks||!CanCheck())return;
                long.TryParse(SessionState.GetString(LastCheck,"0"),out var last);
                if(DateTime.UtcNow.Ticks-last>=Interval)CheckNow();
            }catch(Exception e){Fail("Updater paused ("+e.GetType().Name+"). No automatic retry until the next scheduled check.");}
        }
        private static void StartInstall(bool manual){
            if(!verified||candidate==null||request!=null||install!=null||!IsDirectGit()||!Idle())return;
            if(candidate.prerelease&&!PhotonVRProjectSettings.instance.IncludePreviewUpdates)return;
            if(!manual&&SessionState.GetString(Attempt,"")==candidate.tag_name)return;
            if(manual&&!EditorUtility.DisplayDialog("Photon VR Update","Upgrade the official Git package to "+candidate.tag_name+"? Other multiplayer clients must use compatible versions. Unity will recompile.","Install","Cancel"))return;
            SessionState.SetString(Attempt,candidate.tag_name);
            status="Updating Photon VR with Unity Package Manager...";
            try{install=Client.Add(PackageUpdatePolicy.CommitUrl(candidate.target_commitish));}
            catch(Exception e){status="Package Manager rejected the update ("+e.GetType().Name+").";}
        }
        private static string ArchivePath(){
            string dir=Path.GetFullPath(Path.Combine(Application.dataPath,"../Library/PhotonVRV3Updates"));
            return Path.Combine(dir,archive.digest.Substring(7,16)+"-"+archive.name);
        }
        private static bool VerifyFile(string path){
            var file=new FileInfo(path);
            return file.Exists&&file.Length==archive.size&&PackageUpdatePolicy.VerifyArchive(archive,File.ReadAllBytes(path));
        }
        private static void StageArchive(){
            if(!verified||candidate==null||!IsAssetsImport()||request!=null)return;
            archive=PackageUpdatePolicy.Archive(candidate);
            if(archive==null){status="No checksum-verifiable Unity package on this release. Use the release page.";return;}
            string cached=ArchivePath();
            if(File.Exists(cached)){
                if(VerifyFile(cached)){stagedPath=cached;status="Verified update already downloaded. Review import.";return;}
                status="Cached update has unexpected content. Remove the invalid cache manually or use the release page.";return;
            }
            status="Downloading checksum-verifiable Unity package...";
            Begin(PackageUpdatePolicy.Web+"/releases/download/"+candidate.tag_name+"/"+archive.name,Step.Archive);
        }
        private static void ImportStaged(){
            if(!verified||!IsAssetsImport()||!Idle()||string.IsNullOrEmpty(stagedPath)||!File.Exists(stagedPath))return;
            if(!VerifyFile(stagedPath)){status="Staged package changed. Download again.";stagedPath=null;return;}
            if(!EditorUtility.DisplayDialog("Review update","Back up modified Photon VR package scripts before importing. Generated assets are separate; review Unity's import selection. Continue?","Review import","Cancel"))return;
            AssetDatabase.ImportPackage(stagedPath,true);
            status="Import review opened. Complete Unity's import dialog.";
        }
        public static void Draw(){
            EditorGUILayout.LabelField("PHOTON VR / UPDATES",EditorStyles.boldLabel);
            EditorGUILayout.LabelField("Installed",PhotonVRVersion.Current);
            EditorGUILayout.LabelField("Source",IsDirectGit()?"Official Git package":IsAssetsImport()?"Assets import":"Other package source (manual only)");
            EditorGUILayout.HelpBox(status,MessageType.Info);
            if(verified&&candidate!=null)EditorGUILayout.LabelField("Available",candidate.tag_name);
            using(new EditorGUI.DisabledScope(request!=null||install!=null||EditorApplication.isPlaying)){
                if(GUILayout.Button("Check now"))CheckNow();
                if(verified&&candidate!=null){
                    if(IsDirectGit()){
                        using(new EditorGUI.DisabledScope(!Idle()))
                            if(GUILayout.Button("Install verified Git update"))StartInstall(true);
                        EditorGUILayout.HelpBox("Automatic updates wait for saved scenes, no prefab stage, no play mode, builds or compilation. Rebuild all multiplayer clients after package changes.",MessageType.None);
                    }else if(IsAssetsImport()){
                        if(string.IsNullOrEmpty(stagedPath)&&GUILayout.Button("Download verified Unity package"))StageArchive();
                        using(new EditorGUI.DisabledScope(!Idle()||string.IsNullOrEmpty(stagedPath)))
                            if(GUILayout.Button("Review and import downloaded update"))ImportStaged();
                        EditorGUILayout.HelpBox("Assets imports are never silently overwritten. Automatic Git updates require installing the official repository in Package Manager instead of a duplicated Assets copy.",MessageType.Warning);
                    }
                    if(GUILayout.Button("Open release notes"))Application.OpenURL(PackageUpdatePolicy.Web+"/releases/tag/"+candidate.tag_name);
                }
            }
            if(GUILayout.Button("Update preferences"))SettingsService.OpenProjectSettings("Project/Photon VR V3");
        }
    }
}
