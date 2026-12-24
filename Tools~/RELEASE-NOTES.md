# Photon VR V3 0.3.0-preview.1

## Rooms and connection lifecycle
- Explicit public join-or-create, hidden named join-or-create and join-only modes.
- Validated room codes before leaving a live session, same-room join remains a no-op.
- Clean single-use runner replacement, cancel/leave during an in-progress connect, recovery after failed starts and unexpected shutdowns.
- REJOIN attempts the exact last room with creation disabled, requiring the same configured fixed region.
- Room name, region and occupancy in the terminal; direct public/rejoin/room/leave/cancel buttons.
- Optional Voice no longer blocks networking when disabled or when Voice configuration fails; no anonymous fallback.
- Basic Editor setup check, no duplicate generated networking root, and persistent lobby parent when persistence is enabled.

## Installation

Import one copy only: either the .unitypackage or the UPM Git URL. Photon Fusion 2.1.x, Realtime 5, correct App IDs and PlayFab identity remain prerequisites. SDKs not bundled. Voice optional.

## Verification

25 deterministic offline room/controller/runner tests compile the production C# sources against SDK test doubles; package tar contents and metadata verified. No real Unity Editor, Fusion weaver, two-client Photon cloud session, PlayFab credentials or headset runtime test was executed. This is a prerelease.
