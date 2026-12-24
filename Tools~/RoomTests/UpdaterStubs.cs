// Editor/HTTP/Package Manager test doubles: exercise the production updater state machine.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Reflection;
namespace UnityEngine {
    public enum RuntimePlatform {WindowsPlayer,Android}
    public static class SystemInfo {public static string deviceUniqueIdentifier="device-fixture",unsupportedIdentifier="unsupported";}
    public static class Application {
        public static bool isBatchMode;public static RuntimePlatform platform;
        public static string dataPath;
        public static void OpenURL(string url){}
    }
    public static class GUILayout {
        public static bool Button(string title)=>false;public static void BeginArea(Rect r,object style){} public static void EndArea(){} public static string PasswordField(string p,char c,int max)=>p; public static int Toolbar(int current,string[] labels)=>current;
        public static Vector2 BeginScrollView(Vector2 scroll)=>scroll; public static void EndScrollView(){}
        public static void Label(string title){} public static string TextField(string value,int max)=>value;
        public static float HorizontalSlider(float value,float min,float max)=>value;
    }
    public static class JsonUtility {
        public static T FromJson<T>(string text) {
            using var doc=JsonDocument.Parse(text);
            return (T)Read(typeof(T),doc.RootElement);
        }
        private static object Read(Type t,JsonElement value){
            if(value.ValueKind==JsonValueKind.Null)return null;
            if(t==typeof(string))return value.GetString();
            if(t==typeof(bool))return value.GetBoolean();
            if(t==typeof(long))return value.GetInt64();
            if(t.IsArray){
                var entries=value.EnumerateArray().ToArray();var a=Array.CreateInstance(t.GetElementType(),entries.Length);
                for(int i=0;i<entries.Length;i++)a.SetValue(Read(t.GetElementType(),entries[i]),i);return a;
            }
            var obj=Activator.CreateInstance(t,true);
            foreach(var field in t.GetFields(BindingFlags.Public|BindingFlags.Instance))
                if(value.TryGetProperty(field.Name,out var child))field.SetValue(obj,Read(field.FieldType,child));
            return obj;
        }
    }
}
namespace UnityEngine.Networking {
    public class DownloadHandler {
        public byte[] data;public string text=>Encoding.UTF8.GetString(data);
    }
    public class UnityWebRequest:IDisposable {
        public static Dictionary<string,byte[]> Fixtures=new();
        public static List<string> Requests=new();
        public enum Result {Success,ConnectionError}
        public int timeout,redirectLimit;
        public bool isDone;
        public long responseCode;
        public ulong downloadedBytes=> (ulong)(downloadHandler?.data?.Length??0);
        public Result result;
        public DownloadHandler downloadHandler;
        private string url;
        public static UnityWebRequest Get(string url)=>new UnityWebRequest{url=url};
        public void SetRequestHeader(string k,string v){}
        public void SendWebRequest(){Requests.Add(url);if(Fixtures.TryGetValue(url,out var data)){downloadHandler=new DownloadHandler{data=data};result=Result.Success;responseCode=200;}else{result=Result.ConnectionError;responseCode=404;}isDone=true;}
        public void Abort(){isDone=true;}
        public void Dispose(){}
    }
}
namespace UnityEditor {
    public class InitializeOnLoadAttribute:Attribute {}
    public class MenuItem:Attribute {public MenuItem(string title){}}
    public static class EditorApplication {
        public static event Action update,quitting;
        public static bool isPlaying,isPlayingOrWillChangePlaymode,isCompiling,isUpdating;
        public static double timeSinceStartup;
        public static void Pump(){timeSinceStartup+=1;update?.Invoke();}
    }
    public static class AssemblyReloadEvents {public static event Action beforeAssemblyReload;}
    public static class BuildPipeline {public static bool isBuildingPlayer;}
    public static class SessionState {
        static Dictionary<string,string> data=new();
        public static string GetString(string key,string fallback)=>data.TryGetValue(key,out var v)?v:fallback;
        public static void SetString(string key,string value)=>data[key]=value;
    }
    public static class EditorUtility {public static bool DisplayDialog(string title,string text,string ok,string cancel)=>true;}
    public enum MessageType {None,Info,Warning}
    public static class EditorStyles {public static object boldLabel;}
    public static class EditorGUILayout {
        public static void LabelField(string title,object style){}
        public static void HelpBox(string text,MessageType type){}
    }
    public static class EditorGUI {public struct DisabledScope:IDisposable{public DisabledScope(bool disabled){}public void Dispose(){}}}
    public static class SettingsService {public static void OpenProjectSettings(string path){}}
    public static class AssetDatabase {public static string Imported;public static bool Interactive;public static void ImportPackage(string path,bool interactive){Imported=path;Interactive=interactive;}}
}
namespace UnityEditor.SceneManagement {
    public static class PrefabStageUtility {public static object Stage;public static object GetCurrentPrefabStage()=>Stage;}
}
namespace UnityEditor.PackageManager {
    public enum PackageSource {Git,Local}
    public enum StatusCode {Success,Failure}
    public class PackageInfo {
        public static PackageInfo Installed;
        public static PackageInfo FindForAssembly(Assembly a)=>Installed;
        public string name,version;public bool isDirectDependency;public PackageSource source;
    }
    public static class Client {
        public static string LastAdded;
        public static Requests.AddRequest Add(string url){LastAdded=url;return new Requests.AddRequest{IsCompleted=true,Status=StatusCode.Success,Result=new PackageInfo{version="0.9.0"}};}
    }
    namespace Requests {
        public class AddRequest {public bool IsCompleted;public StatusCode Status;public PackageInfo Result;}
    }
}
namespace PhotonVR.V3.Editor {
    public class PhotonVRProjectSettings {
        public static PhotonVRProjectSettings instance=new();
        public bool AutomaticUpdateChecks=true,AutomaticGitUpdates=true,AutomaticArchiveDownloads=true,IncludePreviewUpdates=true;
    }
}
