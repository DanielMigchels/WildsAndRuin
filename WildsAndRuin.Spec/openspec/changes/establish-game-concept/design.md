# Design: proposed project structure

## Intent

Friends should be able to play over the internet, ideally from browsers on different operating systems. The preferred presentation is a 3D world viewed from an overhead camera. Browser support and performance targets are not yet established.

## Components

- `WildsAndRuin.UI`: JavaScript SPA with Three.js, WebGL 2, Web Audio, and keyboard/mouse input.
- `WildsAndRuin.API`: C#/.NET multiplayer backend, including the SPA integration for the UI. The server owns authoritative match state, including inventories, and validates gameplay actions. Client-side rendering and input handling remain necessary.
- `WildsAndRuin.Docker`: a multi-stage build packages the UI and API in one ASP.NET Core runtime image.
- `WildsAndRuin.Spec/openspec`: OpenSpec artifacts.

The host controls lobby settings, not the simulation. The ASP.NET Core server assigns session IDs, validates WebSocket commands, simulates at 20 ticks per second and sends visibility-filtered snapshots at 10 Hz. Rooms are in memory on one server. Settings and results stay in the browser. A disconnected player leaves the match; there is no automatic rejoin.

## Playtest defaults

These choices make the open rules playable without treating them as final balance:

- Start with any roster from one human alone to six per side including bots. Each hero gets a knife and 20 freely allocated points (unspent points carry over). Award one point per 12 resources deposited or spent from the pack on crafting, not for harvesting. Taming, boss and kill rewards remain. Each skill caps at 10.
- Each Hall has 2,400 HP and 200 storage. A pack holds 50. A completed warehouse adds 150 capacity. Lost capacity discards excess food, then ore, then wood. A fallen Hall loses its stores and prevents further construction.
- Regular heroes respawn after eight seconds near their original Hall, even if it is ruined. Equipment persists until the match ends. Living Halls heal nearby defenders. Friendly fire is off within each faction.
- Cursed slots are a match-wide budget, not replenished on death. The limit is two, capped to leave at least one defender per side; a duel allows none. It is fixed by the server and never displayed, because the Cursed are a secret mechanic named only in tutorial chapter 3 (matches say "betrayers"). Conversion drops cargo. Ghosts can heal a former ally by 35 HP every 25 seconds. The final hunt lasts 90 seconds. The server accepts only the first terminal outcome.
- The desired 20–40 minutes is a pacing target, not a forced timeout. Bots start raids after two minutes, regrouping for 45 seconds between 105-second waves unless escorting a crew or already at the Hall. With seven or more players, bots send skirmishers first and start ordering siege equipment at 18 minutes or when the target Hall drops below half health. Human orders have no such delay. Match length and balance need real group playtests.

## Full match flow

1. A player chooses an in-game name without creating an account, then creates a lobby or joins a listed one.
2. The host assigns players to Blue and Yellow, may choose a world seed, and may add or remove practice bots. Players chat, adjust permitted options, and ready up.
3. When every human is ready, the host starts the match, even alone or against bots only. The server generates a fair map with opposite-corner Town Halls, mountain ranges and passes, forests and points of interest, and initializes match-scoped heroes. Every skill starts at 0 and each player has 20 points to spend.
4. Scouts find a smith and mark routes for their team. Gatherers carry wood and ore home; fighters can instead spend carried materials on equipment. Builders place gates, walls and a Workshop. A crew crafts, escorts and operates a ram or catapult while defenders try to destroy it. Death drops carried resources; regular players can spend points while waiting to respawn.
5. Before the match ends, a player may choose to convert at the Cursed chamber if a slot is available. The player leaves their regular team and receives the Cursed kit, global minimap visibility, and one life. A killed Cursed player becomes a limited ghost who can send blessings.
6. Resolve victory according to the ordered match state:
   - With no living Cursed, destroying the opposing Town Hall wins the regular match.
   - While a Cursed player is alive, destroying one Town Hall does not end the match; its players remain in play, but their team can no longer deposit resources.
   - If all living Cursed are killed while both Town Halls remain, normal Blue-versus-Yellow play resumes.
   - If all living Cursed are killed after exactly one Town Hall remains, the team with the surviving Town Hall wins.
   - If both Town Halls are destroyed while at least one Cursed is alive, the final hunt begins. Both regular teams share the win if they kill all living Cursed before time expires; otherwise the Cursed win.
7. The server records one final outcome. Post-match statistics and the persistence of identity or match history remain undecided.

## Deferred

The Helm chart will be designed together later. No chart layout or deployment infrastructure is decided here.
