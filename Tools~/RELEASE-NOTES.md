## 0.9.0 preview — public login and custom avatar
- PlayFabLogin component: Android client device login when permitted by the title, existing official Unity SDK session adoption, explicit player account login and registration methods and public-room auto-join after authentication.
- Clear PlayFab error codes without exposing tickets or credentials. Production release never uses the development-only guest fallback. New-title anonymous account creation restrictions remain enforced.
- Create Manager Only and Use My Avatar Prefab tools: keep the scene Gorilla rig, assign custom visual prefab or make a separate networked copy, map anchors and rebuild Fusion object table.
- More precise spawn failure diagnostics using Fusion 2.1.4 TrySpawn and Shared local state authority; failed registration cleanup and guard against duplicate queued spawns.
- 23 icons / 22 component inspectors, draggable developer tools, automatic updater and 10-player defaults retained.
- 131 offline SDK/editor/authentication checks passed. Live PlayFab title configuration, public account creation, actual Unity compilation, object table baking, Voice, APK/headset and cloud multiplayer remain unverified.
