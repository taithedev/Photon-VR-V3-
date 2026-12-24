## Developer Studio preview
- Five-page Unity IMGUI editor dashboard and optional genuine Dear ImGui (UImGui) adapter for development Play Mode.
- Test public and private rooms, join-only, leave, cancel, rejoin, sign-in, capacity and configuration, inspect room occupancy and local status history.
- Capacity 0 = Fusion project default; explicit 1–255 supported by the wrapper. Actual cloud and project limits apply; no unlimited rooms.
- Developer tools are disabled in non-development players. No external native ImGui or Photon SDK binaries are bundled.
- 38 offline C# room lifecycle checks passed locally; verified package archive and compiled the Dear ImGui adapter against the upstream ImGui.NET managed DLL (Unity/Fusion/UImGui event test doubles). Unity import, UImGui rendering, Fusion weaving, online authentication and headset testing remain unverified.
