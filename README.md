# Photon VR V3

Version 0.2.0-preview.1 — early preview of a reusable Unity package for VR multiplayer. Not a Unity project. Targets Unity 2022.3 LTS and Fusion 2.0.x / 2.1.x (compatibility not yet tested) with compatible Voice 2 SDK. No third-party SDKs are redistributed. **Not yet compiled or tested in Unity.**

## Install
1. Import Photon Fusion 2 and compatible Photon Voice 2 (including the Fusion integration) into your Unity project. Use the official SDK installation guide.
2. In Package Manager, add from Git URL: `https://github.com/taithedev/Photon-VR-V3-.git`.
3. In Photon Realtime Settings configure your Fusion and Voice App IDs. In PlayFab Game Manager configure both Photon apps; on both Photon dashboards configure custom authentication to `https://YOUR_TITLE_ID.playfabapi.com/photon/authenticate`, and disable anonymous auth.
4. In Fusion Network Project Config add `PhotonVR.V3.Runtime` and the Voice integration assembly to Assemblies To Weave. Apply and rebuild the object table.
5. Select Tools > Photon VR V3 > Create Starter Prefabs. The generator creates editable player and runner prefabs in Assets/PhotonVRV3Generated, and a session object. Fill matching App IDs. Disable Voice if not installed. Configure Voice recorder transmit OFF and Use Primary Recorder OFF for per-player recording. Verify Speaker settings and microphone permission.
6. Add a LocalVRRig component to your existing XR rig and assign head/hand transforms. Add your scene to Build Settings. Keep the session object at scene root. Add meshes and free cosmetic objects to your generated player prefab; assign any local meshes to hide.
7. Authenticate with your existing PlayFab provider and construct PlayFabSession(titleId, playFabId, sessionTicket). For development only, LoginGuestAsync accepts a developer-supplied high-entropy custom ID. Do not treat custom ID login as secure account recovery.
8. Call session.JoinAsync(identity, "room-name", Fusion.GameMode.Shared) from an async UI handler. Catch exceptions and show sanitized errors. Never log tickets, tokens or publish credentials.
9. Opt in to microphone transmission via the local VRPlayer.SetMicrophone(true); expose mute controls and reporting appropriate to your game.

## EasyNetwork
Select a scene object or prefab root, then GameObject > Photon VR V3 > Prepare EasyNetwork. Or attach EasyNetwork and click Prepare hierarchy. Fusion must bake/register the object before runtime; use Runner.Spawn for runtime prefabs. Root uses NetworkTransform; up to 24 children synchronize local position, rotation, scale and active state. Nested NetworkObjects are separate. Arbitrary scripts, rigidbody simulation, material changes and component state require explicit adapters.

OwnerOnly accepts grab requests from the assigned owner (Shared state authority, or host input authority). Unowned host scene objects require developer ownership design. SharedInteraction accepts nearby players; a single holder lease prevents simultaneous grabs. ServerControlled rejects remote grabs; use SetAuthoritativePose from trusted host/server logic. Call RequestGrab, wait for IsHeldLocally, then SendPose every frame while held and ReleaseGrab on exit. Continuous pose refresh renews the lease. Shared mode is not cheat-proof; for competitive games use trusted server simulation. No authority migration recovery, rollback physics or general remote script execution yet.

## VR and cosmetics
VRPlayer replicates head/hand poses and a free cosmetic selection. The generated prefab is a customizable skeleton, not a finished avatar. Paid inventory and entitlement checks need server-side PlayFab integration; client claims must not grant items. LocalVRRig bridges any XR tracking system. VoiceBridge obtains a separate PlayFab auth token for Voice and uses Photon Voice's native room following. Verify the reflection bridge against your chosen SDK and IL2CPP build. Audio capture should remain disabled until the player explicitly opts in.

## O S
Developer terminal: status, version, help and clear. Use Register(name, handler) to add local commands, and Submit(string) to connect a world-space UI or keyboard. SetVisible opens the basic debug overlay. It does not execute shell commands, arbitrary C# or privileged remote commands.

## Global
GlobalTitleState polls a developer-provided HTTPS JSON feed, separate from room replication. It is read-only. A secure cross-room PlayFab backend, writable persistent objects and conflict resolution are not included.

## Release gate
- Import in clean Unity projects and resolve SDK/API/assembly differences.
- Test two peers in Shared and Host/Client modes, ownership, disconnect, late join, voice authentication, headset builds and IL2CPP stripping.
- Run EditMode policy tests (enable package testables in project manifest).
- Add production entitlement validation, moderation, backend authorization, rate limiting, dedicated server deployment and load tests before claiming production readiness.

Official references: https://doc.photonengine.com/fusion/v2/manual/network-object and https://doc.photonengine.com/fusion/v2/manual/connection-and-matchmaking/authentication/playfab and https://doc.photonengine.com/voice/v2/getting-started/voice-for-fusion

## Quick setup (0.2)
See [SETUP.md](SETUP.md) for official SDK downloads, PlayFab custom authentication, wardrobe, hand tags and O S controls. The new world-space lobby generator is included; existing generated prefabs must be regenerated or updated manually. No paid entitlements are granted by the client.
