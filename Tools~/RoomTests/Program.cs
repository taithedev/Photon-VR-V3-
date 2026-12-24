using System.Reflection;
using Fusion;
using Fusion.Photon.Realtime;
using PhotonVR.V3;
using UnityEngine;

int passed=0;
void Require(bool value,string label){if(!value)throw new Exception(label);passed++;Console.WriteLine("PASS: "+label);}
void Throws<T>(Action action,string label) where T:Exception{try{action();throw new Exception("expected failure: "+label);}catch(T){Require(true,label);}}
void Field(object o,string name,object v)=>o.GetType().GetField(name,BindingFlags.NonPublic|BindingFlags.Instance)!.SetValue(o,v);
void Invoke(object o,string name)=>o.GetType().GetMethod(name,BindingFlags.NonPublic|BindingFlags.Instance)!.Invoke(o,null);
NetworkSession Create(){
    var go=new GameObject();
    var s=go.AddComponent<NetworkSession>();
    Field(s,"runnerPrefab",new GameObject().AddComponent<NetworkRunner>());
    Field(s,"playerPrefab",new GameObject().AddComponent<NetworkObject>());
    Field(s,"persistAcrossScenes",false);
    Invoke(s,"Awake");return s;
}
Require(RoomPolicy.NormalizeCode("  Ab12_ ")=="AB12_","code normalization");
Throws<ArgumentException>(()=>RoomPolicy.NormalizeCode(""),"empty code rejected");
Throws<ArgumentException>(()=>RoomPolicy.NormalizeCode("room with spaces"),"invalid code rejected");
Require(RoomPolicy.NormalizeSession(" Room-Case ",false)=="Room-Case","raw session names retain case");
Require(RoomPolicy.NormalizeSession(null,false)==null,"null name selects random matchmaking");
Throws<ArgumentException>(()=>RoomPolicy.NormalizeSession(null,true),"hidden room cannot be unnamed");
Throws<ArgumentOutOfRangeException>(()=>RoomPolicy.ValidatePlayerCount(65),"invalid player count rejected");
Require(RoomPolicy.CreateIfMissing(true,null)&&!RoomPolicy.CreateIfMissing(false,null)&&!RoomPolicy.CreateIfMissing(true,false),"explicit client/shared policy");
var s=Create();
await s.JoinAsync(new PlayFabSession(),null);
Require(s.Connected&&NetworkRunner.LastArgs.SessionName==null&&NetworkRunner.LastArgs.EnableClientSessionCreation==true&&NetworkRunner.LastArgs.IsVisible==true,"public random join or create");
Require(!s.VoiceAvailable,"voice is not required for rooms");
Invoke(s,"Update");Invoke(s,"Update");
Require(NetworkRunner.SpawnCalls==1,"shared mode spawns only the local avatar once");
await s.LeaveAsync();Require(s.Runner==null&&!s.Busy&&!s.Connected,"leave clears single-use runner");
await s.JoinAsync(new PlayFabSession(),"AB12",GameMode.Shared,true,true);
Require(NetworkRunner.LastArgs.SessionName=="AB12"&&NetworkRunner.LastArgs.IsVisible==false&&NetworkRunner.LastArgs.EnableClientSessionCreation==true,"hidden code join/create");
await s.LeaveAsync();
await s.JoinAsync(new PlayFabSession(),"EXISTING",GameMode.Shared,true,false);
Require(NetworkRunner.LastArgs.EnableClientSessionCreation==false,"join-only never creates a phantom room");
var stopped=s.Runner;stopped.IsRunning=false;stopped.IsShutdown=true;
Invoke(s,"Update");
Require(s.Runner==null&&s.LastRoom=="EXISTING"&&!s.Busy,"unexpected shutdown clears runner and retains rejoin information");
NetworkRunner.StartHook=_=>Task.FromResult(new StartGameResult{Ok=false,ShutdownReason=ShutdownReason.GameNotFound});
try{await s.JoinAsync(new PlayFabSession(),"MISSING");throw new Exception("expected start failure");}catch(InvalidOperationException){}
Require(s.Runner==null&&!s.Busy,"failed join cleans up");
NetworkRunner.StartHook=async a=>{await Task.Delay(Timeout.Infinite,a.StartGameCancellationToken);return new StartGameResult{Ok=true};};
var join=s.JoinAsync(new PlayFabSession(),"CANCEL");
await s.LeaveAsync();
try{await join;throw new Exception("expected cancellation");}catch(OperationCanceledException){}
Require(s.Runner==null&&!s.Busy,"leave cancels pending connect before disposing");
NetworkRunner.StartHook=null;
await s.JoinAsync(new PlayFabSession(),"RETRY");
Require(s.Connected,"fresh runner can join after cancellation");
await s.LeaveAsync();
var controller=s.gameObject.AddComponent<SessionController>();Invoke(controller,"Awake");
controller.SetIdentity(new PlayFabSession());
await controller.ConnectAsync("abc42",true);
Require(s.RoomName=="ABC42","controller normalizes named code");
int shutdowns=NetworkRunner.ShutdownCalls;
await controller.ConnectAsync("bad code",true);
Require(s.Connected&&NetworkRunner.ShutdownCalls==shutdowns,"invalid code does not tear down current room");
await controller.ConnectAsync(" ABC42 ",true);
Require(s.Connected&&NetworkRunner.ShutdownCalls==shutdowns,"same-room request is idempotent");
await controller.DisconnectAsync();
await controller.RejoinLastAsync();
Require(s.Connected&&NetworkRunner.LastArgs.SessionName=="ABC42"&&NetworkRunner.LastArgs.EnableClientSessionCreation==false,"rejoin uses exact prior room and never creates");
await controller.DisconnectAsync();
PhotonAppSettings.Global.AppSettings.FixedRegion="eu";
await controller.RejoinLastAsync();
Require(!s.Connected&&controller.State.Contains("Fixed Region"),"rejoin refuses a different region");
PhotonAppSettings.Global.AppSettings.FixedRegion="us";
await controller.JoinExistingCodeAsync("XYZ");
Require(s.Connected&&NetworkRunner.LastArgs.EnableClientSessionCreation==false,"controller FIND is join-only");
await controller.DisconnectAsync();
Field(s,"enableVoice",true);
await controller.ConnectAsync("VOICEOFF",true);
Require(s.Connected&&!s.VoiceAvailable,"missing optional Voice component cannot block rooms or enable anonymous voice");
await controller.DisconnectAsync();
Console.WriteLine("ALL " + passed + " offline room/runner checks passed.");
