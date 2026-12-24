using System;

namespace PhotonVR.V3 {
    // Pure validation: no network operation happens until the request is valid.
    public static class RoomPolicy {
        public const int MaxNameLength = 64;
        public const int MaxCapacity = 255;
        public static string NormalizeCode(string input) {
            if (string.IsNullOrWhiteSpace(input)) throw new ArgumentException("Enter a room code.");
            string code = input.Trim().ToUpperInvariant();
            if (code.Length > MaxNameLength) throw new ArgumentException("Room code is too long.");
            foreach (char c in code)
                if (!(c >= 'A' && c <= 'Z') && !(c >= '0' && c <= '9') && c != '-' && c != '_')
                    throw new ArgumentException("Room codes use letters, digits, '-' or '_'.");
            return code;
        }

        // Raw named sessions are case-sensitive (e.g. a random session we are rejoining).
        public static string NormalizeSession(string input, bool hidden) {
            string name = string.IsNullOrWhiteSpace(input) ? null : input.Trim();
            if (hidden && name == null) throw new ArgumentException("Enter a hidden room name.");
            if (name != null) {
                if (name.Length > MaxNameLength) throw new ArgumentException("Room name is too long.");
                foreach (char c in name)
                    if (char.IsControl(c)) throw new ArgumentException("Room name contains invalid characters.");
            }
            return name;
        }

        public static int ValidatePlayerCount(int count) {
            if (count < 0 || count > MaxCapacity) throw new ArgumentOutOfRangeException(nameof(count),"Player count must be 0 (Fusion default) or 1-255.");
            return count;
        }

        // Fusion null means project default, not an unlimited room.
        public static int? ToFusionCapacity(int count) => ValidatePlayerCount(count) == 0 ? (int?)null : count;

        public static string NormalizeGuestProfile(string input) {
            string profile=string.IsNullOrWhiteSpace(input)?"default":input.Trim().ToLowerInvariant();
            if(profile.Length>24)throw new ArgumentException("Guest profile must be 1-24 characters.");
            foreach(char c in profile)if(!(c>='a'&&c<='z')&&!(c>='0'&&c<='9')&&c!='-'&&c!='_')
                throw new ArgumentException("Guest profile uses letters, digits, '-' or '_'.");
            return profile;
        }
        public static string NormalizeQueue(string input) {
            if(string.IsNullOrWhiteSpace(input))throw new ArgumentException("Enter a queue ID.");
            string id=input.Trim().ToLowerInvariant();
            if(id.Length>24)throw new ArgumentException("Queue IDs must be 1-24 characters.");
            foreach(char c in id)if(!(c>='a'&&c<='z')&&!(c>='0'&&c<='9')&&c!='-'&&c!='_')
                throw new ArgumentException("Queue IDs use letters, digits, '-' or '_'.");
            return id;
        }
        public static string QueueLobby(string id)=>"pv3-"+NormalizeQueue(id);
        public static bool CreateIfMissing(bool shared, bool? requested) => requested ?? shared;
        public static bool SameRegion(string previous, string configured) =>
            !string.IsNullOrWhiteSpace(previous) && !string.IsNullOrWhiteSpace(configured) &&
            string.Equals(previous.Trim(), configured.Trim(), StringComparison.OrdinalIgnoreCase);
    }
}
