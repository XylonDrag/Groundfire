# Multiplayer — co-op, up to 64 players, free

Jesse's calls (2026-12-29): at least 10 players, as many as possible for
free, co-op, public matchmaking AND join-code friends, two modes:

1. **One Planet + One Space Area** — session locked to the host's world:
   that planet (ground/sky) and that world's space area.
2. **Entire Map** — whole galaxy; players travel anywhere, proxies appear
   when players share a world + zone (planet vs space).

## Free ceiling research (checked 2026-12-29)

| Route | Free player ceiling | Catch |
|---|---|---|
| **Epic Online Services (EOS)** | **No CCU fees / no player-count billing; lobbies up to 64 members** | Needs a free Epic developer product + EOS Unity plugin; P2P relay/NAT, lobbies, matchmaking included |
| Photon Fusion | 100 CCU free, one launched app per account | Second game (Commercial) is a second app; hard cap, then paid tiers |
| Unity Relay/Lobby | 50 average monthly CCU included, sessions up to 150 | Metered after that ($0.16/avg CCU + bandwidth) — not free at scale |
| Mirror / direct UDP | Unlimited, $0 | No managed NAT relay or internet matchmaking — we operate it |

**Chosen free route: EOS, 64 players per session** (the EOS lobby
ceiling), no per-player cost for either game. Host-phone practicality
(CPU/bandwidth) will likely make 10–20 the comfortable co-op size; the
cap in-game is host-adjustable 10–64.

## This build section (prototype attempt)

Additive only, single-player and saves untouched, zero new packages (so
the Android build cannot break on package/account setup):

- MULTIPLAYER button (top-right) → panel: name, mode 1/2, public on/off,
  max players 10–64, HOST GAME / FIND PUBLIC GAMES / JOIN WITH CODE.
- Public matchmaking: LAN discovery beacons — public hosts list under
  Find Public Games on the same Wi-Fi.
- Friends: join code encodes host endpoint + mode + world.
- Co-op proxies with nameplates at 10 Hz, visible in the same world +
  zone (mode 1 also requires the session world); roster shows where
  everyone is. Groundfire and Commercial refuse cross-play.
- Plain UDP host-client; host relays state. No save reads/writes.

## Next section (internet)

1. Jesse creates a free Epic developer account + product for each game
   (Groundfire, Commercial — separate products, no cross-play).
2. Add EOS Unity plugin; implement the EOS adapter behind the same
   session UI: public matchmaking search, join-code/private lobbies,
   P2P relay through NAT/carrier networks.
3. Combat events (host-resolved damage), NPC wave replication cap,
   group travel, mute/block + profanity filter before public release.
4. Phone-test each section; every step is an attempt until tested.
