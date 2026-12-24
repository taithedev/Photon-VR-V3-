using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Fusion;
using Fusion.Photon.Realtime;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace PhotonVR.V3 {
    public sealed class NetworkSession : MonoBehaviour {
        [SerializeField] private NetworkRunner runnerPrefab;
        [SerializeField] private NetworkObject playerPrefab;
        [SerializeField] private string fusionAppId, voiceAppId;
        [SerializeField] private bool enableVoice = false;
        [SerializeField] private bool persistAcrossScenes = true;
        [SerializeField] private bool autoCreateLocalRig = true;
        [SerializeField] private bool autoCreateDeveloperPanel = true;
        [SerializeField] private bool autoCreatePlayFabLogin = true;
        [SerializeField, Range(0,RoomPolicy.MaxCapacity)] private int maxPlayers = PhotonVRVersion.DefaultRoomCapacity;
        [SerializeField, Range(15,120)] private int connectTimeoutSeconds = 60;
        [SerializeField] private Transform spawnPoint;

        public NetworkRunner Runner { get; private set; }
        public bool Busy => joining || leaving;
        public bool Connected => Runner && Runner.IsRunning;
        public bool VoiceAvailable { get; private set; }
        public string RoomName => Connected ? Runner.SessionInfo.Name : "";
        public string Region => Connected ? Runner.SessionInfo.Region : "";
        public int PlayerCount => Connected ? Runner.SessionInfo.PlayerCount : 0;
        public int Capacity => Connected ? Runner.SessionInfo.MaxPlayers : maxPlayers;
        public int ConfiguredCapacity => maxPlayers;
        public bool VoiceEnabled => enableVoice;

        // Change only the next connection, never mutate an existing room.
        public void SetCapacity(int count) {
            if (Busy || Connected) throw new InvalidOperationException("Leave the room before changing capacity.");
            maxPlayers = RoomPolicy.ValidatePlayerCount(count);
        }
        public string QueueName => Connected ? activeQueue : null;
        private string activeQueue;
        public string LastQueue { get; private set; }
        public string LastRoom { get; private set; }
        public string LastRegion { get; private set; }
        public bool LastRoomHidden { get; private set; }
        public string CurrentStatus { get; private set; } = "Disconnected";
        public event Action<string> Status;

        private static NetworkSession persistent;
        private readonly Dictionary<PlayerRef,NetworkObject> players = new Dictionary<PlayerRef,NetworkObject>();
        private readonly HashSet<PlayerRef> activePlayers = new HashSet<PlayerRef>();
        private readonly List<PlayerRef> departed = new List<PlayerRef>();
        private CancellationTokenSource lifetime, joinCancellation;
        private Task pendingJoin;
        private bool joining, leaving, wasConnected, destroyed, reportedSpawnError;
        private float nextSpawnRetry;

        private void Awake() {
            lifetime = new CancellationTokenSource();
            if (persistAcrossScenes && transform.parent == null) {
                if (persistent && persistent != this) { Destroy(gameObject); return; }
                persistent = this;
                DontDestroyOnLoad(gameObject);
            }
            if(autoCreateLocalRig&&FindObjectsOfType<LocalVRRig>().Length==0){
                var link=gameObject.AddComponent<LocalVRRig>();link.MarkManagerFallback();
            }
            if(autoCreatePlayFabLogin&&GetComponent<SessionController>()&&!GetComponent<PlayFabLogin>())gameObject.AddComponent<PlayFabLogin>();
            if(Debug.isDebugBuild&&autoCreateDeveloperPanel&&GetComponent<SessionController>()&&!GetComponent<RuntimeDeveloperPanel>())gameObject.AddComponent<RuntimeDeveloperPanel>();
        }

        private void Report(string message) {
            CurrentStatus = message;
            // A faulty UI listener must not abort the connection lifecycle.
            var handlers = Status;
            if (handlers == null) return;
            foreach (Action<string> handler in handlers.GetInvocationList()) {
                try { handler(message); }
                catch (Exception e) { Debug.LogWarning("Photon VR status listener failed: " + e.GetType().Name); }
            }
        }

        public void ValidateConfiguration() {
            if (!runnerPrefab || !playerPrefab)
                throw new InvalidOperationException("Assign runner and network player prefabs in NetworkSession.");
            if(playerPrefab.gameObject.scene.IsValid())throw new InvalidOperationException("Player Prefab must be a Project prefab asset, not the local scene Gorilla rig.");
            if(runnerPrefab.gameObject.scene.IsValid())throw new InvalidOperationException("Runner Prefab must be a Project prefab asset.");
            RoomPolicy.ValidatePlayerCount(maxPlayers);
            var index = SceneManager.GetActiveScene().buildIndex;
            if (index < 0) throw new InvalidOperationException("Add the active scene to Build Settings.");
            var global = PhotonAppSettings.Global;
            if (global == null) throw new InvalidOperationException("Configure Fusion Realtime Settings.");
            var settings = global.AppSettings;
            var actualFusion = string.IsNullOrWhiteSpace(fusionAppId) ? settings.AppIdFusion : fusionAppId.Trim();
            if (!Guid.TryParse(actualFusion, out _))
                throw new InvalidOperationException("Set a valid Fusion App ID in Fusion Realtime Settings.");
            if (!string.Equals(actualFusion, settings.AppIdFusion, StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("Fusion App ID must match Fusion Realtime Settings.");
        }

        public Task JoinAsync(PlayFabSession identity, string room, GameMode mode = GameMode.Shared,
                              bool privateRoom = false, bool? createIfMissing = null,
                              CancellationToken cancellationToken = default, string queue = null, int? capacityOverride = null) {
            if (destroyed || lifetime == null) throw new InvalidOperationException("Network session is unavailable.");
            if (Busy || Connected) throw new InvalidOperationException("Leave the current session first.");
            if (identity == null) throw new ArgumentNullException(nameof(identity));
            if (mode != GameMode.Shared && mode != GameMode.Host && mode != GameMode.Client)
                throw new ArgumentException("Use Shared, Host or Client mode.");
            string name = RoomPolicy.NormalizeSession(room, privateRoom);
            string queueId=queue==null?null:RoomPolicy.NormalizeQueue(queue);
            if(queueId!=null&&privateRoom)throw new ArgumentException("Queues are public matchmaking pools.");
            int? requestedCapacity=RoomPolicy.ToFusionCapacity(capacityOverride??maxPlayers);
            ValidateConfiguration();
            bool create = RoomPolicy.CreateIfMissing(mode == GameMode.Shared, createIfMissing);
            if (mode == GameMode.Host) {
                if (createIfMissing == false) throw new ArgumentException("Host mode cannot be join-only.");
                create = true;
            }
            joining = true;
            joinCancellation = CancellationTokenSource.CreateLinkedTokenSource(lifetime.Token, cancellationToken);
            joinCancellation.CancelAfter(TimeSpan.FromSeconds(Mathf.Clamp(connectTimeoutSeconds, 15, 120)));
            pendingJoin = JoinCoreAsync(identity, name, mode, privateRoom, create, queueId, requestedCapacity, joinCancellation);
            return pendingJoin;
        }

        private async Task JoinCoreAsync(PlayFabSession identity, string name, GameMode mode,
                                         bool hidden, bool create, string queueId, int? requestedCapacity, CancellationTokenSource operation) {
            var ct = operation.Token;
            try {
                // A runner is single-use. Dispose any stopped runner before creating a new peer.
                await StopRunnerAsync();
                ct.ThrowIfCancellationRequested();
                var settings = PhotonAppSettings.Global.AppSettings;
                var actualFusion = string.IsNullOrWhiteSpace(fusionAppId) ? settings.AppIdFusion : fusionAppId.Trim();
                var actualVoice = string.IsNullOrWhiteSpace(voiceAppId) ? settings.AppIdVoice : voiceAppId.Trim();
                Report("Authenticating");
                var auth = await identity.FusionAuthAsync(actualFusion, ct);
                ct.ThrowIfCancellationRequested();

                var runner = Instantiate(runnerPrefab);
                Runner = runner;
                if (runner.transform.parent == null) DontDestroyOnLoad(runner.gameObject);
                runner.ProvideInput = true;
                var manager = runner.GetComponent<NetworkSceneManagerDefault>();
                if (!manager) manager = runner.gameObject.AddComponent<NetworkSceneManagerDefault>();

                if (enableVoice) {
                    try {
                        if (!Guid.TryParse(actualVoice, out _) || !string.Equals(actualVoice, settings.AppIdVoice, StringComparison.OrdinalIgnoreCase))
                            throw new InvalidOperationException("Voice App ID is missing or mismatched.");
                        await VoiceBridge.ConfigureAsync(runner.gameObject, identity, actualVoice, ct);
                        VoiceAvailable = true;
                    } catch (OperationCanceledException) { throw; }
                    catch (Exception e) {
                        // Rooms must work without the optional Voice addon. Do not fall back to anonymous voice.
                        VoiceBridge.Disable(runner.gameObject);
                        Debug.LogWarning("Photon VR Voice disabled for this session: " + e.GetType().Name);
                    }
                } else VoiceBridge.Disable(runner.gameObject);

                ct.ThrowIfCancellationRequested();
                ValidateConfiguration();
                var scene = new NetworkSceneInfo();
                scene.AddSceneRef(SceneRef.FromIndex(SceneManager.GetActiveScene().buildIndex),LoadSceneMode.Single);
                Report(queueId==null?"Connecting":"Matchmaking: "+queueId);
                var result = await runner.StartGame(new StartGameArgs {
                    GameMode = mode, SessionName = name, PlayerCount = requestedCapacity,
                    CustomLobbyName = queueId==null?null:RoomPolicy.QueueLobby(queueId),
                    IsVisible = !hidden, IsOpen = true, EnableClientSessionCreation = create,
                    Scene = scene, SceneManager = manager, AuthValues = auth, StartGameCancellationToken = ct
                });
                ct.ThrowIfCancellationRequested();
                if (!result.Ok || !runner || !runner.IsRunning)
                    throw new InvalidOperationException("Fusion connection failed: " + result.ShutdownReason);
                wasConnected = true;
                activeQueue=queueId;LastQueue=queueId;
                LastRoom = runner.SessionInfo.Name;
                LastRegion = runner.SessionInfo.Region;
                LastRoomHidden = !runner.SessionInfo.IsVisible;
                Report("Connected: " + LastRoom + " (" + LastRegion + ")");
            } catch (OperationCanceledException) {
                await StopRunnerAsync();
                Report("Connection canceled or timed out.");
                throw;
            } catch {
                await StopRunnerAsync();
                Report("Connection failed. Check App ID, region and SDK settings.");
                throw;
            } finally {
                joining = false;
                if (joinCancellation == operation) joinCancellation = null;
                operation.Dispose();
            }
        }

        public void CancelJoin() {
            if (joining && joinCancellation != null) joinCancellation.Cancel();
        }

        public async Task LeaveAsync() {
            if (leaving) return;
            leaving = true;
            try {
                CancelJoin();
                var prior = pendingJoin;
                if (prior != null && !prior.IsCompleted) {
                    try { await prior; } catch (OperationCanceledException) { }
                    catch (Exception) { /* Join reports its own failure; still clean up. */ }
                }
                await StopRunnerAsync();
                Report("Disconnected");
            } finally { leaving = false; }
        }

        public void ForgetLastRoom() {
            LastRoom = null;
            LastQueue=null;
            LastRegion = null;
            LastRoomHidden = false;
        }

        private async Task StopRunnerAsync() {
            var runner = Runner;
            Runner = null;
            activeQueue=null;
            wasConnected = false;
            VoiceAvailable = false;
            players.Clear();
            activePlayers.Clear();
            departed.Clear();
            reportedSpawnError = false;
            nextSpawnRetry = 0;
            if (runner) {
                try {
                    if (!runner.IsShutdown) await runner.Shutdown();
                } catch (Exception e) {
                    Debug.LogWarning("Photon VR runner shutdown: " + e.GetType().Name);
                } finally { if (runner) Destroy(runner.gameObject); }
            }
        }

        private async Task RecoverStoppedRunner() {
            if (Busy) return;
            leaving = true;
            try {
                await StopRunnerAsync();
                Report("Disconnected unexpectedly. Use REJOIN or choose a room.");
            } finally { leaving = false; }
        }

        private void Update() {
            var runner = Runner;
            if (Busy) return;
            if (wasConnected && (!runner || runner.IsShutdown || (!runner.IsRunning && !runner.IsStarting))) {
                _ = RecoverStoppedRunner();
                return;
            }
            if (!runner || !runner.IsRunning || !runner.CanSpawn) return;

            activePlayers.Clear();
            foreach (var p in runner.ActivePlayers) activePlayers.Add(p);
            departed.Clear();
            foreach (var pair in players) if (!activePlayers.Contains(pair.Key) || !pair.Value) {
                if (pair.Value && pair.Value.HasStateAuthority && !activePlayers.Contains(pair.Key))
                    runner.Despawn(pair.Value);
                departed.Add(pair.Key);
            }
            foreach (var p in departed) players.Remove(p);

            if (Time.unscaledTime < nextSpawnRetry) return;
            foreach (var p in activePlayers) {
                if (!runner.IsServer && !(runner.GameMode == GameMode.Shared && p == runner.LocalPlayer)) continue;
                if (players.ContainsKey(p)) continue;
                if (runner.TryGetPlayerObject(p,out var existing) && existing) { players[p] = existing; continue; }
                NetworkObject obj=null;
                try {
                    bool shared=runner.GameMode==GameMode.Shared;
                    var spawnStatus=runner.TrySpawn(playerPrefab,out obj,spawnPoint?spawnPoint.position:Vector3.zero,
                        spawnPoint?spawnPoint.rotation:Quaternion.identity,shared?(PlayerRef?)null:p,null,
                        shared?NetworkSpawnFlags.SharedModeStateAuthLocalPlayer:default);
                    if(spawnStatus==NetworkSpawnStatus.Queued){
                        // Do not queue duplicate player objects. Require a synchronous, registered player prefab.
                        nextSpawnRetry=float.PositiveInfinity;
                        Report("Player prefab queued. Use a regular registered prefab; leave and rejoin after fixing the prefab table.");
                        break;
                    }
                    if(spawnStatus!=NetworkSpawnStatus.Spawned||!obj)
                        throw new InvalidOperationException("Fusion spawn: "+spawnStatus);
                    runner.SetPlayerObject(p,obj);
                    players[p]=obj;
                    reportedSpawnError=false;
                    Report("Connected: "+RoomName+" ("+Region+")");
                } catch (Exception e) {
                    if(obj){
                        try{if(obj.HasStateAuthority)runner.Despawn(obj);else nextSpawnRetry=float.PositiveInfinity;}
                        catch{nextSpawnRetry=float.PositiveInfinity;}
                    }
                    if(!float.IsPositiveInfinity(nextSpawnRetry))nextSpawnRetry=Time.unscaledTime+2f;
                    if(!reportedSpawnError){
                        reportedSpawnError=true;
                        string reason=e.Message;
                        if(reason==null||reason.Length>160)reason=e.GetType().Name;
                        Report("Player spawn failed: "+reason+". Assign a registered NetworkObject avatar prefab; rebuild Fusion prefab table.");
                        Debug.LogWarning("Photon VR spawn failed: "+reason);
                    }
                    break;
                }
            }
        }

        private void OnDestroy() {
            destroyed = true;
            if (persistent == this) persistent = null;
            if (lifetime != null) { lifetime.Cancel(); lifetime.Dispose(); lifetime = null; }
            _ = StopRunnerAsync();
        }
    }
}
