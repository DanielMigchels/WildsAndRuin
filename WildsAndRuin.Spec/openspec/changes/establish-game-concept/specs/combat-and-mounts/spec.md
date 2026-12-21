## Purpose

Describe proposed hero combat, progression rewards, the Cursed moveset, and mounted play.

## ADDED Requirements

### Requirement: Directional combat

Players SHALL move and face with WASD, aim independently with arrows, attack with Space, interact with E, trigger up to four equipped special moves with 1–4 and show scores with Tab. An attack SHALL connect to deal damage. Facing and position matter. Points of interest grant weapons and moves.

#### Scenario: Aimed ranged attack
- **GIVEN** a player has a bow equipped
- **WHEN** the player attacks in an aimed direction
- **THEN** a projectile travels in that direction rather than automatically hitting a target

### Requirement: Proposed combat tuning

The combat system SHALL support tuning health, damage, movement speed, weapon intervals, and range. One world unit is approximately a hero's width. Attack interval is the minimum time between attack starts. Range is melee reach or projectile travel distance.

#### Scenario: Equip a regular weapon
- **WHEN** a regular hero equips a weapon
- **THEN** the playtest defaults below apply before temporary effects

- Regular maximum health: `150 + 15 × Health skill level`.
- Regular damage per hit: `base damage × (1 + 0.05 × Combat skill level)`.
- Starting movement speed: 6 units/s.

| Weapon | Base damage | Interval | Range | Movement speed |
|---|---:|---:|---:|---:|
| Knife | 12 | 0.30 s | 0.8 units | 6 units/s |
| Sword | 24 | 0.55 s | 1.3 units | 6 units/s |
| Long axe | 48 | 1.15 s | 1.8 units | 5.4 units/s |
| Bow | 22 | 0.8 s | 8 units | 5.7 units/s |

Swimming slows a hero to 3 units/s. The speeds were raised by half from the first proposal after playtesting, because crossing the world felt slow.

#### Scenario: Illustrative sword damage
- **GIVEN** a sword with 24 base damage and Combat level 5
- **WHEN** its hit connects without other modifiers
- **THEN** the initial tuning model yields 30 damage

### Requirement: Attack rhythm and sprint

Heroes SHALL start with only a knife. Held and tapped basic attacks SHALL follow animated weapon recovery without countdowns. Special moves retain cooldowns. Shift SHALL sprint on foot at 135% speed, spending 20 of 100 stamina per second. After a second without sprinting recover 15 per second. Exhaustion requires 20 stamina to resume. Attacking, swimming, riding, operating siege equipment and flight prevent sprinting.

#### Scenario: Chase an opponent
- **WHEN** a moving player sprints then attacks
- **THEN** the sprint stops and repeated attacks respect the weapon's recovery

### Requirement: Point-of-interest rewards

Special-move menus SHALL show each move's effect, source, cooldown, and requirements. Acquired weapons and moves persist through respawns but reset between matches; weapons occupy one weapon slot and do not stack. Since some points of interest are random, their rewards need not be available in every match.

#### Scenario: Reward information
- **WHEN** a player inspects an available special move
- **THEN** the menu shows its effect, source, cooldown, and requirements using these playtest defaults

| Move and source | Effect | Cooldown |
|---|---|---:|
| Heavy strike, blacksmith or forge | Close-range hit, 45 base damage | 8 s |
| Sweeping blow, demon boss | Melee swing, 30 base damage to each enemy hit | 10 s |
| Dash, beast's den | Move 4 units in the aimed direction | 8 s |
| Second wind, Whispering grove | Restore 45 health up to maximum; choosing this reward excludes the grove's wood alternative | 18 s |
| Sanctuary, sunken shrine | Heal allies inside a 2-unit-radius zone for 8 health/s for 4 s | 24 s |

#### Scenario: Equip a reward weapon
- **WHEN** a hero equips a reward weapon
- **THEN** it uses the regular damage formula and its standard weapon type's speed, except the Stalker's knife (6.6 units/s)

| Weapon and source | Base damage | Interval | Range |
|---|---:|---:|---:|
| Stalker's knife, beast's den | 18 | 0.35 s | 0.8 units |
| Forged sword, ancient forge using ore | 30 | 0.6 s | 1.3 units |
| Ruin axe, demon boss | 56 | 1.2 s | 1.8 units |
| Grove bow, Whispering grove | 26 | 0.8 s | 8 units |

### Requirement: Personal crafting

The Blacksmith SHALL offer free Heavy strike training and personal recipes: sword (2 wood, 6 ore), long axe (6 wood, 10 ore) or bow (10 wood, 2 ore). The forge consumes four carried ore. Duplicate weapons cannot be bought again.

#### Scenario: Craft a bow
- **GIVEN** a hero carrying 10 wood and 2 ore at the Blacksmith
- **WHEN** the hero selects a bow for the first time
- **THEN** the hero equips the bow and spends those materials without drawing from team storage

### Requirement: Cursed combat kit

Upon conversion, the player's regular weapon and equipped moves SHALL be replaced by overwhelming Cursed magic. The Cursed SHALL burn trees, fly to the upper layer without an entrance, remain attackable in flight and heal from damage dealt. A fallen Cursed player SHALL respawn as a regular hero of their original team, and the book SHALL close to all players for the rest of the match.

#### Scenario: Receive the magic kit
- **WHEN** a player converts
- **THEN** maximum health is `1000 + 50 × Health skill level` and these playtest defaults apply
- **AND** spell damage uses the regular Combat skill formula; shields do not scale with Combat

| Input and move | Effect | Cooldown |
|---|---|---:|
| Space: Ember bolt | Aimed projectile, 70 base damage, 11-unit range | 0.4 s between attacks |
| 1: Fireball | Projectile exploding in a 2.5-unit radius for 180 base damage | 4 s |
| 2: Inferno | 4-unit-radius area within 8 units, lasting 5 s; 60 base damage/s to enemies; trees exposed for 3 s burn down | 10 s |
| 3: Ashen ward | Absorbs up to 400 damage for 6 s | 12 s |
| 4: Flight | Fly up to 5 s at 9 units/s, crossing terrain | 12 s |

#### Scenario: Cursed damage against structures
- **GIVEN** a Cursed player hits a structure
- **THEN** only 25% of the spell's damage applies, so Hall sieges keep their pace
- **AND** hits on heroes and grunts heal the Cursed player for 30% of the damage dealt

#### Scenario: A Cursed player falls
- **WHEN** a Cursed player is killed
- **THEN** they respawn after the normal delay as a regular hero of their original team, with their former weapon and moves restored
- **AND** no player can convert again in this match

#### Scenario: Flight ends over impassable terrain
- **WHEN** flight expires above an obstacle
- **THEN** the hero returns to the last valid landing position

#### Scenario: Attack a flying Cursed player
- **GIVEN** a Cursed player is flying
- **WHEN** an enemy attack connects
- **THEN** the Cursed player can take damage

### Requirement: Horse taming and mounted combat

Players SHALL tame horses for themselves or teammates, faster with higher Taming. Mounted players move at 9 units/s and fight at normal weapon damage and intervals, but SHALL dismount to gather, use points of interest or swim. Horses have 150 HP and can be targeted independently. A two-second continuous ride charges one basic melee hit, not ranged attacks.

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
