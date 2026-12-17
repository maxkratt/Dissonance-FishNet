# Dissonance for FishNet

A [Dissonance Voice Chat](https://assetstore.unity.com/packages/tools/audio/dissonance-voice-chat-70078) network integration for [FishNet](https://github.com/FirstGearGames/FishNet). Voice travels over FishNet broadcasts, so it uses the transport, connection and authentication you already have.

- Host, client and dedicated server, switched automatically as FishNet starts and stops.
- Positional audio and proximity chat through `FishNetPlayer`.
- Push to talk on the Input System, and a per-client packet limit on the server.
- Global chat and proximity chat demo scenes.

## Requirements

| | Version |
|---|---|
| Unity | 2022.3 or newer (tested on 6000.3) |
| Dissonance | 9.0.9 or newer |
| FishNet | 4.x (tested on 4.7) |

Dissonance is a paid asset and is not included.

## Installation

Import Dissonance and FishNet first, then either:

- Download `Dissonance-FishNet-<version>.unitypackage` from [Releases](https://github.com/maxkratt/Dissonance-FishNet/releases) and import it, or
- Copy [`Assets/Dissonance/Integrations/FishNet`](Assets/Dissonance/Integrations/FishNet) from this repository into the same path in your project.

The integration lives next to Dissonance's own integrations, so Dissonance's integration window lists it.

The folder compiles to nothing until Dissonance and FishNet are both imported. An editor script adds the `DISSONANCE_FISHNET` scripting define when it finds both the `DissonanceVoip` and `FishNet.Runtime` assemblies and removes it when either is gone, and all the other code needs that define.

## Setup

1. Drag `DissonanceSetup.prefab` (a `DissonanceComms` with a `FishNetCommsNetwork`) into the scene that holds your `NetworkManager`. The `NetworkManager` must exist before `DissonanceComms` starts, and the two must live and die together: if the `NetworkManager` is `DontDestroyOnLoad`, make this `DontDestroyOnLoad` too. The integration finds the `NetworkManager` once, when Dissonance starts, and does not look for a replacement.
2. If the scene has more than one `NetworkManager`, assign the one to use on `FishNetCommsNetwork`. Otherwise `InstanceFinder.NetworkManager` is used.
3. For positional audio or proximity chat, add `FishNetPlayer` to your player prefab, next to its `NetworkObject`.
4. Add Dissonance broadcast and receipt triggers as usual. See the [Dissonance documentation](https://placeholder-software.co.uk/dissonance/docs/).
5. In **Edit > Project Settings > Player**, tick **Run In Background** so voice keeps flowing while the window is unfocused.

There is nothing to start or stop yourself: voice starts when FishNet does.

| FishNet state | Voice mode |
|---|---|
| Server and authenticated client | Host |
| Server only | Dedicated server |
| Authenticated client only | Client |
| Neither | Stopped |

## Push to talk

Dissonance's own push to talk reads the legacy Input Manager, which throws in a project set to the Input System only. Use `FishNetPushToTalkTrigger` in place of `VoiceBroadcastTrigger` and choose its Push To Talk Key. The key is ignored while a uGUI or TextMesh Pro text field has focus. To read an input action or another UI, subclass it and override `IsTalkHeld` or `IsTyping`. It compiles only when the Input System package is installed.

## Demos

![Players demo](Images/players-demo.png)

`Assets/Dissonance/Integrations/FishNet/Demo/Scenes` holds two scenes, built from Unity primitives and built-in UI. Both need the Input System and the Universal Render Pipeline. Open one, add it to Build Settings, then start a host in one instance and join from another (a build, a second editor or a Multiplayer Play Mode virtual player). The panel in the top left hosts, joins an address and port or runs a dedicated server, shows the FishNet roles and the Dissonance mode, and lists the players with a dot that lights while each one speaks. You won't hear yourself.

- FishNet Players Demo: a player per connection, with a name tag that takes your colour and a speaker icon while they talk. Walk with WASD. Hold V to talk to everyone (`FishNetPushToTalkTrigger`), or tick the box in the bottom left to make that voice activated. Nearby players hear you through proximity chat, and Rooms A and B carry voice to anyone standing in the same room. Press Y, U or I to type to everyone, Room A or Room B, and Esc to cancel.
- FishNet Basic Demo: the smallest setup, with no player objects. Everyone is in the `Global` room, voice activated, and hears everyone. Press Y to type.

![Basic demo](Images/basic-demo.png)

## How it works

| Type | Role |
|---|---|
| `FishNetCommsNetwork` | The `DissonanceComms` network. Follows the FishNet session and creates the server and client. |
| `FishNetServer` / `FishNetClient` | Send Dissonance packets as `DissonanceBroadcast` messages and queue received ones for Dissonance's update. |
| `FishNetPeer` | Wraps a FishNet `NetworkConnection`, compared by reference so a disconnecting client still matches. |
| `FishNetPlayer` | A `NetworkBehaviour` that gives Dissonance the player's position. The server sets its player name. |

- Voice only starts once the FishNet client is authenticated.
- The server gives each `FishNetPlayer` the name its owner joined the voice session with.
- Voice is sent on `Channel.Unreliable`, and Dissonance's control traffic on `Channel.Reliable`.
- When the server's voice session restarts while FishNet stays connected, the server sends each client a `DissonanceSessionStartedBroadcast` and the clients rejoin voice.
- On a host the local client and server exchange packets directly, without going through FishNet.
- Dissonance player names are Dissonance's own (random by default). To use your own, set `DissonanceComms.LocalPlayerName` before `DissonanceComms` starts.

## Limitations

- All voice goes through the server, so a server's upload grows with every speaking client. There is no peer to peer mode.
- Tested with FishNet's Tugboat transport. Other transports should work, since only broadcasts are used, but have not been tried.
- All players and the server need the same version of this integration.
- Voice starts only after FishNet authentication, so a custom authenticator that never passes a client also keeps it out of voice.
- A remote player outside a client's observer range has no `FishNetPlayer` on that client, so their proximity voice plays there at full volume with no direction. Keep the observer range larger than the reach of proximity chat. Dissonance matches players by grid cells, so that reach is up to 4 times the trigger's range along each axis: about 34 units diagonally across a floor at a range of 6. Global rooms are not affected.
- The server drops a client's voice packets past 200 a second, and any packet over 1024 bytes, and logs the first drop for each client. Change the rate with Maximum Packets Per Second on `FishNetCommsNetwork` (0 for no limit).

## Developing

This repository is a Unity 6000.3 project. Dissonance (paid) and FishNet are gitignored and must be imported into each clone. FishNet's git URL does not compile in the Package Manager, so use its `.unitypackage` instead.

1. Clone the repository and open it in Unity 6000.3. The integration does not compile until both are present, so choose **Ignore** when Unity offers Safe Mode.
2. Import FishNet 4.7.4 from the Asset Store or from `FishNetworking.4.7.4R.unitypackage` on [FishNet's releases](https://github.com/FirstGearGames/FishNet/releases).
3. Import Dissonance from **Window > Package Manager > My Assets**.
4. Open a demo scene from `Assets/Dissonance/Integrations/FishNet/Demo/Scenes`. Multiplayer Play Mode is installed for testing with a second player.

Unit tests are in `Assets/Tests`, outside the exported folder. Run them from **Window > General > Test Runner**.

To make a release, run `Tools/Export-UnityPackage.ps1`. It packs the files git tracks under `Assets/Dissonance/Integrations/FishNet` into `Builds/Dissonance-FishNet-<version>.unitypackage`, taking the version from the changelog, without opening Unity. Attach that file to a GitHub release. Changes are listed in [CHANGELOG.md](Assets/Dissonance/Integrations/FishNet/CHANGELOG.md).

## License

[MIT](LICENSE)
