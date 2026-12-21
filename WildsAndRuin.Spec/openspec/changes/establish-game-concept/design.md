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
- Each Hall has 2,400 HP and 200 storage. A pack holds 50. A completed warehouse adds 150 capacity. Lost capacity discards excess food, then ore, then wood; crystal is preserved until last. A fallen Hall loses its stores and prevents further construction.
- Regular heroes respawn after eight seconds near their original Hall, even if it is ruined. Equipment persists until the match ends. Living Halls heal nearby defenders. Friendly fire is off within each faction.
- Cursed slots are a match-wide budget, not replenished on death. The limit is two, capped to leave at least one defender per side; a duel allows none. It is fixed by the server and never displayed, because the Cursed are a secret mechanic named only in tutorial chapter 3 (matches say "betrayers"). Conversion drops cargo. A fallen Cursed player is forgiven: they respawn after eight seconds on their original team with their former weapon and moves, and the book closes for everyone for the rest of the match. Cursed heroes are deliberately overpowering (1000+ HP, 180-damage Fireball, 400-damage shield, life steal) but deal a quarter damage to structures so Hall pacing is unchanged. The final hunt lasts 90 seconds. The server accepts only the first terminal outcome.
- The desired 20–40 minutes is a pacing target, not a forced timeout. Bots start raids after two minutes, regrouping for 45 seconds between 105-second waves unless escorting a crew or already at the Hall. With seven or more players, bots send skirmishers first and start ordering siege equipment at 18 minutes or when the target Hall drops below half health. Catapults require three finished Workshops, 180 wood, 100 ore and 40 cave crystal (Mining 4), making them an infrastructure-and-resource endgame rather than a timed unlock. Ballistae require a finished Workshop and 80 wood, 50 ore and 16 crystal, so a prepared defense can counter artillery. Surface ore seams keep twelve miners supplied through a long siege. Match length and balance need real group playtests.
- Houses require a finished Farm and have no team limit. Five Houses is a bot planning target, not a construction rule. Their gatherers search the surface and join the warband when they run out of reachable wood and ore. A Barracks requires a finished House and 20 crystal. It enables each House to train a free warrior every 30 seconds, and lets gatherers blocked by full storage join the next march. Both teams march every minute. Replacements are unlimited over time, but each team fields at most 50 fighters and shares one distance field for marching.
- Bots can mine crystal and build siege machines and defensive ballistae. Once their siege starts, the enemy builds a Barracks, or a rich base idles after ten minutes, bots also build a Farm, houses and a Barracks. They leave room for the Barracks and a route to the enemy Hall.

## Full match flow

1. A player chooses an in-game name without creating an account, then creates a lobby or joins a listed one.
2. The host assigns players to Blue and Yellow, may choose a world seed, and may add or remove practice bots. Players chat, adjust permitted options, and ready up.
3. When every human is ready, the host starts the match, even alone or against bots only. The server generates a fair map with opposite-corner Town Halls, mountain ranges and passes, forests and points of interest, and initializes match-scoped heroes. Every skill starts at 0 and each player has 20 points to spend.
4. Scouts find a smith and mark routes for their team. Gatherers carry wood, ore and food home; Mining 4 unlocks cave crystal, which is needed for endgame siege and anti-siege buildings. Fighters can instead spend carried materials on equipment. Builders place gates, walls and a Workshop, then a Farm-backed house whose grunt gathers for the Hall and a crystal-backed ballista against artillery. A Barracks makes every house train warriors that march on the enemy Hall in waves. A crew crafts, escorts and operates a ram or a catapult after building a three-Workshop siege base. Death drops carried resources; regular players can spend points while waiting to respawn.
5. Before the match ends, a player may choose to convert at the Cursed chamber if a slot is available. The player leaves their regular team and receives the Cursed kit and global minimap visibility. If they fall they rejoin their team as a regular hero and the book closes for everyone for the rest of the match.
6. Resolve victory according to the ordered match state:
   - With no living Cursed, destroying the opposing Town Hall wins the regular match.
   - While a Cursed player is alive, destroying one Town Hall does not end the match; its players remain in play, but their team can no longer deposit resources.
   - If all living Cursed are killed while both Town Halls remain, normal Blue-versus-Yellow play resumes.
   - If all living Cursed are killed after exactly one Town Hall remains, the team with the surviving Town Hall wins.
   - If both Town Halls are destroyed while at least one Cursed is alive, the final hunt begins. Both regular teams share the win if they kill all living Cursed before time expires; otherwise the Cursed win.
7. The server records one final outcome. Post-match statistics and the persistence of identity or match history remain undecided.

## Deferred

The Helm chart will be designed together later. No chart layout or deployment infrastructure is decided here.
