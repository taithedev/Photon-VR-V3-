# Setup — Photon VR V3

## 1. Dependencies
- [Fusion SDK download](https://doc.photonengine.com/fusion/v2/getting-started/sdk-download). Import the .unitypackage via Assets > Import Package > Custom Package.
- Fusion 2.1: Tools > Fusion > Fusion Hub > Addons > Voice > Install; finish the Voice tab.
- Fusion 2.0: [Voice 2 Asset Store](https://assetstore.unity.com/packages/tools/audio/photon-voice-2-130518) and [official integration guide](https://doc.photonengine.com/voice/v2/getting-started/voice-for-fusion). Follow exclusions for PUN and Chat to avoid conflicting SDKs. Match Realtime versions.
- Install this Git URL via Package Manager: https://github.com/taithedev/Photon-VR-V3-.git

## 2. Recommended authentication
Create separate Fusion and Voice apps at https://dashboard.photonengine.com/ and a title at https://developer.playfab.com/.
Enable Photon in the PlayFab title's Add-ons tab. Register your Photon app IDs where supported in the integration; verify both app-specific token requests before deploying. The Microsoft quickstart is PUN-era; use the Fusion and Voice guides for current authentication.
For EACH Photon app: Manage > Authentication > Custom Server. Enter https://YOUR_TITLE_ID.playfabapi.com/photon/authenticate, save, disable anonymous clients, and do not configure authentication to fail open. No secret keys in Unity. In Fusion Realtime Settings enter both app IDs. The package requests distinct tokens for Fusion and Voice from the signed-in player's PlayFab session.
- [PlayFab add-on guide](https://learn.microsoft.com/en-us/xbox/playfab/live-service-management/service-gateway/add-ons/photon/quickstart)
- [Fusion authentication](https://doc.photonengine.com/fusion/v2/manual/connection-and-matchmaking/authentication/playfab)
- [Voice authentication](https://doc.photonengine.com/voice/v2/reference/playfab)
Authentication verifies identity; it does not by itself provide dedicated simulation servers, moderation or anti-cheat.

## 3. Generate the lobby
Add PhotonVR.V3.Runtime to Fusion's Assemblies To Weave, plus the Voice assembly specified by your SDK. Run Tools > Photon VR V3 > Create Starter Prefabs. Configure Title ID on SessionController. App IDs can be left blank on NetworkSession to read Fusion settings. Rebuild the Fusion prefab table and add the scene to Build Settings.
Add LocalVRRig to your XR rig and assign tracking anchors. Add HandTag (label FC or your own) to local hand/finger collider objects, with a collider and suitable rigidbody for triggers. Never mark remote hands as local. Assign the same accepted tag to lobby HandButtons. Legacy Unity tags are opt-in. The generated terminal uses a physical keyboard, with public, join CODE, leave, status, color R G B, mic ON/OFF, help, clear. Code rooms are hidden from public discovery, not password-protected. Friends need the same region and game version.
For editor/development builds only, enable development guest login in SessionController. For shipping, call SetIdentity with a PlayFabSession obtained from your platform authentication flow before connecting. Guest identifiers are not secure credentials for production.
Microphone starts disabled; let players opt in. Configure the generated Voice recorder and speaker following the official guide and test permission handling on your target headset.

## 4. Wardrobe
On the generated player prefab add entries to Wardrobe.Items. Give each a stable ID, slot, display name and visual child. Catalog order must match on all builds; limit 64. Add local-only preview copies to WardrobeStation in matching order. Buttons cycle and toggle items. The networked equipped mask supports one item per slot, multiple slots and late joiners. Never use the player root as a cosmetic visual. Paid items are locked in Shared/Host modes and require a verified dedicated-server entitlement grant. Backend inventory validation and dedicated hosting are not shipped. Free equip selections are session-only; no persistence or purchasing. PlayerAppearance tint targets are optional; set shader property _BaseColor or _Color as appropriate.

## 5. Release verification
This is source-only preview code, not a Unity-certified release. Test in clean Unity with exact SDK versions, confirm assembly references and weaver, verify public/private matchmaking, authentication rejection, physical keyboard triggers, local/remote hand isolation, wardrobe replication, late join, voice opt-in/mute, headset IL2CPP builds and network disconnects. No live backend credentials or Unity editor are included.
