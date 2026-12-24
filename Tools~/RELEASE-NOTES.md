## 0.8.0 preview — Gorilla Locomotion bridge & movable developer tools
- Fixed Unity SessionController lifecycle error: parameterized Start renamed BeginConnection.
- PUN-style local hardware rig fields in the scene manager, read-only automatic binding for original GorillaLocomotion.Player and scoped XR Origins, manual overrides, optional collision followers, late-binding fallback and ambiguity/remote guards.
- Draggable five-page in-game IMGUI developer panel in development builds (top-right toggle, F9 with legacy input); screen bounds and existing Dear ImGui preserved.
- 22 original icons / 21 Inspector bindings, prior updater, 10-player default, queues, rig, demo, triggers and tooling preserved.
- 119 offline checks passed against SDK/Unity test doubles. Actual Unity import, XR, movement, live Photon networking, Voice and GUI rendering remain unverified.
