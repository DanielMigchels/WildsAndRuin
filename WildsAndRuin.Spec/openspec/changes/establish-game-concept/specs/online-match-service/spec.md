## Purpose

Describe how browser clients and the internet-hosted game service participate in a multiplayer match.

## ADDED Requirements

### Requirement: Authoritative match state

The game service SHALL be authoritative for match state, including the generated world and seed, player faction and team, hero position and health, skill levels, inventories and carried resources, cooldowns, buildings, Town Halls, and victory conditions. Clients SHALL send player inputs or action requests; the service SHALL validate each gameplay action against current match state before applying it. A lobby host SHALL control lobby settings but SHALL NOT gain authority to falsify match outcomes.

#### Scenario: Validate a gathering request
- **GIVEN** a client requests to gather a resource
- **WHEN** the server processes the request
- **THEN** it checks that the player is alive, in range, permitted by their skills, and the resource remains available
- **AND** it changes authoritative inventory and resource state only if the action is valid

#### Scenario: Reject an invalid movement or combat action
- **GIVEN** a client submits an action inconsistent with server-owned position, cooldown, or state
- **WHEN** the server validates it
- **THEN** the action is rejected and cannot change match state

### Requirement: Visibility-aware state

The service SHALL provide each client only the information its faction and current game state permit. Regular players SHALL not receive hidden enemy locations outside their normal vision, except information explicitly revealed by a point of interest. Cursed players SHALL receive the all-player minimap information. A dead Cursed player's ghost SHALL not retain the Cursed global-visibility privilege.

#### Scenario: Limit regular-player information
- **GIVEN** an enemy is outside a regular player's permitted vision and no reveal effect applies
- **WHEN** the service sends current match information to that player
- **THEN** the hidden enemy's location is not disclosed

#### Scenario: Apply Cursed and ghost visibility
- **GIVEN** a living Cursed player or a ghosted former Cursed player
- **WHEN** the service sends that player's map information
- **THEN** the living Cursed player receives the all-player minimap
- **AND** the ghost does not receive that global visibility

### Requirement: Browser multiplayer session

Players SHALL be able to join and play an internet-hosted match using the browser UI on supported operating systems. The browser SHALL handle presentation and input while the service owns authoritative game rules and state. No player account SHALL be required for initial entry; the player ID and chosen display name identify the player for a session. Cross-session identity persistence, reconnect behavior, chat retention, and supported browser/device requirements remain undecided.

#### Scenario: Play through a browser client
- **GIVEN** a player joins an available internet lobby from a supported browser
- **WHEN** the match begins
- **THEN** the client presents the game world and sends that player's inputs to the authoritative service
