using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;

namespace PhotonVR.V3 {
    // Shared model for Unity IMGUI and optional Dear ImGui. No privileged server actions.
    public sealed class DeveloperTools : IDisposable {
        public readonly NetworkSession Session;
        public readonly SessionController Controller;
        private readonly Queue<string> events = new Queue<string>();
        private bool disposed;
        public string Result { get; private set; } = "Ready";
        public DeveloperTools(NetworkSession session, SessionController controller) {
            Session = session ? session : throw new ArgumentNullException(nameof(session));
            Controller = controller ? controller : throw new ArgumentNullException(nameof(controller));
            if (session.gameObject != controller.gameObject) throw new ArgumentException("Select a matching controller and session.");
            Controller.StateChanged += OnState;
            OnState(Controller.State);
        }
        public bool Available => !disposed && Debug.isDebugBuild && Session && Controller;
        public bool CanConnect => Available && !Controller.Busy;
        public bool CanConfigure => CanConnect && !Session.Connected;
        public string[] Events => events.ToArray();
        private void OnState(string state) {
            if (disposed) return;
            if (events.Count >= 64) events.Dequeue();
            events.Enqueue(state ?? "");
        }
        public void ClearEvents() { if (Available) events.Clear(); }
        public void Validate() {
            if (!Available) return;
            try { Session.ValidateConfiguration(); Result = "Basic config passed. SDK weaving and online authentication still require testing."; }
            catch (Exception e) { Result = e.Message; }
        }
        public bool SetCapacity(int count) {
            if (!CanConfigure) { Result = "Disconnect before changing capacity."; return false; }
            try { Controller.SetRoomCapacity(count); Result = count == 0 ? "Using Fusion project default." : "Next room capacity: " + count; return true; }
            catch (Exception e) { Result = e.Message; return false; }
        }
        public Task QueueRoom(string queue,int capacity,bool create) => CanConnect?Controller.JoinQueueAsync(queue,capacity,create):Task.CompletedTask;
        public Task PublicRoom() => CanConnect ? Controller.JoinPublicAsync() : Task.CompletedTask;
        public Task CodeRoom(string code, bool joinOnly) => CanConnect ? (joinOnly ? Controller.JoinExistingCodeAsync(code) : Controller.ConnectAsync(code,true)) : Task.CompletedTask;
        public Task Rejoin() => CanConnect ? Controller.RejoinLastAsync() : Task.CompletedTask;
        public Task SignIn() => CanConnect && !Controller.SignedIn && Controller.DevelopmentLoginAllowed ? Controller.DevelopmentLoginAsync() : Task.CompletedTask;
        public void Cancel() { if (Available) Controller.CancelConnection(); }
        public Task Leave() => Available ? Controller.DisconnectAsync() : Task.CompletedTask;
        public void Dispose() {
            if (disposed) return;
            disposed = true;
            if (Controller) Controller.StateChanged -= OnState;
        }
    }
}
