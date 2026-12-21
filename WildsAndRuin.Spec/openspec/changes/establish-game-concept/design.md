# Design: proposed project structure

## Intent

Friends should be able to play over the internet, ideally from browsers on different operating systems. The preferred presentation is a 3D world viewed from an overhead camera. Browser support and performance targets are not yet established.

## Components

- `WildsAndRuin.UI`: browser presentation, input, menus, and the game view. The rendering engine and frontend technology remain open.
- `WildsAndRuin.API`: C#/.NET multiplayer backend, including the SPA integration for the UI. The server owns authoritative match state, including inventories, and validates gameplay actions. Client-side rendering and input handling remain necessary.
- `.docker`: the requested location for Docker image definitions and related build assets. The repository currently has a `WildsAndRuin.Docker` directory instead; reconcile this naming difference before adding image files. Image naming, build pipelines, and runtime deployment remain open.
- `WildsAndRuin.Spec/openspec`: OpenSpec artifacts.

The host controls lobby settings; this role does not imply that the host's browser runs the authoritative server. ASP.NET Core with WebSockets or SignalR is a possible transport approach, not a final choice. Authentication-free play still requires an appropriate player identity and session design; persistence, reconnects, and abuse prevention need further design.

## Full match flow

1. A player chooses an in-game name without creating an account, then creates a lobby or joins a listed one.
2. The host assigns players to Blue and Yellow, selects lobby settings, and may choose a world seed and Cursed limit. Players chat, adjust permitted options, and ready up.
3. When everyone is ready, the host starts the match. The server generates a fair map with opposite-corner Town Halls and initializes match-scoped heroes and skills. Each player receives the proposed 20 starting skill points.
4. Players choose their priorities: gather and carry resources home, help build and defend their Town Hall, explore points of interest for abilities or weapons, defeat bosses, or fight opponents. Completing tasks earns skill points. Players can spend them on skills up to level 10. Death drops carried resources; regular players respawn, with the respawn location and delay still undecided.
5. Before the match ends, a player may choose to convert at the Cursed chamber if a host-configured slot is available. The player leaves their regular team and receives the Cursed kit, global minimap visibility, and one life. A killed Cursed player becomes a limited ghost who can send blessings.
6. Resolve victory according to the ordered match state:
   - With no living Cursed, destroying the opposing Town Hall wins the regular match.
   - While a Cursed player is alive, destroying one Town Hall does not end the match; its players remain in play, but their team can no longer deposit resources.
   - If all living Cursed are killed while both Town Halls remain, normal Blue-versus-Yellow play resumes.
   - If all living Cursed are killed after exactly one Town Hall remains, the team with the surviving Town Hall wins.
   - If both Town Halls are destroyed while at least one Cursed is alive, the final hunt begins. Both regular teams share the win if they kill all living Cursed before time expires; otherwise the Cursed win.
7. The server records one final outcome. Post-match statistics and the persistence of identity or match history remain undecided.

## Deferred

The Helm chart will be designed together later. No chart layout or deployment infrastructure is decided here.
