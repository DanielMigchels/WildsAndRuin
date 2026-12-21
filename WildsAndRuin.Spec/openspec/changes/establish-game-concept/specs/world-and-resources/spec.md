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

The surface SHALL contain mountain ranges that are impassable on the ground and visible as raised terrain, including a ring of mountains that encloses the map. Mountains SHALL stand at the foot of the cave and the incline that lead to other layers. Generation SHALL carve passes so that every surface point of interest and both Town Halls remain reachable on foot, and SHALL keep the areas around Town Halls and points of interest clear. Flight SHALL cross surface mountains. Forests SHALL be dense, hundreds of trees per match, and trees SHALL visibly shrink as they are chopped, fall when depleted, and award a skill point when depleted.

#### Scenario: Walk into a mountain
- **GIVEN** a hero on the surface walks toward a mountain
- **WHEN** the hero reaches its edge
- **THEN** the hero cannot enter the mountain and must take a pass around it

#### Scenario: Chop a tree
- **GIVEN** a tree with several chops remaining
- **WHEN** a hero chops it
- **THEN** the tree shrinks, and after the last chop it falls and is removed

### Requirement: Connected world layers

The world SHALL contain a natural surface, an underground network entered through caves without a loading screen, and an elevated layer reached through natural inclines. Pathways SHALL make the underground and elevated points of interest accessible. The Cursed may also reach the upper layer by flight.

#### Scenario: Enter a cave
- **GIVEN** a player approaches a cave entrance on the surface
- **WHEN** the player walks into it
- **THEN** the player enters the underground without a loading screen

### Requirement: Points of interest

World generation SHALL support a mixture of guaranteed, random, and rare points of interest. Specific guarantees and rarity remain undecided. The following are proposed:

- **Overlook:** reveals the map and player locations; other players can see someone using it.
- **Cursed chamber:** contains the book for voluntary conversion.
- **Blacksmith and ancient forge:** provide special weapons or moves; forge crafting uses ore and reveals its user.
- **Underground demon boss:** can be defeated for rewards.
- **Abandoned sawmill:** offers wood that must be carried home.
- **Whispering grove:** offers a choice between personal ability ingredients and resources for the base.
- **Collapsed mine:** can be cleared to reach ore or left blocked to deny an easy route.
- **Sunken shrine:** offers a blessing across water.
- **Beast's den:** offers rewards for defeating a creature, potentially including a team-wide reward.
- **Ruined watchtower:** temporarily reveals part of the map and signals its user's location.
- Horses, layer-specific forageables, and a possible magical lake that buffs horses.

#### Scenario: Use the overlook
- **GIVEN** a player reaches the overlook
- **WHEN** the player uses its map-wide view
- **THEN** other players can see that the overlook is occupied

#### Scenario: Choose a grove reward
- **GIVEN** an unclaimed Whispering grove
- **WHEN** a player gathers ingredients for its personal ability
- **THEN** the grove's base-resource alternative is no longer available

### Requirement: Resource gathering and delivery

Players SHALL gather resources through woodcutting, mining, and foraging and carry them to their Town Hall. Carried resources SHALL drop when their carrier dies and SHALL be collectible by any player, including teammates. A team without a Town Hall SHALL no longer be able to deposit resources. Carry limits, mounted carrying, and how much of a dropped load is recovered remain undecided.

#### Scenario: A carrier is defeated
- **GIVEN** a player is carrying resources
- **WHEN** that player dies
- **THEN** the carried resources drop where other players can pick them up

#### Scenario: Deliver gathered resources
- **GIVEN** a player is carrying resources and their Town Hall is intact
- **WHEN** the player reaches the Town Hall and deposits them
- **THEN** those resources become part of the team's shared storage, subject to its capacity

### Requirement: Shared storage and construction

Deposited resources SHALL be shared by the team and limited by storage capacity. Any team member SHALL be able to place buildings using wood from the team's Town Hall storage. Warehouses SHALL increase capacity. When warehouse destruction reduces capacity below stored resources, the excess SHALL be lost. Barricades and turrets are also proposed buildings. Building costs, placement restrictions, construction time, structure health, and how non-wood resources are spent remain undecided.

#### Scenario: A warehouse is destroyed
- **GIVEN** a team's resources exceed the capacity remaining after a warehouse is destroyed
- **WHEN** storage capacity is reduced
- **THEN** resources exceeding the new capacity are lost

#### Scenario: Build with shared wood
- **GIVEN** a team has enough wood in shared storage for a building
- **WHEN** any team member places that building
- **THEN** its cost is deducted from the team's shared wood

### Requirement: Swimming

Players SHALL be able to swim through water, SHALL NOT attack while swimming, and SHALL remain vulnerable to attacks.

#### Scenario: Attacked while swimming
- **GIVEN** a player is swimming
- **WHEN** another player attacks them
- **THEN** the swimmer can be damaged but cannot attack while swimming
