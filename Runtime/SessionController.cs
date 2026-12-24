using System;
using System.Threading;
using System.Threading.Tasks;
using Fusion;
using Fusion.Photon.Realtime;
using UnityEngine;

namespace PhotonVR.V3 {
    [RequireComponent(typeof(NetworkSession))]
    public sealed class SessionController : MonoBehaviour {
        [SerializeField] private string titleId;
        [SerializeField] private RoomQueueProfile defaultQueue;
        [SerializeField] private bool allowDevelopmentGuest;
        [SerializeField] private bool adoptExistingSdkLogin=true;
        [SerializeField] private string developmentGuestProfile="default";
        private PlayFabSession identity;
        private NetworkSession session;
        private CancellationTokenSource operation;
        private Task connection;
        private bool busy, disconnecting, destroyed;
        private NetworkSession Session => session ? session : (session = GetComponent<NetworkSession>());
        public bool Busy => busy || disconnecting || (session && session.Busy);
        public bool SignedIn => identity != null;
        public string TitleId=>titleId?.Trim();
        public bool ExternalLoginPending {get;internal set;}
        public string AuthStatus{get;private set;}="Waiting for a player login.";
        private bool identityFromSdk;
        private float nextSdkCheck;
        public bool TryAdoptExistingSdkLogin(){
            if(destroyed||Busy||ExternalLoginPending||SignedIn||!adoptExistingSdkLogin)return SignedIn;
            return AdoptSdk();
        }
        private bool AdoptSdk(){
            if(!adoptExistingSdkLogin)return false;
            if(!PlayFabSdkIdentitySource.TryRead(TitleId,out var sdk,out var status)){AuthStatus=status;return false;}
            if(identityFromSdk&&identity!=null&&!string.Equals(identity.PlayerId,sdk.PlayerId,StringComparison.Ordinal)){
                AuthStatus="PlayFab account changed. Leave the room and sign in again.";return false;
            }
            if(identity==null)Session.ForgetLastRoom();
            identity=sdk;identityFromSdk=true;AuthStatus=status;SetState("Signed in");return true;
        }
        public void SetLoginStatus(string status){if(!SignedIn&&!Busy&&!destroyed){AuthStatus=status;SetState(status);}}
        public async Task ClearIdentityAsync(){
            await DisconnectAsync();identity=null;identityFromSdk=false;Session.ForgetLastRoom();
            AuthStatus="Signed out; waiting for player login.";SetState(AuthStatus);
        }
        private void Update(){
            if(destroyed||Busy||ExternalLoginPending||Time.unscaledTime<nextSdkCheck||!adoptExistingSdkLogin)return;
            nextSdkCheck=Time.unscaledTime+2;
            if(identityFromSdk){
                if(PlayFabSdkIdentitySource.TryRead(TitleId,out var sdk,out var status)&&string.Equals(identity?.PlayerId,sdk.PlayerId,StringComparison.Ordinal)){
                    identity=sdk;AuthStatus=status;return;
                }
                _=ClearIdentityAsync();return;
            }
            if(identity==null)TryAdoptExistingSdkLogin();
        }
        public bool DevelopmentLoginAllowed => allowDevelopmentGuest && Debug.isDebugBuild;
        public string DevelopmentGuestProfile => developmentGuestProfile;
        public void SetDevelopmentGuestProfile(string profile) {
            if(!DevelopmentLoginAllowed||SignedIn||Busy||Session.Connected)throw new InvalidOperationException("Set a guest profile before signing in (development only).");
            developmentGuestProfile=RoomPolicy.NormalizeGuestProfile(profile);
            SetState("Development guest profile selected");
        }
        public void SetRoomCapacity(int count) {
            if (Busy || destroyed) throw new InvalidOperationException("Wait for the current operation.");
            Session.SetCapacity(count);
        }
        public string State { get; private set; } = "Waiting for PlayFab player login";
        public event Action<string> StateChanged;

        private void Awake() { Session.Status += SetState; }
        private void SetState(string value) {
            if (destroyed) return;
            State = value;
            var callbacks = StateChanged;
            if (callbacks == null) return;
            foreach (Action<string> callback in callbacks.GetInvocationList()) {
                try { callback(value); } catch (Exception e) { Debug.LogWarning("Photon VR UI listener: " + e.GetType().Name); }
            }
        }

        public void SetIdentity(PlayFabSession value) {
            if (Busy || Session.Connected) throw new InvalidOperationException("Leave the session before changing identity.");
            if(value==null)throw new ArgumentNullException(nameof(value));
            if(!string.IsNullOrEmpty(TitleId)&&!string.Equals(TitleId,value.TitleId,StringComparison.OrdinalIgnoreCase))throw new InvalidOperationException("PlayFab login title does not match SessionController.");
            identity=value;identityFromSdk=false;AuthStatus="Player login received.";
            Session.ForgetLastRoom();
            SetState("Signed in");
        }

        private async Task<bool> EnsureIdentityAsync(CancellationToken ct) {
            if(identityFromSdk){
                if(!PlayFabSdkIdentitySource.TryRead(TitleId,out var sdk,out var status)||!string.Equals(identity?.PlayerId,sdk.PlayerId,StringComparison.Ordinal)){
                    identity=null;identityFromSdk=false;AuthStatus=status;SetState("PlayFab login changed or expired. Sign in again.");return false;
                }
                identity=sdk;return true;
            }
            if(identity!=null)return true;
            if(AdoptSdk())return true;
            if (!allowDevelopmentGuest || !Debug.isDebugBuild) {SetState("Waiting for PlayFabLogin or your game login. Title/App IDs alone do not sign players in."); return false;}
            SetState("Signing in");
            string profile=RoomPolicy.NormalizeGuestProfile(developmentGuestProfile);
            // Preserve earlier default guest identity while allowing separate test accounts.
            var key = "PhotonVRV3.Guest." + titleId + (profile=="default"?"":"."+profile);
            var id = PlayerPrefs.GetString(key,"");
            if (string.IsNullOrEmpty(id)) {
                id = Guid.NewGuid().ToString("N") + Guid.NewGuid().ToString("N");
                PlayerPrefs.SetString(key,id);
                PlayerPrefs.Save();
            }
            var signedIn = await PlayFabSession.LoginGuestAsync(titleId,id,ct);
            ct.ThrowIfCancellationRequested();
            identity = signedIn;identityFromSdk=false;AuthStatus="Development guest ready.";
            SetState("Signed in");
            return true;
        }

        public async Task<bool> DevelopmentLoginAsync() {
            if (Busy || destroyed || ExternalLoginPending) return false;
            if (!allowDevelopmentGuest || !Debug.isDebugBuild) return false;
            busy = true;
            var ctSource = new CancellationTokenSource();
            operation = ctSource;
            try { return await EnsureIdentityAsync(ctSource.Token); }
            catch (OperationCanceledException) { SetState("Sign-in canceled"); return false; }
            catch (Exception e) { SetState(e.Message); return false; }
            finally { busy = false; if (operation == ctSource) operation = null; ctSource.Dispose(); }
        }

        // Existing callers retain hidden-code join-or-create behavior.
        public Task ConnectAsync(string room, bool privateRoom) => BeginConnection(room, privateRoom, true, false);
        public Task JoinExistingCodeAsync(string code) => BeginConnection(code, true, false, false);
        public Task JoinPublicAsync() => BeginConnection(null, false, true, false);

        // Named public matchmaking pools, using Fusion custom lobbies. Join-only does not create.
        public Task JoinQueueAsync(string queue,int capacity=PhotonVRVersion.DefaultRoomCapacity,bool createIfMissing=true) {
            if(Busy||destroyed)return Task.CompletedTask;
            try{queue=RoomPolicy.NormalizeQueue(queue);RoomPolicy.ValidatePlayerCount(capacity);}
            catch(Exception e){SetState(e.Message);return Task.CompletedTask;}
            return BeginConnection(null,false,createIfMissing,false,queue,capacity);
        }
        public Task JoinDefaultQueueAsync()=>JoinQueueAsync(defaultQueue);
        public bool HasDefaultQueue=>defaultQueue;
        public Task JoinQueueAsync(RoomQueueProfile profile) {
            if(!profile){SetState("Select a room queue profile.");return Task.CompletedTask;}
            return JoinQueueAsync(profile.QueueId,profile.Capacity,profile.CreateIfMissing);
        }

        // Rejoin only; never create a new room with the old session's name.
        public Task RejoinLastAsync() {
            if (Busy || destroyed) return Task.CompletedTask;
            var last = Session.LastRoom;
            if (string.IsNullOrEmpty(last)) { SetState("No previous room to rejoin."); return Task.CompletedTask; }
            var app = PhotonAppSettings.Global;
            if (app == null || !RoomPolicy.SameRegion(Session.LastRegion, app.AppSettings.FixedRegion)) {
                SetState("Set Fusion Fixed Region to " + Session.LastRegion + " before rejoining.");
                return Task.CompletedTask;
            }
            return BeginConnection(last, Session.LastRoomHidden, false, true,Session.LastQueue);
        }

        private Task BeginConnection(string room, bool hidden, bool create, bool exact,string queue=null,int? capacity=null) {
            if (Busy || destroyed) return Task.CompletedTask;
            if(ExternalLoginPending){SetState("PlayFab login in progress; wait for player authentication.");return Task.CompletedTask;}
            string normalized;
            try {
                // Validate before leaving a perfectly good current room.
                normalized = hidden && !exact ? RoomPolicy.NormalizeCode(room) : RoomPolicy.NormalizeSession(room,hidden);
                Session.ValidateConfiguration();
            } catch (Exception e) { SetState(e.Message); return Task.CompletedTask; }

            if (Session.Connected && !string.IsNullOrEmpty(normalized) &&
                string.Equals(Session.RoomName, normalized, StringComparison.Ordinal)) {
                SetState("Already connected: " + normalized + " (" + Session.Region + ")");
                return Task.CompletedTask;
            }

            busy = true;
            var ctSource = new CancellationTokenSource();
            operation = ctSource;
            connection = ConnectCoreAsync(normalized,hidden,create,queue,capacity,ctSource);
            return connection;
        }

        private async Task ConnectCoreAsync(string room,bool hidden,bool create,string queue,int? capacity,CancellationTokenSource ctSource) {
            try {
                if (!await EnsureIdentityAsync(ctSource.Token)) return;
                ctSource.Token.ThrowIfCancellationRequested();
                if (Session.Runner) await Session.LeaveAsync();
                ctSource.Token.ThrowIfCancellationRequested();
                await Session.JoinAsync(identity,room,GameMode.Shared,hidden,create,ctSource.Token,queue,capacity);
                SetState(Session.CurrentStatus);
            } catch (OperationCanceledException) { SetState("Connection canceled or timed out."); }
            catch (Exception error) { SetState(error.Message); }
            finally { busy = false; if (operation == ctSource) operation = null; ctSource.Dispose(); }
        }

        public void CancelConnection() {
            if (operation != null) operation.Cancel();
            if (Session) Session.CancelJoin();
        }

        public async Task DisconnectAsync() {
            if (disconnecting || destroyed) return;
            disconnecting = true;
            try {
                CancelConnection();
                var prior = connection;
                if (prior != null && !prior.IsCompleted) await prior;
                if (Session) await Session.LeaveAsync();
                SetState("Disconnected");
            } catch (Exception e) { SetState(e.Message); }
            finally { disconnecting = false; }
        }

        private void OnDestroy() {
            destroyed = true;
            operation?.Cancel();
            if (session) session.Status -= SetState;
        }
    }
}
