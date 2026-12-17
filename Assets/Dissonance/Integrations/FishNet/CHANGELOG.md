# Changelog

## Dissonance for FishNet 1.2.0

- `FishNetPushToTalkTrigger`: push to talk with an Input System key, ignored while a uGUI or TextMesh Pro text field has focus. Override `IsTalkHeld` or `IsTyping` to read something else. It compiles only when the Input System package is installed.
- `FishNetCommsNetwork`: the server drops a client's voice packets past 200 a second (`MaximumPacketsPerSecond`, 0 for no limit) and any packet over 1024 bytes, and logs the first drop per client.
- Clients rejoin voice when the server's voice session restarts while FishNet stays connected, for example when `FishNetCommsNetwork` is disabled and enabled on a host. They used to stay out of voice until they reconnected.
- The integration compiles to nothing until Dissonance and FishNet are both imported. An editor script manages the `DISSONANCE_FISHNET` scripting define.
- Demos rebuilt from Unity primitives and built-in UI, in place of Dissonance's demo world: name tags with a speaking icon, text chat to Global, Room A or Room B, a port field, and the FishNet roles and Dissonance mode on the panel. They need the Input System and the Universal Render Pipeline.
- Demo panel: the dot beside a remote player lights while they speak.
- All players and the server need the same version.

## Dissonance for FishNet 1.1.0

- `FishNetPlayer`: the server sets each player's name from the voice session, instead of taking it from the owning client.
- `FishNetPlayer`: `Type` is `Local` for the object's owner instead of comparing names.
- `FishNetPlayer`: a player who reconnects keeps their voice position while their old object is still in the scene.
- All players and the server need the same version.

## 1.0.0 (2026-12-01)

First version.

- Dissonance network integration over FishNet broadcasts: host, client and dedicated server, following the FishNet session.
- The voice mode changes on FishNet's server, client and authentication events instead of being checked every frame.
- `FishNetPlayer` for positional audio and proximity chat, syncing each owner's Dissonance name and raising `PlayerIdChanged`.
- Assembly definitions for the runtime, editor and demo code.
- Players and Basic demo scenes built on Dissonance's demo world, with a connection panel that hosts, joins or serves and lists who is speaking.
