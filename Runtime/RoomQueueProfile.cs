using UnityEngine;
namespace PhotonVR.V3 {
    [CreateAssetMenu(fileName="Room Queue",menuName="Photon VR V3/Room Queue")]
    public sealed class RoomQueueProfile:ScriptableObject {
        [SerializeField] private string queueId="casual";
        [SerializeField,Range(0,RoomPolicy.MaxCapacity)] private int capacity=PhotonVRVersion.DefaultRoomCapacity;
        [SerializeField] private bool createIfMissing=true;
        public string QueueId=>queueId;
        public int Capacity=>capacity;
        public bool CreateIfMissing=>createIfMissing;
        public string LobbyName=>RoomPolicy.QueueLobby(queueId);
    }
}
