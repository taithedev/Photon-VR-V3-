## 0.6.0 preview — Automatic updates & 10-player rooms
- Editor checks official GitHub releases on startup and every four editor hours, with manual check, Stable/Preview channel, update status, and independently configurable checks/downloads/automatic Git installs.
- Validates version ordering, published tag and exact commit, package metadata, and direct official Git source; pins the verified commit with Unity Package Manager when the editor is idle and scenes are saved.
- Assets imports stage checksum-verified .unitypackage downloads for explicit Unity import review; local or forked package sources are never silently overwritten.
- New sessions, room queue assets, project defaults and generated demo all use 10 players; existing serialized scenes are not overwritten.
- 107 offline room/rig/queue/trigger/updater checks against SDK and editor/HTTP/UPM test doubles. Actual Unity Editor update/install, real Photon multiplayer, headset and native rendering remain unverified.
