// A deterministic offline test double, not the actual Unity / Fusion SDK.
// Signatures used by production files follow the Fusion 2.1 reference.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace UnityEngine {
    public class SerializeField : Attribute { }
    public class RangeAttribute : Attribute { public RangeAttribute(int min,int max){} public RangeAttribute(float min,float max){} }
    [AttributeUsage(AttributeTargets.Class, AllowMultiple=true)]
    public class RequireComponent : Attribute { public RequireComponent(Type t){} public RequireComponent(Type t,Type u){} }
    public class CreateAssetMenuAttribute:Attribute {public string fileName,menuName;}
    public class DisallowMultipleComponent:Attribute {}
    public class ScriptableObject:Object {}
    public class Object {
        public bool Destroyed;
        public string name;
        public static Object[] FindFixture=Array.Empty<Object>();
        public static T[] FindObjectsOfType<T>() where T:Object=>FindFixture.OfType<T>().Where(x=>x).ToArray();
        public int GetInstanceID()=>GetHashCode();
        public static implicit operator bool(Object o) => o is not null && !o.Destroyed;
        public static void Destroy(Object o) { if (o is GameObject g) {g.Destroyed=true; foreach(var c in g.Components)c.Destroyed=true;} else if(o is not null)o.Destroyed=true; }
        public static void DontDestroyOnLoad(Object o) {}
        public static T Instantiate<T>(T o) where T:Object {
            if(o is Fusion.NetworkRunner original) return (T)(Object)original.Clone();
            throw new NotSupportedException();
        }
    }
    public class Component:Object {
        public GameObject gameObject;public string tag="Untagged";
        public Transform transform=>gameObject.transform;
        public T GetComponent<T>() where T:Component=>gameObject.GetComponent<T>();
        public T GetComponentInParent<T>(bool includeInactive=false) where T:Component{
            for(var t=transform;t!=null;t=t.parent){var c=t.GetComponent<T>();if(c)return c;}return null;
        }
        public bool CompareTag(string x)=>tag==x;
        public T[] GetComponentsInChildren<T>(bool inactive=false) where T:Component=>gameObject.GetComponentsInChildren<T>(inactive);
    }
    public class Behaviour:Component { public bool enabled=true; public bool isActiveAndEnabled=>enabled&&gameObject.activeInHierarchy; }
    public class MonoBehaviour:Behaviour {}
    public class Transform:Component { public Transform parent; public new string name=>gameObject.name; public bool IsChildOf(Transform root){for(var t=this;t!=null;t=t.parent)if(t==root)return true;return false;} public Vector3 position,eulerAngles; public Quaternion rotation=Quaternion.identity; public void SetPositionAndRotation(Vector3 p,Quaternion q){position=p;rotation=q;} }
    public class GameObject:Object {
        public static List<GameObject> All=new(); public UnityEngine.SceneManagement.Scene scene;public readonly List<Component> Components=new(); public bool activeSelf=true;public bool activeInHierarchy=>activeSelf&&(transform.parent==null||transform.parent.gameObject.activeInHierarchy); public void SetActive(bool b){activeSelf=b;}
        public Transform transform {get;}
        public GameObject(){transform=new Transform{gameObject=this};Components.Add(transform);All.Add(this);name="GameObject";}
        public T AddComponent<T>() where T:Component,new(){var c=new T{gameObject=this};Components.Add(c);return c;}
        public T GetComponent<T>() where T:Component=>Components.OfType<T>().FirstOrDefault();
        public T[] GetComponentsInChildren<T>(bool includeInactive) where T:Component=>All.Where(g=>g&&g.transform.IsChildOf(transform)&&(includeInactive||g.activeInHierarchy)).SelectMany(g=>g.Components.OfType<T>()).ToArray();
    }
    public record struct Vector3(float x,float y,float z) {
        public static Vector3 zero=>default; public static Vector3 down=>new(0,-1,0);
        public float sqrMagnitude=>x*x+y*y+z*z;
        public static Vector3 operator +(Vector3 a,Vector3 b)=>new(a.x+b.x,a.y+b.y,a.z+b.z);
        public static Vector3 operator -(Vector3 a,Vector3 b)=>new(a.x-b.x,a.y-b.y,a.z-b.z);
        public static Vector3 operator *(Vector3 a,float b)=>new(a.x*b,a.y*b,a.z*b);
        public static Vector3 Lerp(Vector3 a,Vector3 b,float t)=>a+(b-a)*t;
        public static Vector3 MoveTowards(Vector3 a,Vector3 b,float limit){var d=b-a;var mag=MathF.Sqrt(d.sqrMagnitude);return mag<=limit?b:a+d*(limit/mag);}
    }
    public record struct Quaternion(float x,float y,float z,float w) {
        public static Quaternion identity=>new(0,0,0,1);
        public Quaternion normalized=>this;
        public static Quaternion Euler(float x,float y,float z)=>identity;
        public static float Dot(Quaternion a,Quaternion b)=>a.x*b.x+a.y*b.y+a.z*b.z+a.w*b.w;
        public static Quaternion Slerp(Quaternion a,Quaternion b,float t)=>b;
    }
    public class Collider:Component {}
    public class SphereCollider:Collider {} public class CapsuleCollider:Collider {} public class Camera:Behaviour {}
    public record struct Vector2(float x,float y);
    public record struct Rect(float x,float y,float width,float height);
    public static class Screen {public static int width=800,height=600;}
    public class GUISkin {public object box;} public static class GUI {public static GUISkin skin=new();public static bool enabled=true;public static bool Button(Rect r,string label)=>false;public static Rect Window(int id,Rect r,Action<int> callback,string title){callback(id);return r;}public static void DragWindow(Rect r){}}
    public class TextMesh:Component {public string text;public bool richText;}
    public class AudioSource:Component {public bool mute;}

    public static class Mathf {public static int Clamp(int x,int min,int max)=>Math.Clamp(x,min,max);public static float Clamp(float x,float min,float max)=>Math.Clamp(x,min,max); public static float Max(float a,float b)=>MathF.Max(a,b);public static float Min(float a,float b)=>MathF.Min(a,b);public static int RoundToInt(float x)=>(int)MathF.Round(x);public static float Abs(float x)=>MathF.Abs(x);public static float Exp(float x)=>MathF.Exp(x);}
    public static class Time {public static float unscaledTime,unscaledDeltaTime,deltaTime;}
    public static class Debug { public static bool isDebugBuild=true;public static void LogWarning(object o){}}
    public static class PlayerPrefs {
        static readonly Dictionary<string,string> values=new();public static string GetString(string k,string d)=>values.TryGetValue(k,out var v)?v:d;
        public static void SetString(string k,string v)=>values[k]=v;public static void Save(){}
    }
}
namespace UnityEngine.Events {public class UnityEvent {public event System.Action Listeners;public void Invoke()=>Listeners?.Invoke();public void AddListener(System.Action a)=>Listeners+=a;}}
namespace UnityEngine.SceneManagement {
    public enum LoadSceneMode{Single}
    public struct Scene {public int buildIndex;public bool isDirty,valid;public bool IsValid()=>valid;}
    public static class SceneManager{public static int BuildIndex=0; public static bool Dirty; public static int sceneCount=>1;public static Scene GetSceneAt(int i)=>new Scene{buildIndex=BuildIndex,isDirty=Dirty,valid=true};public static Scene GetActiveScene()=>GetSceneAt(0);}
}
namespace Fusion.Photon.Realtime {
    public class PhotonAppSettings : UnityEngine.Object {
        public static PhotonAppSettings Global=new();
        public Settings AppSettings=new();
        public class Settings {
            public string AppIdFusion="11111111-1111-1111-1111-111111111111",AppIdVoice="22222222-2222-2222-2222-222222222222",FixedRegion="us";
        }
    }
}
namespace Fusion {
    using UnityEngine;
    using UnityEngine.SceneManagement;
    public enum GameMode {Shared,Host,Client,Server}
    public enum NetworkSpawnStatus {Spawned,Queued,FailedToLoadPrefabSynchronously}
    public enum NetworkSpawnFlags {None,SharedModeStateAuthLocalPlayer}
    public enum ShutdownReason {Ok,GameNotFound,Error}
    public readonly record struct PlayerRef(int Value){public static PlayerRef None=>default;}
    public struct SceneRef {public static SceneRef FromIndex(int index)=>default;}
    public struct NetworkSceneInfo {public void AddSceneRef(SceneRef scene,LoadSceneMode mode){}}
    public class NetworkObject:Component {public bool HasStateAuthority=true,HasInputAuthority=true;public PlayerRef StateAuthority=new(1),InputAuthority=new(1);}
    public class NetworkTransform:Component {}
    public class NetworkBehaviour:MonoBehaviour {
        public NetworkRunner Runner;
        public NetworkObject Object=>GetComponent<NetworkObject>();
        public virtual void Spawned(){} public virtual void Despawned(NetworkRunner runner,bool hasState){}
        public virtual void Render(){} public virtual void FixedUpdateNetwork(){}
    }
    public class NetworkedAttribute:Attribute {}
    public class CapacityAttribute:Attribute {public CapacityAttribute(int n){}}
    public enum RpcSources {All} public enum RpcTargets {StateAuthority} public enum RpcHostMode {SourceIsHostPlayer} public enum RpcChannel {Unreliable}
    public class RpcAttribute:Attribute {public RpcAttribute(RpcSources s,RpcTargets t){} public RpcHostMode HostMode;public RpcChannel Channel;}
    public struct RpcInfo {public PlayerRef Source;}
    public struct TickTimer {
        private int? target;
        public bool ExpiredOrNotRunning(NetworkRunner n)=>!target.HasValue||n.Tick>=target.Value;
        public static TickTimer CreateFromTicks(NetworkRunner n,int t)=>new TickTimer{target=n.Tick+t};
        public static TickTimer CreateFromSeconds(NetworkRunner n,float s)=>CreateFromTicks(n,(int)Math.Ceiling(s/n.DeltaTime));
    }
    public struct NetworkBool {private bool value;public static implicit operator bool(NetworkBool b)=>b.value;public static implicit operator NetworkBool(bool b)=>new NetworkBool{value=b};}

    public class NetworkSceneManagerDefault:Component {}
    public class SessionInfo {public string Name="RANDOM",Region="us";public int PlayerCount=1,MaxPlayers=10;public bool IsVisible=true;}
    public class StartGameArgs {
        public GameMode GameMode;public string SessionName,CustomLobbyName;public int? PlayerCount;public bool? IsVisible,IsOpen,EnableClientSessionCreation;
        public NetworkSceneInfo Scene;public NetworkSceneManagerDefault SceneManager;public object AuthValues;public CancellationToken StartGameCancellationToken;
    }
    public struct StartGameResult {public bool Ok;public ShutdownReason ShutdownReason;}
    public class NetworkRunner:MonoBehaviour {
        public static Func<StartGameArgs,Task<StartGameResult>> StartHook;
        public static NetworkRunner Latest;
        public static StartGameArgs LastArgs;
        public static int ShutdownCalls, SpawnCalls;
        public static bool FailSpawn;public static PlayerRef? LastInputAuthority;public static NetworkSpawnFlags LastFlags;
        public SessionInfo SessionInfo=new();
        public bool IsRunning,IsStarting,IsShutdown,ProvideInput; public float DeltaTime=1f/60;public int Tick;
        public bool CanSpawn=>IsRunning;
        public GameMode GameMode;
        public bool IsServer=>GameMode==GameMode.Host||GameMode==GameMode.Server;
        public PlayerRef LocalPlayer=new(1);
        public List<PlayerRef> ActivePlayers=new(){new(1),new(2)};
        readonly Dictionary<PlayerRef,NetworkObject> objects=new();
        public NetworkRunner Clone(){
            var g=new GameObject();var r=g.AddComponent<NetworkRunner>();g.AddComponent<NetworkSceneManagerDefault>();
            Latest=r;return r;
        }
        public async Task<StartGameResult> StartGame(StartGameArgs args){
            LastArgs=args;IsStarting=true;GameMode=args.GameMode;
            try {
                var result=StartHook!=null?await StartHook(args):new StartGameResult{Ok=true};
                IsRunning=result.Ok;
                if(result.Ok){SessionInfo.Name=args.SessionName??"Random-Session";SessionInfo.IsVisible=args.IsVisible??true;SessionInfo.Region=Fusion.Photon.Realtime.PhotonAppSettings.Global.AppSettings.FixedRegion;SessionInfo.MaxPlayers=args.PlayerCount??10;}
                return result;
            } finally {IsStarting=false;}
        }
        public Task Shutdown(){ShutdownCalls++;IsRunning=false;IsShutdown=true;return Task.CompletedTask;}
        public bool TryGetPlayerObject(PlayerRef p,out NetworkObject o)=>objects.TryGetValue(p,out o);
        public NetworkSpawnStatus TrySpawn(NetworkObject prefab,out NetworkObject obj,Vector3? p,Quaternion? q,PlayerRef? authority,object callback,NetworkSpawnFlags flags){
            LastInputAuthority=authority;LastFlags=flags;
            if(FailSpawn){obj=null;return NetworkSpawnStatus.FailedToLoadPrefabSynchronously;}
            obj=Spawn(prefab,p??default,q??default,authority??LocalPlayer);return NetworkSpawnStatus.Spawned;
        }
        public NetworkObject Spawn(NetworkObject prefab,Vector3 p,Quaternion q,PlayerRef player){
            SpawnCalls++;
            if(FailSpawn)throw new InvalidOperationException("fixture missing prefab");
            return new GameObject().AddComponent<NetworkObject>();
        }
        public void SetPlayerObject(PlayerRef p,NetworkObject o)=>objects[p]=o;
        public void Despawn(NetworkObject o)=>Destroy(o);
    }
}
namespace PhotonVR.V3 {
    public class PlayFabSession {
        public string PlayerId="fixture-user";public string TitleId="fixture";public PlayFabSession(){}public PlayFabSession(string title,string player,string ticket){TitleId=title;PlayerId=player;}
        public static Func<CancellationToken,Task<PlayFabSession>> LoginHook; public static string LastGuestId;
        public static Func<CancellationToken,Task<object>> AuthHook;
        public static Task<PlayFabSession> LoginGuestAsync(string title,string id,CancellationToken ct=default){LastGuestId=id;return LoginHook?.Invoke(ct)??Task.FromResult(new PlayFabSession());}
        public static Task<PlayFabSession> LoginAndroidAsync(string title,string id,bool create,CancellationToken ct=default)=>Task.FromResult(new PlayFabSession(title,"android-player","fixture"));
        public static Task<PlayFabSession> LoginAccountAsync(string title,string name,string password,bool register,CancellationToken ct=default)=>Task.FromResult(new PlayFabSession(title,"account-player","fixture"));
        public Task<object> FusionAuthAsync(string app,CancellationToken ct=default)=>AuthHook?.Invoke(ct)??Task.FromResult<object>(new object());
        public Task<string> GetPhotonTokenAsync(string app,CancellationToken ct=default)=>Task.FromResult("fixture-token");
    }
}
