Dissonance FishNet Integration
==============================

Runs Dissonance voice chat over FishNet broadcasts. The voice session follows the FishNet session: it starts as
host, client or dedicated server when FishNet does, and stops when FishNet stops. There is no P2P; clients talk to
each other through the server relay.


Setup
=====

1. Drag the DissonanceSetup prefab (DissonanceComms + FishNetCommsNetwork) into your scene.
   Keep this object alive for as long as the NetworkManager (e.g. mark it DontDestroyOnLoad).
2. If your scene has more than one NetworkManager, assign the one to use in the FishNetCommsNetwork inspector.
   Otherwise InstanceFinder.NetworkManager is used.
3. For positional audio / proximity chat, add FishNetPlayer to your player prefab (next to its NetworkObject).
4. Add broadcast/receipt triggers as usual (see the Dissonance docs).
5. Edit -> Project Settings -> Player: check "Run In Background".


Demo
====

Demo/FishNet Demo Scene: start a host in one instance and a client in another (a build, or a second editor) and talk.
Everyone is in the "Global" room. The panel in the top right shows the voice connection, each player, whether they
are speaking and whether their position is tracked. You won't hear yourself.


Notes
=====

- Voice only starts once the FishNet client is authenticated.
- Dissonance player names are Dissonance's own (random by default). FishNetPlayer syncs the owner's name to
  everyone. To use your own names, set DissonanceComms.LocalPlayerName before DissonanceComms starts.
- Voice is sent on Channel.Unreliable, control traffic on Channel.Reliable.
- On a host, the local client and server exchange packets directly without going through FishNet.
