# Setup — Photon VR V3

## 1. Dependencies
- [Fusion SDK download](https://doc.photonengine.com/fusion/v2/getting-started/sdk-download). Import the .unitypackage via Assets > Import Package > Custom Package.
- Fusion 2.1: Tools > Fusion > Fusion Hub > Addons > Voice > Install; finish the Voice tab.
- Use Fusion 2.1.x with Realtime 5 and the matching Voice add-on. Do not install the legacy Realtime 4/PUN Voice package. Unity 2022.3.45f1 or a supported newer Unity version is recommended.
- Install this Git URL via Package Manager: https://github.com/taithedev/Photon-VR-V3-.git

## Repairing duplicate Photon assemblies / CS0246

This release targets Fusion **2.1.x** with **Realtime 5** and the matching Voice add-on. Fusion 2.0 is not supported by this release.

If Unity reports both PhotonRealtime.asmdef and Photon.Realtime.asmdef in Assets/Photon/PhotonRealtime/Code, the project contains mixed Realtime generations. The SDK assembly was renamed from PhotonRealtime to Photon.Realtime in Realtime 5. Do not just rename an asmdef, as the sources and other dependencies may also be mixed.

1. Back up your entire project, including Assets/Photon, Fusion NetworkProjectConfig and PhotonAppSettings. If upgrading from Fusion 2.0, follow the official migration instructions (upgrade to latest 2.0.x first).
2. Remove the existing Photon SDK installation (Assets/Photon if it contains only Photon SDK files; preserve any custom assets and settings). Remove any separately installed conflicting Photon SDK packages from Package Manager. Do not remove unrelated project code.
3. Import a clean Fusion 2.1.x SDK. Install matching Voice via Tools > Fusion > Fusion Hub > Addons > Voice. Do not import the older standalone Voice/PUN package on top of this stack.
4. Restore supported settings, verify App IDs, and ensure only one Realtime SDK / asmdef remains. Allow Unity to compile.
5. Update Photon VR V3. Use one installation method only. If you previously extracted this repository directly into Assets/Runtime, locate the old V3 scripts and asmdefs; replace them in place preserving .meta files, or move the package with Unity/its metadata before installing. Do not leave duplicate copies. Back up scenes/prefabs first.

The V3 runtime now imports Photon.Realtime.AuthenticationValues and explicitly references the Photon.Realtime assembly. PhotonAppSettings remains in Fusion.Photon.Realtime. The patch cannot automatically repair a broken third-party SDK installation. Photon VR V3 does not ship any Fusion/Realtime/Voice SDK binaries.

Official references: [Fusion SDK downloads and upgrade](https://doc.photonengine.com/fusion/v2/getting-started/sdk-download), [Voice integration](https://doc.photonengine.com/voice/v2/getting-started/voice-for-fusion), [Realtime 5 migration](https://doc.photonengine.com/realtime/v5/getting-started/migration-v4-to-v5).

## 2. Recommended authentication
Create separate Fusion and Voice apps at https://dashboard.photonengine.com/ and a title at https://developer.playfab.com/.
Enable Photon in the PlayFab title's Add-ons tab. Register your Photon app IDs where supported in the integration; verify both app-specific token requests before deploying. The Microsoft quickstart is PUN-era; use the Fusion and Voice guides for current authentication.
For EACH Photon app: Manage > Authentication > Custom Server. Enter https://YOUR_TITLE_ID.playfabapi.com/photon/authenticate, save, disable anonymous clients, and do not configure authentication to fail open. No secret keys in Unity. In Fusion Realtime Settings enter both app IDs. The package requests distinct tokens for Fusion and Voice from the signed-in player's PlayFab session.
- [PlayFab add-on guide](https://learn.microsoft.com/en-us/xbox/playfab/live-service-management/service-gateway/add-ons/photon/quickstart)
- [Fusion authentication](https://doc.photonengine.com/fusion/v2/manual/connection-and-matchmaking/authentication/playfab)
- [Voice authentication](https://doc.photonengine.com/voice/v2/reference/playfab)
Authentication verifies identity; it does not by itself provide dedicated simulation servers, moderation or anti-cheat.

## 3. Generate the lobby
Add PhotonVR.V3.Runtime to Fusion's Assemblies To Weave, plus the Voice assembly specified by your SDK. Run Tools > Photon VR V3 > Create Starter Prefabs. Configure Title ID on SessionController. App IDs can be left blank on NetworkSession to read Fusion settings. Rebuild the Fusion prefab table and add the scene to Build Settings. Run Tools > Photon VR V3 > Validate Scene Setup; this checks basic prefab, Fusion App ID and scene configuration before connection.
Add LocalVRRig to your XR rig and assign tracking anchors. Add HandTag (label FC or your own) to local hand/finger collider objects, with a collider and suitable rigidbody for triggers. Never mark remote hands as local. Assign the same accepted tag to lobby HandButtons. Legacy Unity tags are opt-in. The generated terminal uses a physical keyboard, with public, join CODE, leave, status, color R G B, mic ON/OFF, help, clear. Code rooms are hidden from public discovery, not password-protected. Use JOIN CODE to create or join, FIND CODE to join only, ROOM to display room/region/players, CANCEL to stop a pending connection, and REJOIN to join the previous session without creating it. Friends must have the same App ID, compatible game versions and identical Fixed Region in Fusion Realtime Settings. REJOIN refuses a different or unset region; configure the exact displayed region. It does not promise recovery of prior state or host migration.
For editor/development builds only, enable development guest login in SessionController. For shipping, call SetIdentity with a PlayFabSession obtained from your platform authentication flow before connecting. Guest identifiers are not secure credentials for production.
Voice is disabled by default. Enable Voice on NetworkSession only if the matching addon and separate Voice App ID are configured. Failed optional Voice authentication disables the Voice client for that session; it does not fall back to anonymous Voice or prevent rooms. Microphone starts disabled; let players opt in. Configure the generated Voice recorder and speaker following the official guide and test permission handling on your target headset.

## 4. Wardrobe
On the generated player prefab add entries to Wardrobe.Items. Give each a stable ID, slot, display name and visual child. Catalog order must match on all builds; limit 64. Add local-only preview copies to WardrobeStation in matching order. Buttons cycle and toggle items. The networked equipped mask supports one item per slot, multiple slots and late joiners. Never use the player root as a cosmetic visual. Paid items are locked in Shared/Host modes and require a verified dedicated-server entitlement grant. Backend inventory validation and dedicated hosting are not shipped. Free equip selections are session-only; no persistence or purchasing. PlayerAppearance tint targets are optional; set shader property _BaseColor or _Color as appropriate.

## 5. Release verification
This is source-only preview code, not a Unity-certified release. Test in clean Unity with exact SDK versions, confirm assembly references and weaver, verify public/private matchmaking, authentication rejection, physical keyboard triggers, local/remote hand isolation, wardrobe replication, late join, voice opt-in/mute, headset IL2CPP builds and network disconnects. No live backend credentials or Unity editor are included.

## Room regression checks

The standalone C# room/lifecycle fixtures link actual runtime source (NetworkSession, SessionController, RoomPolicy, VoiceBridge) against deterministic SDK test doubles. Run `dotnet run --project Tools~/RoomTests/RoomTests.csproj -c Release`. These do not use your Photon App IDs, accounts, or credits. They are not a substitute for Unity import, Fusion weaving, two-player online tests, or Quest builds.

## 6. Developer Studio (IMGUI / Dear ImGui)

Open **Tools > Photon VR V3 > Developer Dashboard**, then enter Play Mode. The Unity IMGUI dashboard has five pages (Overview, Rooms, Identity & Voice, Diagnostics, Events). It works without Dear ImGui or additional SDKs beyond the existing Photon stack, uses the actual SessionController, and never connects in edit mode. It displays bounded, in-memory session status events, not full Unity console output.

Room capacity: choose 0 for Fusion's configured Default Players, or 1–255 for an explicit new-room limit. The actual cloud/SDK/game configuration may enforce a lower limit. There is no infinite-capacity Fusion room. Apply while disconnected; joining existing rooms does not change their limits. See [Fusion PlayerRef](https://doc.photonengine.com/fusion/v2/manual/playerref).

### Optional genuine Dear ImGui overlay (desktop development builds)

1. Install a version of [UImGui](https://github.com/psydack/uimgui) compatible with your Unity release and render pipeline, following its official setup. Assign the camera and required renderer feature. The renderer and native libraries are not bundled. The adapter was compile-checked against the actual ImGui.NET managed DLL in UImGui 7.1.0 at commit `f3d18ef6c13232f88e36c69e3f5f3190061f557e` (Unity/Fusion/UImGui event test doubles); for the same revision enter `https://github.com/psydack/uimgui.git#f3d18ef6c13232f88e36c69e3f5f3190061f557e` in Package Manager. Follow the upstream dependency and render pipeline instructions. Native runtime rendering has not been tested.
2. Use **Tools > Photon VR V3 > Install Dear ImGui Adapter**. It creates one source file under Assets/PhotonVRV3Generated, refuses to overwrite existing code, and requires UImGui/ImGui.NET assemblies to be present.
3. Add the generated PhotonVRDearImGui component to the GameObject with NetworkSession and SessionController. Assign the configured UImGui component, then enter Play Mode. The overlay renders inside UImGui's Layout event. Its five tabs use the same live actions as the built-in dashboard. Call Show() to reopen it if closed. Do not attach it to a production build; it also checks Debug.isDebugBuild.
4. Check basic configuration, sign in using the configured development guest (opt-in), create a hidden test code at your desired capacity, join from a second authorized client, inspect occupancy, leave, rejoin, and test cancel during connection. Use the same fixed region. The standalone offline tests cannot prove live Photon service behavior or render pipeline compatibility.

No server privileges, spoofed players, forced room limit overrides, or native SDK DLLs are shipped. Guest login and voice remain opt-in. Use the built-in dashboard if the external rendering package isn't installed.

## 7. PUN-style rig and multiplayer lab (0.4 preview)

This is a **Fusion** package with a familiar PhotonVR/PUN inspector and hierarchy, not a replacement PhotonView or PUN protocol. Upgrade all clients together: the networked avatar schema changed. Existing custom prefabs retain their assigned fields and GUIDs. Do not overwrite your production prefab or scene. Back up first.

1. Open **Tools > Photon VR V3 > Setup Wizard**. Create starter prefabs in your own scene or choose **Create Multiplayer Demo Scene** to generate a separate saved `.unity` scene under Assets/PhotonVRV3Generated. Confirm saving your current scene and adding the new scene to Build Settings. No existing scene or prefab path is overwritten.
2. The generated avatar has PlayerName, Head/VRHead, Body/VRBody, LeftHand/VRHand and RightHand/VRHand, a spatial Speaker anchor, seven cosmetic groups and targets. The original procedural graybox visuals are replaceable; four renderer slots support color tint, head/body meshes hide locally, and a free demo halo is wired to Wardrobe. The name label is a display-only value, never an account ID or staff badge. For an existing player prefab assign its new optional Body reference and add/assign AvatarIdentity if you want networked names. Do not attach the local tracking rig to a network prefab.
3. On the local XR origin, add LocalVRRig and assign Head, LeftHand, RightHand; optional Body (defaults to 0.45m below head, following head yaw). Assign the desired display name. Use your existing input/tracking rig for production. The demo uses Unity XR device pose APIs only when an XR provider is active; configure OpenXR separately, including tracking origin, headset and controller support. The demo also works without a headset as a desktop test harness. WASD/Q/E are available with the legacy input manager; on-screen step/turn controls also work without it.
4. Configure the Fusion App ID and fixed region in Fusion Realtime Settings; Title ID and explicit development guest option on SessionController, or provide a real platform PlayFab identity. Rebuild the Fusion prefab table and confirm PhotonVR.V3.Runtime is woven. In the NetworkObject's Shared Mode Settings ensure **Destroy when state authority leaves** for the player prefab. Do not import PUN's PhotonView or PhotonVoiceView into Fusion's generated avatar; install matching Fusion Voice separately if needed. Voice is off by default.
5. Enter Play Mode, choose a label, apply room capacity (2 default in the demo), create or find a hidden code, and check occupancy. The lab also tests name/color/cosmetic requests, optional mic toggle, cancel, leave, rejoin and desktop movement. The existing Developer Dashboard and optional Dear ImGui adapter remain available.
6. Real multiplayer verification: build a development standalone client and run it alongside the Editor using the same test app/version/region and distinct authenticated identities. For test-only guest login on one PC use the lab’s guest profile field: apply `editor` in the Editor and `standalone` in the standalone before the first connection. This creates separate development identities even if both clients share PlayerPrefs. Profiles cannot be changed after login. Before creation, FIND must fail without creating. Client A creates; B joins; both see 2/2 and independent names, tint, avatar movement and cosmetics. B leaves/rejoins; test disconnect and cancel, and confirm no ghost avatar. Test VR tracking, comfort, voice and native Dear ImGui separately.

Shared local poses now publish directly in Fusion simulation ticks rather than sending self-RPCs. Local avatar visuals follow the latest rig pose, proxies smooth head/body/hands from networked values, and the host RPC path retains source validation and bounded updates. Shared mode is client-authoritative, not an anti-cheat or trusted simulation. The package and SDK compile-test scope does not certify actual Unity import, cloud rooms, XR or Fusion weaving.

References: [Fusion VR Shared sample](https://doc.photonengine.com/fusion/v2/technical-samples/fusion-vr-shared), [networked properties](https://doc.photonengine.com/fusion/v2/manual/data-transfer/networked-properties), [Fusion simulation timing](https://doc.photonengine.com/fusion/v2/concepts-and-patterns/network-simulation-loop).
