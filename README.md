<div align="center">

# PHOTON VR · V3

**A multiplayer toolkit built for Unity VR developers.**

Networking, spatial voice, player customization and interactive worlds.<br>
One modular package. Your game, your rules.

![Version](https://img.shields.io/badge/version-0.9.0--preview.1-8B5CF6?style=flat-square)
![Unity](https://img.shields.io/badge/Unity-2022.3%20LTS-171717?style=flat-square&logo=unity)
![Fusion](https://img.shields.io/badge/Photon-Fusion%202-2563EB?style=flat-square)
![Voice](https://img.shields.io/badge/Photon-Voice%202-0891B2?style=flat-square)
![PlayFab](https://img.shields.io/badge/Backend-PlayFab-16A34A?style=flat-square)
![Status](https://img.shields.io/badge/status-preview-F59E0B?style=flat-square)

[**Download Unity package**](https://github.com/taithedev/Photon-VR-V3-/releases) · [**Setup guide**](SETUP.md) · [**Report an issue**](https://github.com/taithedev/Photon-VR-V3-/issues)

[Getting started](#-getting-started) • [EasyNetwork](#-easynetwork) • [Player & wardrobe](#-player--wardrobe) • [O S terminal](#-o-s-terminal) • [Authentication](#-authentication)

</div>

---

> [!IMPORTANT]
> **Developer preview.** The package contains source implementations and editor tooling, but has not been compiled or tested in Unity or on a VR headset. The room lifecycle was compiled and tested against deterministic Unity/Fusion-compatible test doubles (131 checks). Real SDK import, weaving, live authentication and headset multiplayer remain unverified.

## ✦ What's inside

| System | What it does |
| :--- | :--- |
| **Fusion networking** | Shared sessions, explicit public/hidden/join-only rooms, cancellation, reconnect, player spawning and room details. |
| **PlayFab identity** | Player sign-in integration and app-specific Photon authentication tokens. |
| **Photon Voice** | Optional voice bridge, spatial audio starter setup and microphone opt-in. |
| **EasyNetwork** | Replicate a root object and child transforms, with configurable interaction permissions. |
| **VR player** | PUN-style Head, Body, LeftHand, RightHand, player name, four tint renderers, seven cosmetic anchors and owner-only pose updates. |
| **Wardrobe** | Physical wardrobe station, item previews, seven cosmetic slots and up to 64 entries. |
| **O S** | World-space terminal with a physical keyboard, room controls and extensible commands. |
| **HandTag** | Configurable hand and finger interaction labels, including `FC`. |
| **Global state** | Read-only HTTPS JSON feed for information shared across sessions. |
| **Developer Studio** | Five pages of live room, identity, voice, diagnostic and event tools in Unity IMGUI, plus an optional genuine Dear ImGui overlay. |
| **Editor tools** | Project Settings, project toolkit, Setup Wizard, starter rig/prefab generator and separate Multiplayer Lab scene generator. |
| **Room Queues** | Queue profile assets and isolated Fusion custom lobbies, join/create or join-only. |
| **Network Trigger** | Scene-owned switch, timed pulse or one-shot state with replicated indicators and UnityEvents. |

## ▸ Getting started

### 01 / Install the SDKs

| Dependency | Official resources |
| :--- | :--- |
| Unity 2022.3 LTS | [Unity downloads](https://unity.com/download) |
| Photon Fusion 2 | [SDK download](https://doc.photonengine.com/fusion/v2/getting-started/sdk-download) |
| Photon Voice 2 | [Unity Asset Store](https://assetstore.unity.com/packages/tools/audio/photon-voice-2-130518) · [Fusion integration](https://doc.photonengine.com/voice/v2/getting-started/voice-for-fusion) |
| PlayFab | [Developer dashboard](https://developer.playfab.com/) |

Import Fusion using **Assets → Import Package → Custom Package**. Install Fusion 2.1.x with Realtime 5, then install Voice through Fusion Hub > Addons. Do not mix Realtime 4 and 5.

Third-party SDKs are not bundled with this package. This release targets Unity 2022.3.45f1 or a supported newer Unity version, Fusion 2.1.x and compatible Realtime 5 Voice. Fusion 2.0 is not supported by this release; actual Unity compilation remains unverified.

**CS0246 or duplicate PhotonRealtime.asmdef?** See [SDK conflict recovery](SETUP.md#repairing-duplicate-photon-assemblies--cs0246).

### 02 / Add Photon VR V3

In Unity, open **Window → Package Manager → + → Add package from git URL** and paste:

```text
https://github.com/taithedev/Photon-VR-V3-.git
```

Alternatively, [download the .unitypackage release](https://github.com/taithedev/Photon-VR-V3-/releases) and import via Assets > Import Package > Custom Package. Use only one installation method. Or [download the source ZIP](https://github.com/taithedev/Photon-VR-V3-/archive/refs/heads/main.zip), extract it, then select **Add package from disk** and choose its `package.json`.

### 03 / Configure and generate

- [ ] Create your Fusion and Voice applications in the Photon dashboard.
- [ ] Configure PlayFab custom authentication as described below.
- [ ] Enter both App IDs in Fusion's Realtime Settings.
- [ ] Add `PhotonVR.V3.Runtime` and the required Voice integration assembly to Fusion's **Assemblies To Weave**.
- [ ] Run **Tools → Photon VR V3 → Create Starter Prefabs**.
- [ ] Enter the PlayFab Title ID on `SessionController`.
- [ ] Add `LocalVRRig` to your XR rig and assign head and hand anchors.
- [ ] Add the scene to Build Settings, rebuild the Fusion prefab table and save your scene.
- [ ] Voice is optional and off by default; enable it only after configuring the Fusion Voice add-on. Use **Tools > Photon VR V3 > Validate Scene Setup** before testing.

Generated assets are placed in `Assets/PhotonVRV3Generated/`. Customize the player prefab, terminal and wardrobe for your own game.

**[Open the full step-by-step setup guide →](SETUP.md)**

---

## ▸ Authentication

**Recommended: PlayFab custom authentication for both Photon applications.**

| Step | Configuration |
| :--- | :--- |
| 1 | Open [PlayFab Game Manager](https://developer.playfab.com/) and enable the Photon add-on for your title. |
| 2 | Register your Photon App IDs where supported by the integration. |
| 3 | Open the [Photon Dashboard](https://dashboard.photonengine.com/) and select your Fusion app. |
| 4 | Under Authentication, configure a Custom Server using the URL below. |
| 5 | Repeat for the Voice app. Disable anonymous authentication and fail-open behavior. |

```text
https://YOUR_TITLE_ID.playfabapi.com/photon/authenticate
```

Replace `YOUR_TITLE_ID` with your actual PlayFab Title ID.

```mermaid
flowchart LR
    A["Unity / VR client"] --> B["PlayFab sign-in"]
    B --> C["App-specific auth tokens"]
    C --> D["Photon Fusion"]
    C --> E["Photon Voice"]
    D --> F["PlayFab token validation"]
    E --> F
```

For production, pass an authenticated PlayFab session from your platform sign-in provider into `SessionController.SetIdentity`. The development guest login is for testing only.

> [!CAUTION]
> Never put PlayFab developer secret keys in Unity or publish session tickets and authentication tokens. Custom authentication verifies identity; it does not replace trusted simulation servers, entitlement checks or moderation.

[PlayFab add-on documentation](https://learn.microsoft.com/en-us/xbox/playfab/live-service-management/service-gateway/add-ons/photon/quickstart) · [Fusion authentication guide](https://doc.photonengine.com/fusion/v2/manual/connection-and-matchmaking/authentication/playfab) · [Voice integration guide](https://doc.photonengine.com/voice/v2/getting-started/voice-for-fusion)

---

## ▸ EasyNetwork

**One component. Configurable multiplayer interactions.**

Select an object or prefab root in Unity, then choose:

```text
GameObject → Photon VR V3 → Prepare EasyNetwork
```

Or attach `EasyNetwork` and select **Prepare hierarchy** in its Inspector. Bake/register the object with Fusion before running; spawn runtime prefabs using `Runner.Spawn`.

| Permission | Who controls it? | Who sees it? |
| :--- | :--- | :--- |
| `OwnerOnly` | Assigned owner | Session players |
| `SharedInteraction` | Nearby players can request a grab | Session players |
| `ServerControlled` | Trusted host/server logic | Session players |

Root movement uses Fusion's NetworkTransform. Up to 24 child nodes synchronize local position, rotation, scale and active state. Nested NetworkObjects are handled separately.

### Hook into your own grab system

```csharp
using PhotonVR.V3;
using UnityEngine;

public class GrabAdapter : MonoBehaviour
{
    [SerializeField] private EasyNetwork target;

    public void BeginGrab() => target.RequestGrab();

    public void MoveGrab(Transform hand)
    {
        if (target.IsHeldLocally)
            target.SendPose(hand.position, hand.rotation);
    }

    public void EndGrab() => target.ReleaseGrab();
}
```

Call `MoveGrab` repeatedly while held to keep the grab lease active. A request is not an immediate grant of authority.

> Arbitrary scripts, material changes and physics simulation are not automatically replicated. Cross-room global state is currently a read-only feed, not writable object synchronization. Shared mode is not a trusted anti-cheat boundary.

## ▸ Player & wardrobe

The generated avatar is a customizable starting point, not a finished character model.

```text
VRPlayer
├── NetworkObject
├── NetworkTransform
├── VRPlayer
├── Wardrobe
├── PlayerAppearance
├── Head
├── LeftHand
└── RightHand
```

Add your character meshes, configure appearance renderers and assign cosmetic visuals in the Wardrobe Inspector.

| Cosmetic slots | |
| :--- | :--- |
| Head · Face · Body | Left Hand · Right Hand |
| Back · Badge | Up to 64 catalog entries |

The wardrobe station includes **PREV**, **EQUIP** and **NEXT** physical buttons. The equipped mask replicates multiple slots to other players. Add local preview models in the same order as the catalog; keep catalog order consistent across all builds.

Free cosmetics are session-only. Paid cosmetics require trusted dedicated-server entitlement validation; the backend and persistent inventory are not included.

## ▸ O S terminal

A customizable in-world interface for multiplayer controls.

```text
╭──────────────────────────────────────────╮
│  O S  /  TERMINAL                        │
│                                          │
│  Ready for connection                    │
│  > JOIN VR123_                           │
│                                          │
│  [ Q ] [ W ] [ E ] [ R ] [ T ] ...       │
│  [ SPACE ]   [ DEL ]   [ ENTER ]         │
╰──────────────────────────────────────────╯
```

*Conceptual layout; generated Unity keyboard uses alphabetic rows.*

| Command | Action |
| :--- | :--- |
| `PUBLIC` | Find or join a public session |
| `JOIN CODE` | Join/create a hidden code room |
| FIND CODE | Join an existing hidden code room only (never creates) |
| ROOM | Show room name, region and player count |
| REJOIN | Join the last room only, using the same configured fixed region |
| CANCEL | Cancel an in-progress connection |
| `LEAVE` | Disconnect |
| `STATUS` | Display connection status |
| `COLOR 120 80 255` | Request a player color change |
| `MIC ON` / `MIC OFF` | Toggle local voice transmission |
| `HELP` | List commands |
| `CLEAR` | Clear output |

Hidden code rooms are not password-protected. Players need compatible builds and the same region. Set a matching **Fixed Region** in Fusion Realtime Settings for reliable named joins. Rejoin explicitly uses the prior room name and does not create a replacement room.

Extend the world-space terminal with `OSConsole.Register(name, handler)`. The separate `OSTerminal` component provides a developer debug overlay. Neither executes arbitrary shell commands or remote code.

### HandTag / physical interactions

Add `HandTag` to a **local** tracked hand or finger collider. Set its label to `FC` (or your custom label), choose the hand side, and configure the corresponding `HandButton` accepted tag. The button invokes a UnityEvent on a matching trigger.

Legacy Unity tags are opt-in. Never mark remote avatar hands as local input.

---

## ▸ Package structure

```text
Photon-VR-V3/
├── Runtime/
│   ├── NetworkSession.cs
│   ├── PlayFabSession.cs
│   ├── VoiceBridge.cs
│   ├── EasyNetwork.cs
│   ├── VRPlayer.cs
│   ├── Wardrobe.cs
│   ├── WardrobeStation.cs
│   ├── OSConsole.cs
│   ├── HandTag.cs
│   └── ... more runtime systems
├── Editor/
│   ├── SetupTools.cs
│   └── LobbyTools.cs
├── Tests/Editor/
├── SETUP.md
├── README.md
└── package.json
```

## ▸ Release status

| Area | Current status |
| :--- | :--- |
| Core package, editor generators, networking and lobby systems | Source implemented |
| Room policy and runner lifecycle | 25 offline C# regression checks passed against SDK test doubles |
| Unity EditMode tests | Room, interaction policy and hand tag cases included; not run in Unity |
| SDK import, Fusion weaving, two-client testing and headset builds | Not yet verified |
| Dedicated server hosting and trusted inventory validation | Not included |
| Persistent wardrobe, writable global objects and production moderation | Not included |

Before shipping, verify Unity compilation, public/hidden room joins, authentication rejection, authority, late join, reconnect behavior, hand interactions, voice privacy and IL2CPP headset builds.

For bugs, [open an issue](https://github.com/taithedev/Photon-VR-V3-/issues) with your Unity, Fusion and Voice versions, platform, reproduction steps and sanitized logs. Do not include credentials.

---

<div align="center">

**PHOTON VR · V3**

Build multiplayer worlds your way.

[Download](https://github.com/taithedev/Photon-VR-V3-/archive/refs/heads/main.zip) · [Documentation](SETUP.md) · [GitHub](https://github.com/taithedev/Photon-VR-V3-)

<sub>Independent developer package using Photon and PlayFab SDKs. Not an official Photon or Microsoft product.</sub>

</div>

## Developer Studio

Open **Tools > Photon VR V3 > Developer Dashboard** in Unity Play Mode. Set capacity from 1–255 or 0 for the Fusion project default, create/find hidden rooms, join public rooms, cancel, leave and rejoin. [Optional Dear ImGui integration and setup](SETUP.md#6-developer-studio-imgui--dear-imgui).

## Multiplayer Lab

Open **Tools > Photon VR V3 > Setup Wizard** or **Create Multiplayer Demo Scene** to generate a separate saved test scene, original modular graybox avatar, local tracking rig, lobby, wardrobe, desktop controls and live room panel. [Rig and demo walkthrough](SETUP.md#7-pun-style-rig-and-multiplayer-lab-04-preview). Upgrade all clients together.

## Project toolkit, queues & triggers

**Edit > Project Settings > Photon VR V3**, **Window > Photon VR V3 > Toolkit**, and **GameObject > Photon VR V3 > Network Trigger**. Create custom Room Queue assets from the Project window. [Detailed setup and test guide](SETUP.md#8-project-settings-matchmaking-queues-and-network-triggers-05-preview).

## Automatic updates

Install the official Git package through Unity Package Manager to enable automatic editor updates to validated release commits. Imported Unity packages are automatically downloaded and verified, then reviewed manually to protect local edits. New rooms, queues and generated demos default to **10 players**. Open **Project Settings > Photon VR V3** or **Toolkit > Updates**. [Updater and capacity guide](SETUP.md#9-automatic-package-updates-and-10-player-defaults-06-preview).

## ✦ Inspector identity

![Original Photon VR V3 component icon gallery](Tools~/Branding/preview.png)

21 component-specific icons and custom inspectors, branded Project Settings and Toolkit, and a read-only Project Health report. This is independent community package artwork, not Photon Engine’s official logo or endorsement. You can select an authorized SDK logo in Project Settings for editor headers.

## Gorilla Locomotion compatibility

Select the scene **Photon VR V3** manager and open the Network Session hardware tracking section. Drag the camera and controller transforms into the slots or use Auto-find; the package detects the original GorillaLocomotion.Player public anchor layout without embedding any locomotion code. Play Mode includes a draggable **Developer tools** window (F9 with legacy input). [Setup steps](SETUP.md#11-gorilla-locomotion--draggable-dev-tools-08-preview).

## Public player login and custom avatar

Use **Tools > Photon VR V3 > Create Manager Only (Own Rig)** or select your existing scene manager. Set the PlayFab Title ID, add/use PlayFabLogin, and assign your own network avatar prefab. The Android client login uses the official PlayFab API and can join the public room only after authentication. New titles may reject client-side anonymous account creation; use verified platform/account login where required. [Public APK and custom avatar setup](SETUP.md#12-public-apk-login--your-own-avatar-09-preview).
