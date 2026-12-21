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

#### Scenario: Find a way up or down
- **GIVEN** a cave mouth, exit, incline or descent that the team has discovered
- **THEN** no tree or resource stands within 6 units of it, and a tall pennant and pulsing ground ring make it visible

#### Scenario: Ore outlasts a crowded match
- **GIVEN** the surface of any seed
- **THEN** it contains ore seams along reachable mountain edges in addition to scattered ore, so twelve miners cannot exhaust it in the first minutes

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

Players SHALL carry up to 50 combined wood, ore, food and crystal. Crystal SHALL be gathered only underground by heroes with Mining 4 or higher. Carried resources SHALL drop when their carrier dies and SHALL be collectible by any player, including teammates. A team without a Town Hall SHALL no longer be able to deposit resources.

#### Scenario: Mine cave crystal
- **GIVEN** a hero with Mining 4 reaches an underground crystal node
- **WHEN** they gather it
- **THEN** crystal is added to its own inventory and shared-storage resource
- **AND** a hero below Mining 4 cannot deplete the node

#### Scenario: A carrier is defeated
- **GIVEN** a player is carrying resources
- **WHEN** that player dies
- **THEN** the carried resources drop where other players can pick them up

#### Scenario: Deliver gathered resources
- **GIVEN** a player is carrying resources and their Town Hall is intact
- **WHEN** the player reaches the Town Hall and deposits them
- **THEN** those resources become part of the team's shared storage, subject to its capacity

### Requirement: Shared storage and construction

Teams SHALL share 200 storage plus 150 per finished warehouse. Construction consumes stored wood, ore and crystal. Connected wood and stone walls SHALL preview the cost and place atomically. Gates admit allies but block enemies. Teams MAY have four damaging turrets including unfinished towers. Large structures take time to activate. Lookouts extend vision; farms grow limited, collectible food.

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

A Workshop SHALL cost 40 wood and 20 ore. An ally at a finished Workshop MAY order a ram (40 wood, 15 ore, 30 seconds, 600 HP). A catapult SHALL require three finished Workshops and cost 180 wood, 100 ore and 40 crystal (75 seconds, 350 HP); no match-clock unlock applies. Reserve shared materials and a team slot immediately (two rams and one catapult including orders). Destroying the Workshop cancels its unfinished order. Nearby helpers accelerate production.

#### Scenario: Reserve a siege slot
- **GIVEN** a Workshop is building a catapult
- **WHEN** an ally requests another catapult at a second Workshop
- **THEN** the order is rejected without charging shared resources

#### Scenario: Catapult requires an established siege base
- **GIVEN** a team has fewer than three finished Workshops or insufficient materials
- **WHEN** an ally orders a catapult
- **THEN** the order is rejected, nothing is charged and the unmet requirement is shown

### Requirement: Siege operation

Machines SHALL require an allied operator, move slowly on land, take damage and be abandoned on death or dismount. Rams deal 120 damage to adjacent enemy structures every two seconds. Stationary catapults deal 150 structural damage at range 5-14 every five seconds. Neither attacks heroes. Operators cannot use personal attacks, harvest or sprint. The operator's HUD and the machine's world label SHALL show its current and maximum health.

#### Scenario: Crew a siege
- **WHEN** an ally takes control of a finished machine, travels to the enemy Hall and attacks in range
- **THEN** the Hall loses health at the machine's rate, and dismounting stops attacks

#### Scenario: Watch a machine take damage
- **GIVEN** an operator controls a ram
- **WHEN** an enemy damages the ram
- **THEN** the operator's HUD shows the lower health on a meter that turns warning-coloured at half and critical at a quarter

### Requirement: Ballista

A team SHALL be able to build up to three ballistae (80 wood, 50 ore, 16 crystal, 20 seconds, 420 HP), each requiring a finished Workshop. A finished ballista SHALL shoot the nearest enemy siege machine within 17 units on its layer every two seconds, preferring catapults: 70 damage to a catapult, 35 to a ram. It never targets heroes or structures and warns the operator of the machine it hits.

#### Scenario: Shoot down artillery
- **GIVEN** an enemy catapult and ram within 17 units of a finished ballista
- **WHEN** the ballista fires
- **THEN** the catapult loses 70 health first and the ram is hit only once no catapult is in range

### Requirement: Houses and grunts

A team with a finished Farm SHALL be able to build houses (35 wood, 10 ore, 12 seconds, 240 HP each) without a team limit. Each finished house SHALL keep one 70 HP grunt that gathers wood and ore it can reach on dry land, preferring nodes near its house and away from the enemy Hall, and delivers it to its Hall without crediting any player. A killed grunt drops its cargo as loot and respawns at its house after 20 seconds; a destroyed house disbands its grunt.

#### Scenario: House needs a farm
- **GIVEN** a team has no finished Farm
- **WHEN** a player tries to build a House
- **THEN** construction is rejected without spending materials

#### Scenario: Expand beyond five houses
- **GIVEN** a team with one finished Farm, five houses and enough materials
- **WHEN** a player places another House on clear ground within reach
- **THEN** the team spends 35 wood and 10 ore and the sixth House gains its own gatherer on completion

#### Scenario: A grunt is killed and replaced
- **GIVEN** a grunt carrying wood
- **WHEN** an enemy or turret kills it
- **THEN** its cargo drops as loot, no reward is granted and a new grunt appears at the house after 20 seconds

#### Scenario: A grunt supplies the Hall
- **GIVEN** a finished house and reachable resources
- **WHEN** the grunt fills its 12-unit pack, favouring a two-to-one wood-to-ore stock
- **THEN** it walks to the Hall and the shared bank grows without awarding skill points

#### Scenario: A grunt walks further instead of idling
- **GIVEN** no wood or ore remains within 30 units of a finished house
- **WHEN** its grunt looks for work
- **THEN** it travels to a farther reachable node and still delivers to the Hall

### Requirement: Gatherers join the fight

When no reachable wood or ore remains, a gatherer SHALL deliver what fits and join the warband. With a finished Barracks, a gatherer still blocked by full storage at march time SHALL also join. It keeps its health, cargo and house slot, counts toward the team cap and waits for a vacancy if the warband is full.

#### Scenario: No more reachable resources
- **GIVEN** a gatherer has cut the last reachable tree and the remaining ore is across water
- **WHEN** it returns to the Hall
- **THEN** it deposits what fits and joins the next march without spawning another gatherer

#### Scenario: Storage remains full
- **GIVEN** a team has a finished Barracks and a gatherer waiting to unload
- **WHEN** the next march starts and the Hall still has no room
- **THEN** the gatherer marches with its load, which remains lootable on death

### Requirement: Barracks and warbands

A team SHALL be able to build one Barracks (120 wood, 60 ore, 20 crystal, 25 seconds, 500 HP), which requires a finished House. With a finished Barracks and a standing Hall, each finished House SHALL train a free 100 HP warrior every 30 seconds, up to 50 living fighters per team with no lifetime limit. Destroying the Barracks stops training but keeps living warriors. The HUD SHALL show the warband size, its cap and the time until the next march.

#### Scenario: Barracks needs a house
- **GIVEN** a team has no finished House
- **WHEN** a player tries to build a Barracks
- **THEN** construction is rejected without spending materials and the missing House is shown

#### Scenario: Houses train warriors
- **GIVEN** a team with a finished Barracks and a finished house
- **WHEN** 30 seconds pass after the later building finishes
- **THEN** a warrior rallies beside the house and the HUD counts it in the warband

#### Scenario: Replenish a full warband
- **GIVEN** the team has reached 50 living fighters
- **WHEN** a fighter dies
- **THEN** the team can fill the vacant slot without exceeding 50 fighters

### Requirement: Warband marches

Warriors SHALL rally beside their house and fight enemies within 6 units that come within 10 units of it. Every 60 seconds, all rallying warriors SHALL march on the enemy Hall together and the feed announces it. Marching warriors fight enemy heroes, grunts and machines within 6 units and break enemy structures in their way, but attack only the Hall within 8 units of it. Warriors deal 12 damage per second, pass allied gates and never swim.

#### Scenario: A warband marches on the enemy Hall
- **GIVEN** a team with a rallying warrior
- **WHEN** the next 60-second march begins
- **THEN** the warrior leaves for the enemy Hall with its warband, the feed announces the march and an undefended Hall loses health

#### Scenario: Rival warbands clash
- **GIVEN** both teams have rallying warriors
- **WHEN** both warbands march at the same time
- **THEN** they fight each other in the field before either reaches a Hall

### Requirement: Swimming

Players SHALL be able to swim through water, SHALL NOT attack while swimming, and SHALL remain vulnerable to attacks.

#### Scenario: Attacked while swimming
- **GIVEN** a player is swimming
- **WHEN** another player attacks them
- **THEN** the swimmer can be damaged but cannot attack while swimming
