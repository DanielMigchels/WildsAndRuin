## Purpose

Describe the proposed generated world, exploration opportunities, resource economy, and building.

## ADDED Requirements

### Requirement: Generated map and fairness

Each match SHALL use a generated square world with the two regular Town Halls in opposite corners and SHALL allow a generation seed to be set. Common resources SHOULD be plentiful overall and may vary in placement, but nearby resource nodes SHALL be finite and depletable. Major points of interest SHOULD provide comparable opportunities to both teams without requiring exact symmetry.

#### Scenario: World generation
- **GIVEN** a session with a selected generation seed
- **WHEN** its world is generated
- **THEN** the Town Halls occupy opposite corners and the world contains resources and points of interest

### Requirement: Mountains and forests

The surface SHALL contain mountain ranges that are impassable on the ground and visible as raised terrain, including a ring of mountains that encloses the map. Regular matches SHALL use asymmetric seeded terrain, randomized landmarks, cave mouths and inclines at mountain feet away from the Halls. Validate connectivity after generation and carve passes to repair unreachable objectives. Flight SHALL cross surface mountains. Forests SHALL contain hundreds of trees.

#### Scenario: Walk into a mountain
- **GIVEN** a hero on the surface walks toward a mountain
- **WHEN** the hero reaches its edge
- **THEN** the hero cannot enter the mountain and must take a pass around it

#### Scenario: Chop a tree
- **WHEN** a hero with pack space gathers an ordinary tree, ore, crystal or forageable
- **THEN** one interaction awards resources immediately and removes the node, without a skill point
- **AND** a full pack leaves the node intact

### Requirement: Connected world layers

The same seed SHALL reproduce the same world. Underground chambers SHALL connect through winding tunnels and alternate routes, with minerals but no food nodes. Highlands SHALL be broad plateaus connected by ridges and bridges. Each entrance SHALL have a matching return passage. All landmarks SHALL be reachable. Normal play SHALL show only the active layer. Tutorial routes MAY have fixed waypoints.

#### Scenario: Enter a cave
- **GIVEN** a player approaches a cave entrance on the surface
- **WHEN** the player walks into it
- **THEN** the player enters the underground without a loading screen

### Requirement: Points of interest

World generation SHALL support a mixture of guaranteed, random, and rare points of interest.

#### Scenario: Generate landmarks
- **WHEN** a regular map is generated
- **THEN** it includes a Blacksmith, Overlook, shrine and demon
- **AND** it selects additional locations from the following encounters according to the seed and match rules

- **Overlook:** interact to open a tactical map with layer selection, all living players and team pings. Moving, closing the map or taking damage ends surveillance. Other players can see the observer.
- **Cursed chamber:** contains the book for voluntary conversion.
- **Blacksmith and ancient forge:** the smith offers weapon recipes paid from carried materials or Heavy strike training. The forge uses ore and reveals its user.
- **Underground demon boss:** can be defeated for rewards.
- **Abandoned sawmill:** offers wood that must be carried home.
- **Whispering grove:** offers a choice between a bow with Second wind and a pack filled with wood.
- **Collapsed mine:** can be cleared to reach ore or left blocked to deny an easy route.
- **Sunken shrine:** teaches Sanctuary.
- **Beast's den:** grants a Stalker's knife and Dash and heals living teammates upon victory.
- **Ruined watchtower:** temporarily reveals part of the map and signals its user's location.
- Horses, layer-specific forageables, and an optional spring that blesses a nearby tamed horse.

#### Scenario: Choose a grove reward
- **GIVEN** an unclaimed Whispering grove
- **WHEN** a player chooses the bow and Second wind
- **THEN** the grove's wood alternative is no longer available

### Requirement: Team exploration

The server SHALL remember discovered POIs by team and layer, withhold undiscovered markers and share discoveries with teammates. The atlas SHALL distinguish unseen, visited and currently visible terrain. Surveying heroes SHALL NOT unlock distant POIs.

#### Scenario: Scout a landmark
- **WHEN** a teammate discovers a Blacksmith and leaves its vicinity
- **THEN** the marker remains on that team's atlas without revealing it to the opposition

#### Scenario: Use the overlook
- **GIVEN** a player reaches the overlook
- **WHEN** the player uses its map-wide view
- **THEN** other players can see that the overlook is occupied

### Requirement: Resource gathering and delivery

Players SHALL carry up to 50 combined wood, ore and food. Carried resources SHALL drop when their carrier dies and SHALL be collectible by any player, including teammates. A team without a Town Hall SHALL no longer be able to deposit resources.

#### Scenario: A carrier is defeated
- **GIVEN** a player is carrying resources
- **WHEN** that player dies
- **THEN** the carried resources drop where other players can pick them up

#### Scenario: Deliver gathered resources
- **GIVEN** a player is carrying resources and their Town Hall is intact
- **WHEN** the player reaches the Town Hall and deposits them
- **THEN** those resources become part of the team's shared storage, subject to its capacity

### Requirement: Shared storage and construction

Teams SHALL share 200 storage plus 150 per finished warehouse. Construction consumes stored wood and ore. Connected wood and stone walls SHALL preview the cost and place atomically. Gates admit allies but block enemies. Teams MAY have four damaging turrets including unfinished towers. Large structures take time to activate. Lookouts extend vision; farms grow limited, collectible food.

#### Scenario: Invalid wall line
- **WHEN** any segment overlaps an obstacle or the total cost exceeds storage
- **THEN** no segment is placed or charged

#### Scenario: A warehouse is destroyed
- **GIVEN** a team's resources exceed the capacity remaining after a warehouse is destroyed
- **WHEN** storage capacity is reduced
- **THEN** resources exceeding the new capacity are lost

#### Scenario: Build with shared wood
- **GIVEN** a team has enough wood in shared storage for a building
- **WHEN** any team member places that building
- **THEN** its cost is deducted from the team's shared wood

### Requirement: Workshop production

A Workshop SHALL cost 40 wood and 20 ore. An ally at a finished Workshop MAY order a ram (40 wood, 15 ore, 30 seconds, 600 HP) or catapult (60 wood, 30 ore, 60 seconds, 350 HP). Reserve shared materials and a team slot immediately (two rams and one catapult including orders). Destroying the Workshop cancels its unfinished order. Nearby helpers accelerate production.

#### Scenario: Reserve a siege slot
- **GIVEN** a Workshop is building a catapult
- **WHEN** an ally requests another catapult at a second Workshop
- **THEN** the order is rejected without charging shared resources

### Requirement: Siege operation

Machines SHALL require an allied operator, move slowly on land, take damage and be abandoned on death or dismount. Rams deal 120 damage to adjacent enemy structures every two seconds. Stationary catapults deal 150 structural damage at range 5-14 every five seconds. Neither attacks heroes. Operators cannot use personal attacks, harvest or sprint.

#### Scenario: Crew a siege
- **WHEN** an ally takes control of a finished machine, travels to the enemy Hall and attacks in range
- **THEN** the Hall loses health at the machine's rate, and dismounting stops attacks

### Requirement: Swimming

Players SHALL be able to swim through water, SHALL NOT attack while swimming, and SHALL remain vulnerable to attacks.

#### Scenario: Attacked while swimming
- **GIVEN** a player is swimming
- **WHEN** another player attacks them
- **THEN** the swimmer can be damaged but cannot attack while swimming
