## Purpose

Describe the proposed lobby, team match, skill progression, and Cursed faction rules.

## ADDED Requirements

### Requirement: Lobby and teams

The game SHALL support internet sessions with Blue and Yellow teams, up to 6v6. A player SHALL be able to list joinable games, create a session, chat, and ready up. The creator SHALL be the host and control session settings and team assignments. Joined players MAY adjust basic personal session options. The host SHALL be able to configure the world seed and whether/how many players may become Cursed. A match SHALL start only when all players are ready. Account-free entry SHALL use a player ID and chosen in-game name.

#### Scenario: Players ready up
- **GIVEN** a lobby with players assigned to teams and required settings selected
- **WHEN** all players are ready
- **THEN** the host can start the match
- **AND** the server creates the match world using the selected seed

### Requirement: Hero and team objectives

Each player SHALL control one hero. Regular players SHALL be able to gather, build, explore, fight other players, and pursue team objectives. Regular players SHALL be able to die and respawn repeatedly. The respawn delay and location are not yet specified; teams whose Town Hall has been destroyed SHALL not be able to deposit resources.

#### Scenario: Regular team victory
- **GIVEN** no Cursed player is active
- **WHEN** a regular team destroys the opposing Town Hall
- **THEN** that team wins the match

#### Scenario: Continue after a Town Hall falls
- **GIVEN** at least one Cursed player is active
- **AND** one regular team's Town Hall is destroyed
- **WHEN** the surviving players continue the match
- **THEN** players on the team without a Town Hall are not eliminated
- **AND** that team cannot deposit resources

### Requirement: Match lifecycle

A match SHALL progress from lobby readiness to world creation, play, and exactly one terminal result. At match start, each player SHALL receive a fresh match build and distribute the proposed 20 starting skill points, subject to skill level limits. During play, players MAY gather and carry resources, deposit them at their Town Hall, build, acquire point-of-interest rewards, fight, die, and respawn. The server SHALL own the authoritative match state and determine the outcome from match events.

The 20-point starting allocation is provisional. The minimum lobby size and team-balance rules, starting locations, respawn delay/location, and whether a replacement player may become Cursed after all active Cursed players are eliminated remain undecided. The match targets 20–40 minutes, but this is not a hard time limit; timeout behavior is undecided.

#### Scenario: Start a fresh match
- **GIVEN** all lobby players are ready and the host starts the match
- **WHEN** the server initializes the match
- **THEN** it creates the seeded world, places the Town Halls in opposite corners, and starts each player's match-scoped skill build

#### Scenario: Reset skills between matches
- **GIVEN** a player earned and spent skill points in a completed match
- **WHEN** the player joins a new match
- **THEN** the previous match's skill progression is reset
- **AND** the player receives the new match's starting allocation

#### Scenario: End a match once
- **GIVEN** a match has reached a defined victory condition
- **WHEN** the server records the result
- **THEN** it ends the match and does not award a second, conflicting result

#### Scenario: Complete a regular match
- **GIVEN** a ready lobby starts a match with no Cursed player active
- **WHEN** players gather resources, strengthen their builds, and contest the world
- **AND** one team destroys the opposing Town Hall
- **THEN** that team wins and the server records the result

#### Scenario: Complete a match with a Cursed threat
- **GIVEN** at least one player has become Cursed
- **WHEN** a Town Hall is destroyed
- **THEN** the match continues while that Town Hall's players remain in play
- **AND** the team without a Town Hall can no longer deposit resources
- **WHEN** either all Cursed are killed or both Town Halls are destroyed
- **THEN** the server applies the corresponding regular-contest or final-hunt victory rule

### Requirement: Skills and match progression

Players SHALL distribute starting skill points and earn additional points by completing tasks. Players SHALL be able to allocate earned points among Health, Foraging, Woodcutting, Mining, Combat, Scouting, and Taming; each skill SHALL have a maximum level of 10. Skill progression SHALL reset between matches.

Health affects maximum health; Foraging affects visible forageables; Woodcutting affects lumber-gathering speed; Mining affects accessible ore; Combat affects damage; Scouting affects normal visibility; and Taming affects taming speed. Playstyles SHOULD involve trade-offs between personal power and contributing to the team base.

An initial allocation of 20 points is proposed, not final. Diminishing rewards or an overall point cap are potential anti-farming measures; their rules are undecided.

#### Scenario: Allocate earned points
- **GIVEN** a player earns a skill point through a task
- **WHEN** the player spends it on a skill below level 10
- **THEN** that skill increases

#### Scenario: Start a new match
- **GIVEN** a player progressed in an earlier match
- **WHEN** a new match begins
- **THEN** the earlier match's skill progression does not carry over

### Requirement: Voluntary Cursed conversion

When enabled, a player SHALL be able to voluntarily become Cursed at the underground chamber at any time before the match ends, subject to host-configured and lobby-size limits. Conversion SHALL be irreversible for that match. The game SHALL warn the player before conversion and SHALL prevent limits that leave a regular team without defenders. A 6v6 match is proposed to allow two Cursed by default; the Cursed are not intended for 1v1. Whether eliminated Cursed players can later be replaced by newly converted players remains undecided.

#### Scenario: Accept the curse
- **GIVEN** a Cursed slot is available and the player can convert
- **WHEN** the player reads the book and accepts the warning
- **THEN** the player joins the Cursed faction and receives its interface and abilities
- **AND** the player leaves their regular team and cannot convert back

#### Scenario: Reject or unavailable conversion
- **GIVEN** a player reaches the Cursed chamber
- **WHEN** the player rejects the warning or the Cursed limit has been reached
- **THEN** the player remains on their regular team

### Requirement: Cursed information and elimination

Cursed players SHALL see all players on their minimap regardless of normal scouting limits. A killed Cursed player SHALL become a ghost for their former team, without global player visibility, and SHALL only assist by sending blessings. If all active Cursed players are killed before the final hunt, the regular contest resumes; if exactly one Town Hall remains, its team SHALL win.

#### Scenario: Cursed eliminated with one Town Hall remaining
- **GIVEN** one Town Hall has been destroyed and at least one Cursed player is active
- **WHEN** the last active Cursed player is killed
- **THEN** the team with the remaining Town Hall wins

#### Scenario: Cursed eliminated with both Town Halls intact
- **GIVEN** both Town Halls are intact and at least one Cursed player is active
- **WHEN** the last active Cursed player is killed
- **THEN** the match continues as a regular team contest

### Requirement: Final hunt

The Cursed SHALL be able to attack and seek to destroy both regular Town Halls. While at least one Cursed player is alive, destruction of one Town Hall SHALL NOT immediately grant a regular-team victory or eliminate that team's players. When both Town Halls are destroyed while at least one Cursed player is alive, the game SHALL start a timed final hunt. If all Cursed are killed before the timer expires, both regular teams SHALL share the win; otherwise the Cursed SHALL win when the timer expires. The timer duration remains undecided. Match-ending events SHALL be evaluated in server order so simultaneous attacks cannot produce multiple winners.

#### Scenario: Regular teams win the final hunt
- **GIVEN** the final hunt is active
- **WHEN** the last Cursed player is killed before time expires
- **THEN** both regular teams share the win

#### Scenario: Cursed win the final hunt
- **GIVEN** the final hunt is active and at least one Cursed player remains alive
- **WHEN** the timer expires
- **THEN** the Cursed win

#### Scenario: Last Cursed is killed as both Town Halls fall
- **GIVEN** both Town Halls are close to destruction and at least one Cursed player is active
- **WHEN** the server processes destruction of the second Town Hall
- **THEN** it starts the final hunt only if a Cursed player is still alive at that point
- **AND** it records only the outcome resulting from the ordered match events
