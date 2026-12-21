## Purpose

Describe how browser clients and the internet-hosted game service participate in a multiplayer match.

## ADDED Requirements

### Requirement: Authoritative match state

The service SHALL own the seed, world, factions, hero state, inventory, cooldowns, buildings, production orders, Town Halls and match result. Clients send inputs or requests. The service SHALL validate each request against current match state before applying it. The host controls lobby settings, not match outcomes.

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

The service SHALL provide each client only the information its faction and current game state permit. Regular players SHALL not receive hidden enemy locations outside shared team vision, except information explicitly revealed by a point of interest. Cursed players SHALL receive the all-player minimap information. A dead Cursed player's ghost SHALL not retain the Cursed global-visibility privilege.

#### Scenario: Ping from the Overlook
- **WHEN** a surveying player marks a position on a selected layer
- **THEN** only their team receives the marker, which expires after eight seconds
- **AND** the server rejects pings from players who are not surveying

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

### Requirement: Browser client updates

Opening the game SHALL load the current client build without using cached files. Open tabs SHALL check for changed HTML, scripts or styles every 15 seconds and on regaining visibility or connectivity. Failed checks SHALL be retried without disrupting play.

#### Scenario: Update during a match
- **WHEN** a connected player detects a new client version during play
- **THEN** the browser immediately reloads the game, even if this ends the player's match
