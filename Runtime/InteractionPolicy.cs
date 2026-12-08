namespace PhotonVR.V3 {
    public enum InteractionMode { OwnerOnly, SharedInteraction, ServerControlled }
    public static class InteractionPolicy {
        public static bool Allows(InteractionMode mode,bool owner,bool trustedServer) {
            switch(mode) {
                case InteractionMode.OwnerOnly:return owner;
                case InteractionMode.SharedInteraction:return true;
                case InteractionMode.ServerControlled:return trustedServer;
                default:return false;
            }
        }
    }
}
