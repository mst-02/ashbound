# Ashbound Networking Decision Record

- **Stack:** Unity Netcode for GameObjects (`com.unity.netcode.gameobjects@2.14.0`) + Unity Transport (`com.unity.transport@2.7.4`) + Unity Multiplayer Services (`com.unity.services.multiplayer@2.5.0`)
- **Topology:** Client-hosted Listen Server (1–4 players max; Solo Offline supported seamlessly without starting transport).
- **Session Connectivity:**
  - Direct LAN/IP (`UnityTransport` Host & Join) works locally without requiring Unity Cloud sign-in.
  - Online Relay Rooms (`MultiplayerService.CreateSessionAsync` / `JoinSessionByCodeAsync` with `WithRelayNetwork()`) work across internet networks once the Unity Cloud Project ID is linked.
- **Authority & Sync Rules:**
  - **Server/Host Authoritative:** Day/Night cycle (`DayNightCycle`), Campfire fuel/level/burn (`Campfire`), Sleep consensus, World drops, and Build sites (`NetworkWorldState`).
  - **Owner-Authoritative Locomotion + Smooth Remote Interpolation:** Local player movement (`PlayerMovement`, `MouseLook`) responds immediately with zero input lag; remote copies interpolate smoothly (`NetworkPlayerSync`).
  - **Latency Monitoring:** `NetworkGameBridge` measures live RTT (`Ping MS`) via `NetworkTransport.GetCurrentRtt` and exposes it to HUD/events.
