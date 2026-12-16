# Changelog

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
