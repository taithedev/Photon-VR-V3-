// A deterministic offline test double, not the actual Unity / Fusion SDK.
// Signatures used by production files follow the Fusion 2.1 reference.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace UnityEngine {
    public class SerializeField : Attribute { }
    public class RangeAttribute : Attribute { public RangeAttribute(int min,int max){} }
    [AttributeUsage(AttributeTargets.Class, AllowMultiple=true)]
    public class RequireComponent : Attribute { public RequireComponent(Type t){} }
    public class Object {
        public bool Destroyed;
        public static implicit operator bool(Object o) => o is not null && !o.Destroyed;
        public static void Destroy(Object o) { if (o is GameObject g) {g.Destroyed=true; foreach(var c in g.Components)c.Destroyed=true;} else if(o is not null)o.Destroyed=true; }
        public static void DontDestroyOnLoad(Object o) {}
        public static T Instantiate<T>(T o) where T:Object {
            if(o is Fusion.NetworkRunner original) return (T)(Object)original.Clone();
            throw new NotSupportedException();
        }
    }
    public class Component:Object {
        public GameObject gameObject;
        public Transform transform=>gameObject.transform;
        public T GetComponent<T>() where T:Component=>gameObject.GetComponent<T>();
    }
    public class Behaviour:Component { public bool enabled=true; }
    public class MonoBehaviour:Behaviour {}
    public class Transform:Component { public Transform parent; public Vector3 position; public Quaternion rotation=Quaternion.identity; }
    public class GameObject:Object {
        public readonly List<Component> Components=new();
        public Transform transform {get;}
        public GameObject(){transform=new Transform{gameObject=this};Components.Add(transform);}
        public T AddComponent<T>() where T:Component,new(){var c=new T{gameObject=this};Components.Add(c);return c;}
        public T GetComponent<T>() where T:Component=>Components.OfType<T>().FirstOrDefault();
        public T[] GetComponentsInChildren<T>(bool includeInactive) where T:Component=>Components.OfType<T>().ToArray();
    }
    public struct Vector3 {public static Vector3 zero=>default;}
    public struct Quaternion {public static Quaternion identity=>default;}
    public static class Mathf {public static int Clamp(int x,int min,int max)=>Math.Clamp(x,min,max);}
    public static class Time {public static float unscaledTime,unscaledDeltaTime;}
    public static class Debug { public static bool isDebugBuild=true;public static void LogWarning(object o){}}
    public static class PlayerPrefs {
        static readonly Dictionary<string,string> values=new();public static string GetString(string k,string d)=>values.TryGetValue(k,out var v)?v:d;
        public static void SetString(string k,string v)=>values[k]=v;public static void Save(){}
    }
}
namespace UnityEngine.SceneManagement {
    public enum LoadSceneMode{Single}
    public struct Scene {public int buildIndex;}
    public static class SceneManager{public static int BuildIndex=0; public static Scene GetActiveScene()=>new Scene{buildIndex=BuildIndex};}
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
    public enum ShutdownReason {Ok,GameNotFound,Error}
    public readonly record struct PlayerRef(int Value);
    public struct SceneRef {public static SceneRef FromIndex(int index)=>default;}
    public struct NetworkSceneInfo {public void AddSceneRef(SceneRef scene,LoadSceneMode mode){}}
    public class NetworkObject:Component {public bool HasStateAuthority=true;}
    public class NetworkSceneManagerDefault:Component {}
    public class SessionInfo {public string Name="RANDOM",Region="us";public int PlayerCount=1,MaxPlayers=10;public bool IsVisible=true;}
    public class StartGameArgs {
        public GameMode GameMode;public string SessionName;public int? PlayerCount;public bool? IsVisible,IsOpen,EnableClientSessionCreation;
        public NetworkSceneInfo Scene;public NetworkSceneManagerDefault SceneManager;public object AuthValues;public CancellationToken StartGameCancellationToken;
    }
    public struct StartGameResult {public bool Ok;public ShutdownReason ShutdownReason;}
    public class NetworkRunner:MonoBehaviour {
        public static Func<StartGameArgs,Task<StartGameResult>> StartHook;
        public static NetworkRunner Latest;
        public static StartGameArgs LastArgs;
        public static int ShutdownCalls, SpawnCalls;
        public static bool FailSpawn;
        public SessionInfo SessionInfo=new();
        public bool IsRunning,IsStarting,IsShutdown,ProvideInput;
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
        public string PlayerId="fixture-user";
        public static Func<CancellationToken,Task<PlayFabSession>> LoginHook;
        public static Func<CancellationToken,Task<object>> AuthHook;
        public static Task<PlayFabSession> LoginGuestAsync(string title,string id,CancellationToken ct=default)=>LoginHook?.Invoke(ct)??Task.FromResult(new PlayFabSession());
        public Task<object> FusionAuthAsync(string app,CancellationToken ct=default)=>AuthHook?.Invoke(ct)??Task.FromResult<object>(new object());
        public Task<string> GetPhotonTokenAsync(string app,CancellationToken ct=default)=>Task.FromResult("fixture-token");
    }
}
