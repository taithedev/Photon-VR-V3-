## 0.4.0 preview — rig and multiplayer lab
- PUN-style avatar hierarchy with original visible head/body/hands, name text, four tint renderers, seven cosmetic anchors, demo halo, and separate local rig.
- Setup Wizard, safe separate demo scene generator, desktop/XR tracking harness, live room panel, name/color/cosmetics/mic testing.
- Shared authoritative avatar poses publish at Fusion simulation ticks; local visuals follow latest tracking; remote avatar and body smoothing; bounded owner-validated host pose path.
- Existing public/hidden rooms, 0/default and 1–255 capacity, join-only, rejoin, cancel, Developer Dashboard and optional Dear ImGui remain.
- New networked avatar schema: upgrade all clients together and rebuild the prefab table. This is Fusion, not PUN protocol compatible.
- 57 offline room/rig checks compiled and passed against SDK test doubles. Unity import, scene generation in actual Unity, Fusion weaving, cloud authentication, two-client networking, XR and voice are not independently verified.
