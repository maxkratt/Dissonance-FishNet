Dissonance FishNet Integration
==============================

Runs Dissonance voice chat over FishNet broadcasts. The voice session follows the FishNet session: it starts as host,
client or dedicated server when FishNet does, and stops when FishNet stops. All voice is relayed through the server;
there is no peer to peer.

Requirements: Dissonance 9.0.9 or newer, FishNet 4.x, Unity 2022.3 or newer.
Full documentation: README.md in this folder, or https://github.com/maxkratt/Dissonance-FishNet


Setup
=====

1. Drag the DissonanceSetup prefab (DissonanceComms + FishNetCommsNetwork) into the scene that holds your
   NetworkManager. The NetworkManager must exist before DissonanceComms starts, and the two must live and die
   together (if the NetworkManager is DontDestroyOnLoad, make this DontDestroyOnLoad too). The integration finds the
   NetworkManager once, when Dissonance starts.
2. If your scene has more than one NetworkManager, assign the one to use on FishNetCommsNetwork.
   Otherwise InstanceFinder.NetworkManager is used.
3. For positional audio or proximity chat, add FishNetPlayer to your player prefab, next to its NetworkObject.
4. Add Dissonance broadcast and receipt triggers as usual (see the Dissonance documentation).
5. Edit > Project Settings > Player: tick "Run In Background", so voice keeps flowing while the window is unfocused.


Demos
=====

Both demos are in the Demo folder. Add the scene to Build Settings, then start a host in one instance and a client in
another (a build, a second editor or a Multiplayer Play Mode virtual player) and talk. Move your player (blue) with
WASD or the arrow keys. The panel in the top right shows the voice connection, each player, whether they are speaking
and whether their position is tracked. You won't hear yourself.

- FishNet Global Chat Demo: everyone is in the "Global" room and hears everyone, with positional audio.
- FishNet Proximity Chat Demo: you only hear players within 5 units of you. Walk towards a player to hear them.

The demos use FishNet's NetworkHudCanvas and PlayerSpawner from the FishNet Demos folder.


Notes
=====

- Voice only starts once the FishNet client is authenticated.
- Dissonance player names are Dissonance's own (random by default). FishNetPlayer syncs the owner's name to everyone.
  To use your own names, set DissonanceComms.LocalPlayerName before DissonanceComms starts.
- Voice is sent on Channel.Unreliable and control traffic on Channel.Reliable.
- On a host, the local client and server exchange packets directly without going through FishNet.
