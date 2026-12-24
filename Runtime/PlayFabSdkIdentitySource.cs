using System;
using System.Reflection;
namespace PhotonVR.V3 {
    public static class PlayFabSdkIdentitySource {
        // Read only the existing official Unity SDK static client session, never developer keys.
        public static bool TryRead(string configuredTitle,out PlayFabSession session,out string status){
            session=null;status="PlayFab SDK not installed. Use PlayFabLogin or your game login callback.";
            Type settings=null;
            foreach(var assembly in AppDomain.CurrentDomain.GetAssemblies()){
                var type=assembly.GetType("PlayFab.PlayFabSettings",false);
                if(type==null)continue;
                if(settings!=null){status="Multiple PlayFab SDK settings types found.";return false;}
                settings=type;
            }
            if(settings==null)return false;
            return TryReadSettings(settings,configuredTitle,out session,out status);
        }
        internal static bool TryReadSettings(Type settings,string configuredTitle,out PlayFabSession session,out string status){
            session=null;
            try{
                const BindingFlags staticFlags=BindingFlags.Public|BindingFlags.Static;
                const BindingFlags instanceFlags=BindingFlags.Public|BindingFlags.Instance;
                string title=settings.GetProperty("TitleId",staticFlags)?.GetValue(null) as string;
                if(string.IsNullOrWhiteSpace(title)){status="PlayFab SDK Title ID is not set.";return false;}
                if(!string.IsNullOrWhiteSpace(configuredTitle)&&!string.Equals(title.Trim(),configuredTitle.Trim(),StringComparison.OrdinalIgnoreCase)){
                    status="PlayFab SDK Title ID does not match SessionController.";return false;
                }
                var context=settings.GetField("staticPlayer",staticFlags)?.GetValue(null);
                if(context==null){status="PlayFab SDK has no player authentication context.";return false;}
                var type=context.GetType();
                var logged=type.GetMethod("IsClientLoggedIn",instanceFlags,null,Type.EmptyTypes,null)?.Invoke(context,null);
                if(!(logged is bool authenticated)||!authenticated){status="Waiting for PlayFab SDK player login.";return false;}
                var player=type.GetField("PlayFabId",instanceFlags)?.GetValue(context) as string;
                var ticket=type.GetField("ClientSessionTicket",instanceFlags)?.GetValue(context) as string;
                if(string.IsNullOrWhiteSpace(player)||string.IsNullOrWhiteSpace(ticket)){status="PlayFab login has not returned a complete player session.";return false;}
                session=new PlayFabSession(title.Trim(),player,ticket);status="Existing PlayFab player session ready.";return true;
            }catch(Exception){status="Cannot read existing PlayFab SDK session. Use the explicit login callback.";return false;}
        }
    }
}
