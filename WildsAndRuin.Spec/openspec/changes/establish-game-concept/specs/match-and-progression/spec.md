## Purpose

Describe the proposed lobby, team match, skill progression, and Cursed faction rules.

## ADDED Requirements

### Requirement: Lobby and teams

The game SHALL support online Blue and Yellow teams of up to six each. Players join by ID and chosen name without an account, list or create games, chat, adjust personal settings and ready up. The creator SHALL control the seed, teams, bots and match start. Starting requires all humans to be ready, but not opponents or humans on both teams.

#### Scenario: Players ready up
- **GIVEN** a lobby with players assigned to teams and required settings selected
- **WHEN** all players are ready
- **THEN** the host can start the match
- **AND** the server creates the match world using the selected seed

#### Scenario: Start alone
- **GIVEN** a lobby containing only the host
- **WHEN** the host is ready and starts the match
- **THEN** the match begins without opponents so that mechanics can be tested

### Requirement: Hero and team objectives

Each player SHALL control one hero. Regular players SHALL be able to gather, build, explore, fight other players, and pursue team objectives. Regular players SHALL respawn after eight seconds at their original Hall; teams whose Town Hall has been destroyed SHALL not be able to deposit resources.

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

### Requirement: Practice bots

The host SHALL be able to add and remove server-controlled bots within the team limits. Bots are always ready, follow human gameplay rules, and SHALL NOT become Cursed. They gather and deliver resources, build storage, fight visible foes, retreat to heal, raid after the opening minutes and hunt during the final hunt. Matches require at least one human.

#### Scenario: Practice against bots
- **GIVEN** the host adds bots to either team
- **WHEN** the host readies and starts
- **THEN** the bots play their team's role with the same skills, weapons, and movement rules as a human

### Requirement: Coordinated assaults

Bots SHALL divide gathering, defense and assault duties, collect wood and ore, build Workshops, craft and operate siege machines, escort operators and regroup for repeated assaults. A lone bot SHALL combine gathering, production and assault duties. Committed attackers SHALL prioritize structures over chasing distant players.

#### Scenario: Break the 6v6 stalemate
- **GIVEN** an idle host and eleven bots split evenly on seeds 7, 135 and 2024
- **WHEN** each simulation runs for up to 40 minutes
- **THEN** a siege machine participates, a Hall takes damage and the match reaches a victory, not merely a kill threshold

### Requirement: Bot warbands

Once their siege starts, the enemy builds a Barracks, or a base has 150 wood and 70 ore after ten minutes, bots SHALL build a Farm, houses and a Barracks and fetch its crystal. Bots SHALL leave room for the Barracks, walk to a free building spot when none is within reach, and keep a route from their Hall to the enemy Hall.

#### Scenario: Bots raise a warband without sealing their base
- **GIVEN** a bot team whose storage is full after ten minutes
- **WHEN** its bots fortify the base
- **THEN** they build a Farm, houses and a Barracks while a walkable route from their Hall to the enemy Hall remains

#### Scenario: Break the 4v4 stalemate
- **GIVEN** an idle host and seven bots split evenly on seed 135
- **WHEN** the match runs for up to 40 minutes
- **THEN** rival warbands meet in melee and one team destroys the opposing Hall

### Requirement: Match lifecycle

A match SHALL progress from lobby readiness to world creation, play and exactly one server-determined result. Each player SHALL start with a fresh build, all skills at 0 and 20 points. Players MAY pre-allocate in the lobby; unspent points carry into play and can be spent at any time.

The match targets 20–40 minutes, not a hard time limit.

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

Skills SHALL reset each match and cap at 10. Health raises maximum HP, Combat raises damage, Scouting extends vision and Taming speeds taming. Foraging, Woodcutting and Mining raise yield every two levels; Foraging and Mining also unlock resources. The server SHALL award one point per 12 units delivered or spent on personal crafting, retaining partial progress. Spending shared stock earns no duplicate credit.

#### Scenario: Spend points while awaiting respawn
- **WHEN** a defeated regular hero upgrades Health
- **THEN** the skill increases without reviving the hero or shortening the respawn delay
- **AND** the new maximum applies at respawn

#### Scenario: Allocate earned points
- **GIVEN** a player earns a skill point through a task
- **WHEN** the player spends it on a skill below level 10
- **THEN** that skill increases

#### Scenario: Start a new match
- **GIVEN** a player progressed in an earlier match
- **WHEN** a new match begins
- **THEN** the earlier match's skill progression does not carry over

### Requirement: Voluntary Cursed conversion

Before match end, a player MAY accept an irreversible conversion at the underground chamber after a warning. The server SHALL allow at most two conversions per match, none in a duel, and leave at least one defender per team. Death does not free a slot; the first Cursed death closes conversion for the rest of the match.

#### Scenario: Accept the curse
- **GIVEN** a Cursed slot is available and the player can convert
- **WHEN** the player reads the book and accepts the warning
- **THEN** the player joins the Cursed faction and receives its interface and abilities
- **AND** the player leaves their regular team and cannot convert back

#### Scenario: Reject or unavailable conversion
- **GIVEN** a player reaches the Cursed chamber
- **WHEN** the player rejects the warning, the server-fixed limit has been reached, or the book is closed after a Cursed death
- **THEN** the player remains on their regular team

### Requirement: Hidden faction

Outside tutorial chapter 3 the game SHALL NOT use the word "Cursed" in the lobby, HUD, scoreboard, atlas, book dialog, feed or results, mark the book on the atlas or minimap, or disclose the limit. The tutorial introduces the mechanic by name.

#### Scenario: Announce a betrayal
- **WHEN** a player converts in a regular match
- **THEN** the feed announces "has betrayed their team!" and the scoreboard uses "Betrayer"
- **AND** a final-hunt victory for this faction reads "Betrayers win"

### Requirement: Cursed information and elimination

Cursed players SHALL see all players on their minimap regardless of normal scouting limits. A killed Cursed player SHALL respawn as a regular hero of their former team and SHALL close the book for every player for the remainder of the match. If all active Cursed players are killed before the final hunt, the regular contest resumes; if exactly one Town Hall remains, its team SHALL win.

#### Scenario: Cursed eliminated with one Town Hall remaining
- **GIVEN** one Town Hall has been destroyed and at least one Cursed player is active
- **WHEN** the last active Cursed player is killed
- **THEN** the team with the remaining Town Hall wins

#### Scenario: Cursed eliminated with both Town Halls intact
- **GIVEN** both Town Halls are intact and at least one Cursed player is active
- **WHEN** the last active Cursed player is killed
- **THEN** the match continues as a regular team contest

### Requirement: Final hunt

The Cursed MAY attack both Town Halls. While any Cursed player lives, the first Hall falling SHALL NOT end the match or eliminate its team. The second Hall falling SHALL start a 90-second final hunt. Both regular teams win together if they defeat all Cursed before expiry; otherwise the Cursed win. The server SHALL resolve events in order to prevent conflicting results.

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
