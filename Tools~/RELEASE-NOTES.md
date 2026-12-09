# Photon VR V3 — 0.2.1-preview.1

- Targets Fusion 2.1.x / Realtime 5 and matching Voice.
- Corrects AuthenticationValues namespace and adds explicit Photon.Realtime assembly reference.
- Updates IL2CPP preservation and documents duplicate SDK cleanup.
- Existing mixed Realtime installations must be repaired in Unity; see SETUP.md.

Import the attached .unitypackage into an existing Unity project with compatible Photon Fusion 2 and Photon Voice 2 already installed. The package installs under Assets/PhotonVRV3. Do not also install the Git/UPM version: the assemblies and GUIDs overlap.

Includes EasyNetwork, PlayFab authentication, voice bridge, VR player and wardrobe components, O S terminal, hand tags and editor generators. Third-party SDKs and Unity test assemblies are not included in the Assets archive.

After importing: Tools > Photon VR V3 > Create Starter Prefabs. Follow the included SETUP.md for App IDs, custom authentication and Fusion weaving.

Archive contents are checked by the builder. Unity compilation, live multiplayer and headset compatibility are not certified. This is a prerelease, not a production-ready SDK.
