// Shape of the official Unity SDK context, with fake player tickets only.
namespace PlayFab {
    public static class PlayFabSettings {
        public static string TitleId {get;set;}="fixture";
        public static readonly PlayFabAuthenticationContext staticPlayer=new();
    }
    public class PlayFabAuthenticationContext {
        public string ClientSessionTicket,PlayFabId;
        public bool IsClientLoggedIn()=>!string.IsNullOrEmpty(ClientSessionTicket);
    }
}
