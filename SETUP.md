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
5. Enter Play Mode, choose a label, apply room capacity (10 default in the demo), create or find a hidden code, and check occupancy. The lab also tests name/color/cosmetic requests, optional mic toggle, cancel, leave, rejoin and desktop movement. The existing Developer Dashboard and optional Dear ImGui adapter remain available.
6. Real multiplayer verification: build a development standalone client and run it alongside the Editor using the same test app/version/region and distinct authenticated identities. For test-only guest login on one PC use the lab’s guest profile field: apply `editor` in the Editor and `standalone` in the standalone before the first connection. This creates separate development identities even if both clients share PlayerPrefs. Profiles cannot be changed after login. Before creation, FIND must fail without creating. Client A creates; B joins; both see 2/2 and independent names, tint, avatar movement and cosmetics. B leaves/rejoins; test disconnect and cancel, and confirm no ghost avatar. Test VR tracking, comfort, voice and native Dear ImGui separately.

Shared local poses now publish directly in Fusion simulation ticks rather than sending self-RPCs. Local avatar visuals follow the latest rig pose, proxies smooth head/body/hands from networked values, and the host RPC path retains source validation and bounded updates. Shared mode is client-authoritative, not an anti-cheat or trusted simulation. The package and SDK compile-test scope does not certify actual Unity import, cloud rooms, XR or Fusion weaving.

References: [Fusion VR Shared sample](https://doc.photonengine.com/fusion/v2/technical-samples/fusion-vr-shared), [networked properties](https://doc.photonengine.com/fusion/v2/manual/data-transfer/networked-properties), [Fusion simulation timing](https://doc.photonengine.com/fusion/v2/concepts-and-patterns/network-simulation-loop).

## 8. Project Settings, matchmaking queues and network triggers (0.5 preview)

**Project setup:** Edit > Project Settings > Photon VR V3 stores editor-side defaults in ProjectSettings/PhotonVRV3Settings.asset. Set the public PlayFab Title ID, 0/default or 1–255 player capacity, connection timeout, optional Voice and development guest, persistence and an optional Room Queue asset. New starter sessions inherit these defaults. For an existing configured scene select its NetworkSession GameObject and explicitly apply; this uses Undo and does not edit other scenes. Fusion App IDs, region, SDK settings and real authentication stay in their existing locations. The lab inherits project capacity (10 by default) and uses a persistent session during scene loading.

**Toolkit:** Window > Photon VR V3 > Toolkit, Tools > Photon VR V3 > Project Toolkit or Project window right-click > Photon VR V3 > Open Toolkit. Setup, Queues, Triggers, Assets, Diagnostics tabs give direct access to scene generation, queue assets, selected trigger creation, generated folder and the Developer Dashboard.

**Queues:** Right-click the Project window > Create > Photon VR V3 > Room Queue. Set a normalized queue ID (letters/digits/_/-; 1–24 characters), capacity, and create-if-missing. Players using the same queue ID match in a dedicated Fusion custom lobby (e.g. `pv3-casual`), separate from the ordinary Shared public lobby and other queues. Join only never creates; join/create may start a new room if none fits. Capacity applies only when a new room is created, does not overwrite the controller's main capacity and cannot force existing room limits. Invite codes remain separate. Rejoin keeps the exact previous named session and queue context, never creates. A queue is NOT a persistent waiting line, party service or skill/rank guarantee; Photon performs random matchmaking and the same App ID, version and region still apply. Use `SessionController.JoinQueueAsync(profile)`, `JoinQueueAsync("casual", 10, true)`, the toolkit in Play Mode, the demo panel, the developer dashboard, or `QUEUE casual 10` / `FINDQUEUE casual` on the physical terminal.

**Network Triggers:** GameObject > Photon VR V3 > Network Trigger creates a cube with NetworkObject, trigger collider, kinematic body, NetworkTrigger and color indicator. You can also explicitly add to a selected scene object (this converts its collider into a trigger; use a separate child if a solid collider is needed). Choose toggle, timed pulse, or once; set accepted local HandTag label/side, cooldown, pulse duration and avatar range. Network state authority validates the sender is a registered player close to the trigger, enforces cooldown, and replicates Active, Consumed and ActivationCount. Pulse duration is measured using Fusion ticks. Activated/Deactivated UnityEvents run once on initial presentation and on observed state changes, including for late joiners; use only for presentation (lights, doors, objects), not payments, permissions or authoritative game logic. Do not deactivate the NetworkObject itself. Use RequestActivation() for local input. Trigger state is room-local, not permanent inventory or server-admin state. In Shared mode the authority is a client, not a trusted backend. Configure scene objects and Fusion state authority/scene registration identically on both clients. The generated demo adds a toggle cube; stand nearby and use its test button, inspect its state and watch the same color on both clients.

**Live checks:** two development clients with separate identities, same region/app/version: join queue A together; switch one to queue B and ensure separate matchmaking; find-only with an absent queue must fail, cancel a pending queue entry, rejoin without recreation. Trigger near/far player, toggle twice across cooldown, test pulse expiration, one-shot, and late join. Rebuild Fusion prefab table/weave after updating all clients; editor UI, cloud matchmaking and real replication are not established by offline fixtures.

[Photon custom lobbies and matchmaking](https://doc.photonengine.com/fusion/v2/manual/connection-and-matchmaking/matchmaking) · [Fusion networked properties](https://doc.photonengine.com/fusion/v2/manual/data-transfer/networked-properties) · [Fusion TickTimer](https://doc.photonengine.com/fusion/v2/manual/fusion-types/ticktimer).


## 9. Automatic package updates and 10-player defaults (0.6 preview)

### Recommended: official Git Package Manager installation

In Unity **Window > Package Manager > + > Add package from git URL**, install:

```text
https://github.com/taithedev/Photon-VR-V3-.git#v0.9.0-preview.1
```

Use only one installation method. If you already imported the .unitypackage into Assets/PhotonVRV3, back up your project and any edited scripts; remove or migrate only the old package scripts before switching to Git. Preserve Assets/PhotonVRV3Generated, your own scenes, prefabs, settings and other SDKs. Do not install a second copy alongside the imported one.

Open **Edit > Project Settings > Photon VR V3** or **Window > Photon VR V3 > Toolkit > Updates**. Automatic release checks, Git updates, archive downloads and preview eligibility are independently configurable, on by default for this preview. The editor checks the public official project's release feed at startup and every four hours of editor use (manual Check now is also available). It only considers newer matching stable/preview versions, verifies the release tag resolves to the advertised commit and that the pinned package name/version match, then uses Unity Package Manager to install the exact Git commit, never an unknown URL or mutable release tag. It waits for saved scenes, no prefab editing, no Play Mode, build, compilation or asset refresh. It does not force a project save or restart and does not edit your source or SDK folders. On a failed install, use the status panel and retry manually; no repeated automatic attempts at that version during the same editor session.

### Imported Unity package workflow

If you import a .unitypackage or use a local/forked package, the updater never silently overwrites your local scripts. A normal Assets import automatically stages an official version's supported archive to Library/PhotonVRV3Updates after checking the release's SHA-256 and size, then offers **Review and import downloaded update**. You choose the actual Unity import. Embedded/local/forked packages are manual-only. For automatic installation, use official direct Git UPM. No live built-game self-updating is included; this is an editor package updater and does not run in a shipped game.

### Capacity

Fresh NetworkSession, Project Settings, Room Queue assets and generated demo scenes default to **10 players per room** unless you explicitly changed project defaults. The ordinary public and code-room creation paths use that capacity. Existing scenes retain their serialized values; select their NetworkSession and change Max Players to 10 or explicitly apply Project Settings. Queue profiles and developer tests can intentionally choose other supported limits (0 means Fusion project default, not unlimited). Existing Photon sessions cannot have their capacity overwritten by joining. For a 2-client test choose 2 if desired; otherwise both clients should report the default room as 2/10 when connected.

Always install the same Photon VR V3 and compatible Fusion versions on your developer clients. After every update, verify assembly weaving, prefab table and two-client matchmaking before a build. If an update causes incompatibility, disable automatic Git updates and use official Git URL pinned to the last working tag; restore your backed-up project settings/scenes if needed. No automatic rollback of user scenes occurs.

[Unity Git package update documentation](https://docs.unity3d.com/2022.3/Documentation/Manual/upm-git.html) · [GitHub Releases API](https://docs.github.com/en/rest/releases/releases#list-releases).


## 10. Inspector identity and project health (0.7 preview)

Photon VR V3 ships 21 original editor-only PNG icons (one package mark and 20 component icons) linked to the existing MonoScript asset metadata. The original widget mark is a community package identity, not the official Photon Engine trademark. No third-party SDK art is redistributed. To display a logo you are authorized to use, select its Texture2D under Edit > Project Settings > Photon VR V3 > Optional authorized SDK logo; this adds it to editor headers without copying it into the distributed package.

- The session inspector groups prefab, connection and diagnostic settings and shows actual status, room, region, queue, occupancy and Voice availability during Play Mode. Capacity can be set explicitly to 10.
- SessionController exposes Play Mode sign-in, public/default queue, rejoin, cancel and leave actions.
- LocalVRRig can bind uniquely named Head, Body, LeftHand and RightHand children to **empty** references only. Ambiguous or missing anchors are left for manual assignment.
- All 20 inspectors preserve serialized data and include appropriate guidance; NetworkTrigger and EasyNetwork retain their original controls.
- Verify Component Icons under Tools > Photon VR V3 reports imported script icons. For Assets installs, it can explicitly repair only missing Photon VR package script icons using Unity MonoImporter. Git packages ship icon metadata; never change the package cache.
- Tools > Photon VR V3 > Project Health or Toolkit > Diagnostics runs a read-only dependency/scene/rig preflight. If Unity already fails compilation (for example duplicate Photon.Realtime types), this editor tool may not load; fix the SDK first.

**Clean installation order:** Fusion 2.1.x first (includes matching Realtime 5), optional matching Fusion Voice addon through Fusion Hub, then Photon VR V3. Do NOT import PUN 2 or a second legacy Realtime package; Voice for PUN is not the Fusion Voice addon. Photon VR V3 is not the Fusion SDK itself. The public package does not redistribute Photon binaries. [Unity MonoImporter icons](https://docs.unity3d.com/2022.3/Documentation/ScriptReference/MonoImporter.SetIcon.html).

Icons and their stable GUID references were verified in the package archive; all 107 offline runtime/updater tests remain passing. The icon gallery is artwork, not a captured Unity screenshot. Actual Unity inspector rendering and SDK import still need validation.


## 11. Gorilla Locomotion & draggable dev tools (0.8 preview)

Fixes Unity reporting `Script error (SessionController): Start() can not take parameters` by renaming the internal connection helper to BeginConnection. Unity lifecycle names are reserved: no parameterized Start remains.

1. Keep your existing Gorilla Locomotion Player and its XR camera/controllers. This package neither installs nor replaces movement, tracking, offsets, collision, gravity or input code.
2. Select the scene **Photon VR V3** manager (NetworkSession). Its new **Hardware tracking** section gives Head / Camera, Left Hand Controller, Right Hand Controller and optional Body slots. Click Add / find local rig slots if updating an existing scene, then Auto-find empty tracking slots (or drag the references manually). New starter sessions include a LocalVRRig when no dedicated scene rig exists; the session also creates a runtime fallback when necessary.
3. With the original public GorillaLocomotion.Player layout, the adapter reads headCollider/bodyCollider and leftHandTransform/rightHandTransform, prefers an active scoped camera when possible, and binds only empty slots. For an XR Origin or customized rig, explicitly assign Locomotion Player or Local Rig Root if auto-detection is ambiguous. Use Collision Following Hands before binding if your avatar should follow locomotion's follower transforms instead of physical controllers; clear only the hand slots you want to rebind. No remote/networked avatar is eligible as hardware tracking. The body slot is optional.
4. Preserve manually assigned references. Automatic retries run at most every two seconds while anchors are missing. Explicit complete local rigs outrank manager fallbacks; multiple equally eligible local rigs are treated as ambiguous. Fusion publishes the resulting head/body/hand poses, but locomotion remains entirely your existing implementation.
5. In Play Mode (or a development standalone), click **Developer tools** at the top-right or F9 when the legacy input manager is enabled. Drag the title bar to move the five-page built-in IMGUI panel. It clamps to the screen and supports rooms, identity, configuration, rig auto-binding and events. Release builds do not enable the panel. Optional UImGui/Dear ImGui overlay remains available separately.
6. Rebuild Fusion prefab table and test two authorized clients with your actual locomotion rig. Verify head and left/right hands update independently, movement remains local, no duplicate rig/network avatar is used, and the panel remains draggable when window size changes.

[Original Gorilla Locomotion public Player layout](https://github.com/Another-Axiom/GorillaLocomotion/blob/main/Player.cs) · [Unity XR scene setup](https://docs.unity3d.com/2022.3/Documentation/Manual/xr-scene-setup.html).

119 offline checks cover the Start message name, field-layout adapter, manual override, ambiguous and remote rigs, XR origin fallback, developer window bounds and existing networking/updater regressions. Actual Unity import, headset tracking, real Photon runtime and window drawing remain unverified.


## 12. Public APK login & your own avatar (0.9 preview)

Photon App IDs and the PlayFab authentication URL configure the services; a player still needs a PlayFab session before Photon can issue a multiplayer token. No title secret belongs in an APK.

- Select your existing **Photon VR V3** manager, set the title in SessionController, and enable PlayFabLogin (automatically added to new managers and, by default, at runtime for older scenes). The default Android mode calls PlayFab's documented **LoginWithAndroidDeviceID** endpoint on Android, using Unity's app/device-scoped identifier, then provides the returned player session to the controller. When enabled, Join Public After Login connects only after successful authentication. It does not auto-create development guest accounts in release builds.
- The PlayFab service determines whether anonymous client-side player creation is permitted. Many new titles disable it. If PlayFab rejects Android account creation, the UI shows the actual safe error code. Do not disable authentication or weaken account creation controls just to publish. Use a verified platform/backend login or the component's player-account login/registration methods (if allowed by your title). Player-account methods use PlayFab's official client APIs, never store passwords and do not collect email by default; provide an appropriate recoverable account option and privacy notice for public users.
- If you already use the official Unity PlayFab SDK, the controller can adopt its authenticated static player session for the same title without logging in twice; for instanced or custom login call `controller.SetIdentity(new PlayFabSession(titleId, result.PlayFabId, result.SessionTicket));` only from a real successful login callback. The REST login path establishes the session for this package, it does not automatically populate a separate game's SDK static context. Never log or serialize the ticket.
- Existing PlayFabLogin account panel is optional and intended as a simple IMGUI test UI; Quest developers can connect their local VR keyboard to SignInAsync/RegisterAsync. Verify the public headset interaction, actual new-player signup and two-player joins before publishing. If client-side anonymous creation fails, a verified server/platform sign-in (e.g. Meta user proof validated on your server) is required for secure automatic new-player onboarding.
- Development Guest is still editor/development only. Device login is not a verified Meta user identity or permanent anti-ban mechanism.

### Use your own Gorilla rig and model

1. Keep the original Gorilla Locomotion Player, local camera and hands in the scene. Do not replace them with a preset. Select the Photon VR V3 manager; drag Head/Camera, Left Hand Controller and Right Hand Controller under Hardware Tracking, or click Auto-find.
2. **Tools > Photon VR V3 > Create Manager Only (Own Rig)** creates only the required session and runner setup (or selects your existing scene manager). This does not generate a preset avatar. Use **Tools > Photon VR V3 > Use My Avatar Prefab** to assign your own Project visual prefab, or make a separate networked copy without changing your original. The tool rejects a local camera/locomotion rig as a network prefab. You can use your own visual model and map its Head/Body/LeftHand/RightHand under VRPlayer. Your physical rig stays local.
3. Ensure the avatar prefab root has NetworkObject, NetworkTransform and VRPlayer (automatically added to the separate copy). Assign head and both hand references, confirm Voice components if enabled, add PhotonVR.V3.Runtime and the SDK-recommended Voice assembly to Fusion's weaving list, and rebuild Fusion's object/prefab table. The network avatar is required so other clients see you; the local Gorilla movement rig is not the spawnable avatar.
4. The spawn path now uses the documented Fusion 2.1.4 TrySpawn result, explicit Shared local state authority, and safe cleanup on failed registration. If the prefab isn't registered, the terminal shows the concrete Fusion failure reason. The package doesn't promise a missing/unregistered prefab will spawn. Do not ship until a real headset and second client can join, see each other's body/hands, speak and leave/rejoin.

[PlayFab Android Device login](https://learn.microsoft.com/en-us/rest/api/playfab/client/authentication/login-with-android-device-id) · [PlayFab anonymous account creation restrictions](https://learn.microsoft.com/en-us/gaming/playfab/identity/player-identity/platform-specific-authentication/anonymous-login) · [Fusion PlayFab authentication](https://doc.photonengine.com/fusion/v2/manual/connection-and-matchmaking/authentication/playfab).
