## Purpose

Describe proposed hero combat, progression rewards, the Cursed moveset, and mounted play.

## ADDED Requirements

### Requirement: Directional combat

Players SHALL control movement and combat with the keyboard. WASD SHALL move and face the hero; arrow keys SHALL aim independently. Space SHALL use the basic attack, E SHALL perform the currently available contextual interaction, keys 1–4 SHALL activate equipped special moves, and Tab SHALL show the scoreboard. Basic attacks and special moves SHALL require an attack to connect; facing and positioning SHALL matter. Players SHALL be able to equip up to four special moves and obtain moves and weapons from points of interest.

#### Scenario: Aimed ranged attack
- **GIVEN** a player has a bow equipped
- **WHEN** the player attacks in an aimed direction
- **THEN** a projectile travels in that direction rather than automatically hitting a target

### Requirement: Proposed combat tuning

The combat system SHALL support tuning health, damage, movement speed, weapon intervals, and range. The following values are initial playtest proposals, not final balance requirements. One world unit is approximately a hero's width. Attack interval is the minimum time between attack starts. Range is melee reach or projectile travel distance.

- Regular maximum health: `150 + 15 × Health skill level`.
- Regular damage per hit: `base damage × (1 + 0.05 × Combat skill level)`.
- Starting movement speed: 6 units/s.

| Weapon | Base damage | Interval | Range | Movement speed |
|---|---:|---:|---:|---:|
| Knife | 15 | 0.55 s | 0.8 units | 6.6 units/s |
| Sword | 25 | 0.9 s | 1.3 units | 6 units/s |
| Long axe | 40 | 1.5 s | 1.8 units | 5.4 units/s |
| Bow | 22 | 1.05 s | 8 units | 5.7 units/s |

Swimming slows a hero to 3 units/s. The speeds were raised by half from the first proposal after playtesting, because crossing the world felt slow.

The bow is a proposed interpretation of the original "arching" idea. Bosses and building damage require separate balance.

#### Scenario: Illustrative sword damage
- **GIVEN** a sword with 25 base damage and Combat level 5
- **WHEN** its hit connects without other modifiers
- **THEN** the initial tuning model yields 31.25 damage

### Requirement: Point-of-interest rewards

Special-move menus SHALL show each move's effect, source, cooldown, and requirements. As a proposal, acquired weapons and moves persist through respawns but reset between matches; weapons occupy one weapon slot and do not stack. Since some points of interest are random, their rewards need not be available in every match.

Initial move proposals:

| Move and source | Effect | Cooldown |
|---|---|---:|
| Heavy strike, blacksmith or forge | Close-range hit, 45 base damage | 8 s |
| Sweeping blow, demon boss | Melee swing, 30 base damage to each enemy hit | 10 s |
| Dash, beast's den | Move 4 units in the aimed direction | 8 s |
| Second wind, Whispering grove | Restore 45 health up to maximum; gathering ingredients excludes the grove's base-resource alternative | 18 s |
| Sanctuary, sunken shrine | Heal allies inside a 2-unit-radius zone for 8 health/s for 4 s | 24 s |

Initial weapon proposals use the regular damage formula and their standard weapon type's movement speed:

| Weapon and source | Base damage | Interval | Range |
|---|---:|---:|---:|
| Stalker's knife, beast's den | 18 | 0.65 s | 0.8 units |
| Forged sword, ancient forge using ore | 30 | 1.1 s | 1.3 units |
| Ruin axe, demon boss | 48 | 1.8 s | 1.8 units |
| Grove bow, Whispering grove | 26 | 1.3 s | 8 units |

Crafting costs, skill requirements, and availability are unresolved.

#### Scenario: Reward information
- **GIVEN** a player inspects an available special move
- **WHEN** its details are displayed
- **THEN** the menu shows its effect, source, cooldown, and requirements

### Requirement: Cursed combat kit

Upon conversion, the player's regular weapon and equipped moves SHALL be replaced by Cursed magic. The Cursed SHALL be able to burn trees and fly to the upper layer without an entrance. They SHALL remain attackable in flight and have one life.

The following kit is proposed for playtesting. Maximum health is `350 + 15 × Health skill level`. Spell damage uses the regular Combat skill formula; shields do not scale with Combat.

| Input and move | Effect | Cooldown |
|---|---|---:|
| Space: Ember bolt | Aimed projectile, 30 base damage, 8-unit range | 0.9 s between attacks |
| 1: Fireball | Projectile exploding in a 2-unit radius for 55 base damage | 7 s |
| 2: Inferno | 3-unit-radius area within 8 units, lasting 5 s; 10 base damage/s to enemies; trees exposed for 3 s burn down | 16 s |
| 3: Ashen ward | Absorbs up to 100 damage for 5 s | 18 s |
| 4: Flight | Fly up to 4 s at 7 units/s, crossing terrain | 20 s |

Flight must end at a valid walkable location; behavior if it expires above impassable terrain is unresolved. Fire spread, structure damage, and Cursed interaction with horses also need design.

#### Scenario: Attack a flying Cursed player
- **GIVEN** a Cursed player is flying
- **WHEN** an enemy attack connects
- **THEN** the Cursed player can take damage

### Requirement: Horse taming and mounted combat

Players SHALL be able to tame horses for themselves or teammates, and higher Taming skill SHALL speed taming. Mounted players SHALL be able to fight and SHALL need to dismount to gather, interact with points of interest, or swim.

Proposed starting rules: mounted speed is 9 units/s; a horse has 150 health and can be targeted independently from its rider. A defeated horse cannot be used again and its rider continues on foot. Weapon damage and intervals do not change while mounted. After moving continuously for 2 seconds, the next melee basic attack gains 15 base damage and ends the charge; another charge requires another 2 seconds of continuous movement. Bows do not receive this bonus. The mounted charge uses the regular Combat skill formula.

#### Scenario: Horse defeated
- **GIVEN** a mounted rider and a horse with no health remaining
- **WHEN** the horse is defeated
- **THEN** the rider is dismounted and continues on foot

#### Scenario: Mounted gathering
- **GIVEN** a player is mounted near a resource
- **WHEN** the player wants to gather it
- **THEN** the player must dismount first

#### Scenario: Mounted charge
- **GIVEN** a mounted player has moved continuously for 2 seconds
- **WHEN** their next melee basic attack connects
- **THEN** it gains 15 base damage, modified by Combat skill, and consumes the charge
- **AND** another charge requires a new 2 seconds of continuous movement
