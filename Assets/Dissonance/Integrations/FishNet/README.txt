Dissonance FishNet Integration
==============================

Runs Dissonance voice chat over FishNet broadcasts. The voice session follows the FishNet session: it starts as host,
client or dedicated server when FishNet does, and stops when FishNet stops. All voice is relayed through the server;
there is no peer to peer.

Requirements: Dissonance 9.0.9 or newer, FishNet 4.x, Unity 2022.3 or newer.
Full documentation: https://github.com/maxkratt/Dissonance-FishNet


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

Both demos are in the Demo folder and use Dissonance's own demo assets. Add the scene to Build Settings, then start a
host in one instance and join from another (a build, a second editor or a Multiplayer Play Mode virtual player). The
panel in the top left hosts, joins an address or runs a dedicated server, and lists the players with a dot that lights
while each one speaks. You won't hear yourself.

- FishNet Players Demo: Dissonance's demo world with a player per connection. Walk with WASD. Hold V to talk to
  everyone, players within 6 units hear you, and Rooms A and B carry voice to anyone in the same room. Press Y, U or I
  to type to everyone, Room A or Room B. Needs a "GlobalChat" input axis (Edit > Project Settings > Input Manager).

The demos read the legacy Input Manager, as Dissonance's own demos do, so set Active Input Handling to Input Manager
or Both.
- FishNet Basic Demo: the smallest setup, with no player objects. Everyone hears everyone.


Notes
=====

- Voice only starts once the FishNet client is authenticated.
- Dissonance player names are Dissonance's own (random by default). To use your own names, set
  DissonanceComms.LocalPlayerName before DissonanceComms starts.
- The server gives each FishNetPlayer the name its owner joined the voice session with.
- All players and the server need the same version of this integration.
- Voice is sent on Channel.Unreliable and control traffic on Channel.Reliable.
- On a host, the local client and server exchange packets directly without going through FishNet.
