using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Fusion;
using UnityEngine;
using UnityEngine.SceneManagement;
namespace PhotonVR.V3 {
    public sealed class NetworkSession : MonoBehaviour {
        [SerializeField] private NetworkRunner runnerPrefab;
        [SerializeField] private NetworkObject playerPrefab;
        [SerializeField] private string fusionAppId, voiceAppId;
        [SerializeField] private bool enableVoice=true;
        [SerializeField,Range(2,64)] private int maxPlayers=10;
        public NetworkRunner Runner {get;private set;}
        public bool Busy {get;private set;}
        public event Action<string> Status;
        private readonly Dictionary<PlayerRef,NetworkObject> players=new Dictionary<PlayerRef,NetworkObject>();
        private CancellationTokenSource lifetime;
        private void Awake(){lifetime=new CancellationTokenSource();if(transform.parent==null)DontDestroyOnLoad(gameObject);}
        public async Task JoinAsync(PlayFabSession identity,string room,GameMode mode=GameMode.Shared) {
            if(Busy||Runner!=null) throw new InvalidOperationException("Leave the existing session first.");
            if(identity==null||!runnerPrefab||!playerPrefab||string.IsNullOrWhiteSpace(room)||room.Length>64)
                throw new ArgumentException("Identity, runner, player prefab and a room name (1-64 characters) are required.");
            if(mode!=GameMode.Shared&&mode!=GameMode.Host&&mode!=GameMode.Client)
                throw new ArgumentException("This client API supports Shared, Host and Client modes.");
            Busy=true;
            var ct=lifetime.Token;
            try {
                Status?.Invoke("Authenticating");
                var auth=await identity.FusionAuthAsync(fusionAppId,ct);
                ct.ThrowIfCancellationRequested();
                Runner=Instantiate(runnerPrefab);
                Runner.ProvideInput=true;
                var manager=Runner.GetComponent<NetworkSceneManagerDefault>();
                if(!manager) manager=Runner.gameObject.AddComponent<NetworkSceneManagerDefault>();
                if(enableVoice) await VoiceBridge.ConfigureAsync(Runner.gameObject,identity,voiceAppId,ct);
                var index=SceneManager.GetActiveScene().buildIndex;
                if(index<0) throw new InvalidOperationException("Add the active scene to Build Settings.");
                var scene=new NetworkSceneInfo();
                scene.AddSceneRef(SceneRef.FromIndex(index),LoadSceneMode.Single);
                Status?.Invoke("Connecting");
                var result=await Runner.StartGame(new StartGameArgs {
                    GameMode=mode,SessionName=room.Trim(),PlayerCount=maxPlayers,
                    Scene=scene,SceneManager=manager,AuthValues=auth,StartGameCancellationToken=ct
                });
                if(!result.Ok) throw new InvalidOperationException("Fusion connection failed: "+result.ShutdownReason);
                Status?.Invoke("Connected");
            } catch {
                await StopRunnerAsync();
                throw;
            } finally { Busy=false; }
        }
        public async Task LeaveAsync(){
            if(Busy) throw new InvalidOperationException("A session operation is in progress.");
            Busy=true;
            try{await StopRunnerAsync();Status?.Invoke("Disconnected");}finally{Busy=false;}
        }
        private async Task StopRunnerAsync(){
            var r=Runner;Runner=null;players.Clear();
            if(r) {
                try{await r.Shutdown();}finally{if(r) Destroy(r.gameObject);}
            }
        }
        private void Update(){
            var r=Runner;
            if(Busy||!r||!r.IsRunning) return;
            var active=new HashSet<PlayerRef>(r.ActivePlayers);
            foreach(var p in active) {
                if(!r.IsServer&&!(r.GameMode==GameMode.Shared&&p==r.LocalPlayer)) continue;
                if(players.ContainsKey(p)) continue;
                if(r.TryGetPlayerObject(p,out var existing)){players[p]=existing;continue;}
                var obj=r.Spawn(playerPrefab,Vector3.zero,Quaternion.identity,p);
                if(obj){r.SetPlayerObject(p,obj);players[p]=obj;}
            }
            var departed=new List<PlayerRef>();
            foreach(var pair in players) if(!active.Contains(pair.Key)){
                if(pair.Value&&pair.Value.HasStateAuthority) r.Despawn(pair.Value);
                departed.Add(pair.Key);
            }
            foreach(var p in departed) players.Remove(p);
        }
        private void OnDestroy(){
            if(lifetime!=null){lifetime.Cancel();lifetime.Dispose();}
            var r=Runner;Runner=null;
            if(r) _=r.Shutdown();
        }
    }
}
