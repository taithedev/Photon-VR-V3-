using System;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Networking;
using Photon.Realtime;

namespace PhotonVR.V3 {
    // Client APIs only. Never place a PlayFab developer secret in Unity.
    public sealed class PlayFabSession {
        public string TitleId { get; }
        public string PlayerId { get; }
        private readonly string ticket;
        public PlayFabSession(string titleId, string playerId, string sessionTicket) {
            if (string.IsNullOrWhiteSpace(titleId) || !System.Text.RegularExpressions.Regex.IsMatch(titleId, "^[A-Za-z0-9]+$") ||
                string.IsNullOrWhiteSpace(playerId) || string.IsNullOrWhiteSpace(sessionTicket))
                throw new ArgumentException("A valid PlayFab title, player and session ticket are required.");
            TitleId=titleId; PlayerId=playerId; ticket=sessionTicket;
        }
        [Serializable] private class AndroidBody {public string TitleId,AndroidDeviceId;public bool CreateAccount;}
        [Serializable] private class AccountBody {public string TitleId,Username,Password;}
        [Serializable] private class RegisterBody {public string TitleId,Username,Password;public bool RequireBothUsernameAndEmail;}
        [Serializable] private class ErrorEnvelope {public string error;}
        [Serializable] private class LoginBody { public string TitleId, CustomId; public bool CreateAccount; }
        [Serializable] private class LoginData { public string PlayFabId, SessionTicket; }
        [Serializable] private class LoginEnvelope { public LoginData data; }
        [Serializable] private class TokenBody { public string PhotonApplicationId; }
        [Serializable] private class TokenData { public string PhotonCustomAuthenticationToken; }
        [Serializable] private class TokenEnvelope { public TokenData data; }
        public static async Task<PlayFabSession> LoginGuestAsync(string titleId, string customId, CancellationToken ct=default) {
            if (string.IsNullOrEmpty(titleId) || !System.Text.RegularExpressions.Regex.IsMatch(titleId,"^[A-Za-z0-9]+$") ||
                string.IsNullOrWhiteSpace(customId)) throw new ArgumentException("Title ID and custom ID required.");
            var json=await Post(titleId,"LoginWithCustomID",JsonUtility.ToJson(new LoginBody{TitleId=titleId,CustomId=customId,CreateAccount=true}),null,ct);
            var data=JsonUtility.FromJson<LoginEnvelope>(json)?.data;
            if(data==null) throw new InvalidOperationException("PlayFab returned no login data.");
            return new PlayFabSession(titleId,data.PlayFabId,data.SessionTicket);
        }
        private static void ValidateTitle(string titleId){
            if(string.IsNullOrEmpty(titleId)||!System.Text.RegularExpressions.Regex.IsMatch(titleId,"^[A-Za-z0-9]+$"))throw new ArgumentException("PlayFab Title ID required.");
        }
        private static PlayFabSession ParseLogin(string title,string json){
            var data=JsonUtility.FromJson<LoginEnvelope>(json)?.data;
            if(data==null)throw new InvalidOperationException("PlayFab returned no login data.");
            return new PlayFabSession(title,data.PlayFabId,data.SessionTicket);
        }
        public static async Task<PlayFabSession> LoginAndroidAsync(string titleId,string deviceId,bool createAccount,CancellationToken ct=default){
            ValidateTitle(titleId);if(string.IsNullOrWhiteSpace(deviceId)||deviceId==SystemInfo.unsupportedIdentifier||deviceId.Length>256)throw new ArgumentException("Android device ID unavailable.");
            var json=await Post(titleId,"LoginWithAndroidDeviceID",JsonUtility.ToJson(new AndroidBody{TitleId=titleId,AndroidDeviceId=deviceId,CreateAccount=createAccount}),null,ct);
            return ParseLogin(titleId,json);
        }
        public static async Task<PlayFabSession> LoginAccountAsync(string titleId,string username,string password,bool register,CancellationToken ct=default){
            ValidateTitle(titleId);
            if(string.IsNullOrWhiteSpace(username)||string.IsNullOrEmpty(password)||username.Length>64||password.Length>128)throw new ArgumentException("Enter a valid player username and password.");
            string body=register?JsonUtility.ToJson(new RegisterBody{TitleId=titleId,Username=username,Password=password,RequireBothUsernameAndEmail=false}):
                JsonUtility.ToJson(new AccountBody{TitleId=titleId,Username=username,Password=password});
            string json=await Post(titleId,register?"RegisterPlayFabUser":"LoginWithPlayFab",body,null,ct);
            return ParseLogin(titleId,json);
        }
        public async Task<string> GetPhotonTokenAsync(string appId,CancellationToken ct=default) {
            if(!Guid.TryParse(appId,out _)) throw new ArgumentException("Invalid Photon application ID.");
            var json=await Post(TitleId,"GetPhotonAuthenticationToken",JsonUtility.ToJson(new TokenBody{PhotonApplicationId=appId}),ticket,ct);
            var token=JsonUtility.FromJson<TokenEnvelope>(json)?.data?.PhotonCustomAuthenticationToken;
            if(string.IsNullOrEmpty(token)) throw new InvalidOperationException("PlayFab returned no Photon token.");
            return token;
        }
        public async Task<AuthenticationValues> FusionAuthAsync(string appId,CancellationToken ct=default) {
            var token=await GetPhotonTokenAsync(appId,ct);
            var auth=new AuthenticationValues{AuthType=CustomAuthenticationType.Custom,UserId=PlayerId};
            auth.AddAuthParameter("username",PlayerId); auth.AddAuthParameter("token",token);
            return auth;
        }
        private static async Task<string> Post(string title,string method,string json,string auth,CancellationToken ct) {
            ct.ThrowIfCancellationRequested();
            using(var req=new UnityWebRequest("https://"+title+".playfabapi.com/Client/"+method,"POST")) {
                req.uploadHandler=new UploadHandlerRaw(System.Text.Encoding.UTF8.GetBytes(json));
                req.downloadHandler=new DownloadHandlerBuffer();
                req.SetRequestHeader("Content-Type","application/json");
                if(auth!=null) req.SetRequestHeader("X-Authorization",auth);
                req.timeout=20;req.redirectLimit=0;
                var op=req.SendWebRequest();
                while(!op.isDone) {
                    if(ct.IsCancellationRequested){req.Abort();ct.ThrowIfCancellationRequested();}
                    await Task.Yield();
                }
                ct.ThrowIfCancellationRequested();
                if(req.result!=UnityWebRequest.Result.Success){
                    string error=null;
                    try{if(req.downloadedBytes<65536)error=JsonUtility.FromJson<ErrorEnvelope>(req.downloadHandler.text)?.error;}catch{}
                    throw new InvalidOperationException(PlayFabErrorPolicy.Safe(method,req.responseCode,error));
                }
                return req.downloadHandler.text;
            }
        }
    }
}
