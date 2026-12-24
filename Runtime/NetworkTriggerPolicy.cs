namespace PhotonVR.V3 {
    public enum NetworkTriggerMode { Toggle, Pulse, Once }
    public static class NetworkTriggerPolicy {
        public static bool CanActivate(NetworkTriggerMode mode,bool active,bool consumed,bool cooldownReady,bool senderValid,float distanceSquared,float maxDistance){
            if(!cooldownReady||!senderValid||float.IsNaN(distanceSquared)||float.IsInfinity(distanceSquared)||
               distanceSquared<0||float.IsNaN(maxDistance)||float.IsInfinity(maxDistance)||maxDistance<=0||maxDistance>8||distanceSquared>maxDistance*maxDistance)return false;
            switch(mode){
                case NetworkTriggerMode.Toggle:return true;
                case NetworkTriggerMode.Pulse:return !active;
                case NetworkTriggerMode.Once:return !consumed;
                default:return false;
            }
        }
        public static bool NextState(NetworkTriggerMode mode,bool active)=>mode==NetworkTriggerMode.Toggle?!active:true;
    }
}
