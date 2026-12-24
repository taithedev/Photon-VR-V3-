using System;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;
namespace PhotonVR.V3 {
    // Optional Voice integration without a hard assembly dependency.
    // Supports SDKs exposing FusionVoiceClient.Client.AuthValues.
    public static class VoiceBridge {
        public static Component Find(GameObject root,string typeName) {
            foreach(var c in root.GetComponentsInChildren<Component>(true))
                if(c!=null && c.GetType().Name==typeName) return c;
            return null;
        }
        public static async Task ConfigureAsync(GameObject runner,PlayFabSession session,string voiceAppId,CancellationToken ct) {
            var voice=Find(runner,"FusionVoiceClient");
            if(!voice) throw new InvalidOperationException("Add FusionVoiceClient to the runner prefab.");
            var token=await session.GetPhotonTokenAsync(voiceAppId,ct);
            Set(voice,"UseFusionAuthValues",false);
            Set(voice,"UseFusionAppSettings",true);
            Set(voice,"UsePrimaryRecorder",false);
            var client=Get(voice,"Client");
            if(client==null) throw new InvalidOperationException("Voice client not initialized. Check SDK version and runner prefab.");
            var p=client.GetType().GetProperty("AuthValues");
            if(p==null||!p.CanWrite) throw new InvalidOperationException("Voice AuthValues API unavailable.");
            var auth=Activator.CreateInstance(p.PropertyType);
            Set(auth,"UserId",session.PlayerId);
            var enumType=MemberType(auth,"AuthType");
            Set(auth,"AuthType",Enum.Parse(enumType,"Custom"));
            var add=auth.GetType().GetMethod("AddAuthParameter",new[]{typeof(string),typeof(string)});
            if(add==null) throw new InvalidOperationException("Voice authentication API unavailable.");
            add.Invoke(auth,new object[]{"username",session.PlayerId});
            add.Invoke(auth,new object[]{"token",token});
            p.SetValue(client,auth);
        }
        public static void Disable(GameObject runner) {
            // Disable only the optional Voice connection; networking remains operational.
            var voice = Find(runner,"FusionVoiceClient") as Behaviour;
            if (voice) voice.enabled = false;
            var recorder = Find(runner,"Recorder");
            if (recorder) {
                try { Set(recorder,"TransmitEnabled",false); }
                catch (InvalidOperationException) { /* SDK missing this optional setting. */ }
            }
        }
        public static bool SetTransmit(GameObject player,bool enabled) {
            var recorder=Find(player,"Recorder"); if(!recorder) return false;
            try { Set(recorder,"TransmitEnabled",enabled); return true; }
            catch (Exception e) { Debug.LogWarning("Voice recorder unavailable: " + e.GetType().Name); return false; }
        }
        private static object Get(object o,string n) {
            var t=o.GetType(); var p=t.GetProperty(n); return p!=null?p.GetValue(o):t.GetField(n)?.GetValue(o);
        }
        private static Type MemberType(object o,string n) {
            var t=o.GetType(); return t.GetProperty(n)?.PropertyType??t.GetField(n)?.FieldType??
                throw new InvalidOperationException("Missing Voice member: "+n);
        }
        private static void Set(object o,string n,object value) {
            var t=o.GetType();var p=t.GetProperty(n);
            if(p!=null&&p.CanWrite){p.SetValue(o,value);return;}
            var f=t.GetField(n);if(f!=null){f.SetValue(o,value);return;}
            throw new InvalidOperationException("Missing Voice member: "+n);
        }
    }
}
