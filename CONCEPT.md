# Wilds and Ruin

## Game overview

An accessible online multiplayer game with 20–40 minute rounds, combining MOBA and RTS elements in a medieval fantasy setting.

The game is intended to be played with friends over the internet, ideally in a web browser across operating systems. A 3D world viewed from an overhead camera is the preferred direction.

The game should feel satisfying to play, with colorful visuals, expressive animations and particle effects, satisfying sound effects, and music that responds to what is happening on screen.

The world should feel like untamed nature. Buildings should look like structures built from wood and other natural materials.

## Match concept

- Two regular teams: Blue and Yellow.
- A third faction, the Cursed, is Black and Red.
- Players can die and respawn multiple times during a match.
- The regular teams defend their Town Halls and try to destroy the enemy Town Hall.
- Without an active Cursed threat, a regular team wins by destroying the opposing team’s Town Hall.
- While the Cursed are active, destroying the opposing Town Hall does not immediately grant a regular-team victory; the Cursed threat must be resolved first.
- If both Town Halls are destroyed while the Cursed are active, a timed final hunt begins.
- When the Cursed are active, destroying a Town Hall does not eliminate its players. They keep fighting until a victory condition is met.
- A team without a Town Hall can no longer deposit resources. Where its players respawn remains undecided.
- Matches support up to 6v6 for now.

## Player role and match flow

Each player controls a single hero. During a match, players choose how to spend their time and how to help their team. Possible activities include gathering resources, building up the Town Hall, collecting upgrades, defeating bosses, fighting other players, and attacking the enemy Town Hall.

These choices involve trade-offs. A player can focus on becoming stronger, but spend less time helping their Town Hall. Or they can focus on the team’s base and objectives, while falling behind in personal power. The goal is a rock-paper-scissors-like balance where different priorities can counter one another, rather than one strategy always being best. The specific counters still need to be designed.

### Fair play and screen sizes

The game should be fair across aspect ratios. Ultrawide screens should provide as little advantage as possible, and zooming out should not offer a competitive benefit.

## First launch and menus

- No account should be required. Give each player a user ID and let them choose an in-game name.
- A loading screen is fine if it helps load assets and ensure the game runs smoothly.
- Once loading is complete, show a menu set in a randomly generated world, with cinematic camera views across the landscape.
- The first menu option is **Tutorial**.
- The second option, **Start Playing**, should be larger and highlighted in green.
- Include local settings for performance and separate music and sound-effect volume controls.
- Show player stats, such as K/D ratio and games won.

## Tutorial

The tutorial is divided into chapters. Players can choose a chapter, which opens a randomly generated world and a text box explaining what to do.

## Starting a game

Starting a game opens a lobby with a list of joinable sessions and an option to create a new one.

- The player who creates a session is the host and controls its settings.
- The host can move players between teams.
- Joined players can adjust a limited set of basic game options.
- Players can chat and ready up. The match can start once everyone is ready.
- At the start of a match, players distribute 20 skill points among their skills. This starting amount is a proposal and may need balancing.

### Skills

Players earn skill points by completing tasks and can spend them on any of their skills. A player's build is flexible and reflects their playstyle. Investing in resource-gathering skills can help the team collect resources and strengthen its base. Investing more in personal combat power means contributing less to gathering, so those players may need to take a more direct role in defending the team. Skill progression resets between matches.

To discourage endlessly farming safe tasks, consider diminishing skill-point rewards or an overall point cap. Finite nearby resources and storage limits also constrain gathering. The exact balancing is still to be decided.

| Skill | Effect |
|---|---|
| Health | Increases maximum health. |
| Foraging | Determines which types of forageables are visible in the world. |
| Woodcutting | Increases the speed of gathering lumber. |
| Mining | Determines which types of ore the player can mine. |
| Combat | Increases the damage the player deals. |
| Scouting (working name) | Increases how far the player can normally see, outside privileged views such as the overlook and Cursed minimap. |
| Taming | Increases the speed of taming horses for the player or their teammates. |

Each skill has a maximum level of 10.

## The world

Each match takes place in a procedurally generated world. Players should be able to set the generation seed.

The map is a large square, with the regular teams’ Town Halls in opposite corners. Teams must protect their own Town Hall and destroy the enemy’s.

### Map generation

World generation should:

- Place points of interest.
- Create pathways through the underground and upper layers so players can reach their points of interest.
- Distribute common resources generously. Their exact locations can vary between matches to add variety and challenge.
- Place major points of interest fairly so neither team has a nearby, high-value advantage. Exact symmetry is not required, but both teams should have comparable opportunities.
- Place water, trees, forageables, and ore deposits.

### Map layers

The world has three layers:

1. **Main layer:** The natural surface of the world.
2. **Underground layer:** A network of paths and chambers. Players enter it through caves in the main layer, without a loading screen.
3. **Upper layer:** Mountain tops and elevated paths. Players reach it by following natural inclines. The Cursed can also reach it using a flying spell.

### Points of interest

Some points of interest appear in every match; others are randomly generated or rare. Which are guaranteed and their rarity remain to be decided. Major points of interest should still be placed fairly for both teams.

Possible points of interest include:

- An overlook on the upper layer, with a view of the entire map and player locations. Other players can see when someone is on the overlook, making its information advantage come at the cost of exposure.
- A chamber in the mines where a player can become Cursed.
- A blacksmith on the main layer who can provide special weapons.
- A demon boss in the underground layer that players can defeat for a reward.
- Forageable loot that changes across all layers.
- Horses that players can tame.
- A possible magical lake where horses can drink to gain a buff.
- **Abandoned sawmill:** A stockpile of wood gives a team a head start, but the lumber must still be carried home. Players can choose between smaller trips and risking a larger haul.
- **Ancient forge:** Players bring ore to craft a powerful weapon, but the forge's fire reveals that someone is using it.
- **Whispering grove:** Players can gather rare ingredients for a personal ability or harvest the grove for resources that help their base. Choosing one removes the other opportunity.
- **Collapsed mine:** Players can clear an entrance together to reach valuable ore, or leave it blocked to deny enemies an easy route.
- **Sunken shrine:** A powerful blessing lies across dangerous water, where swimmers cannot defend themselves.
- **Beast's den:** Defeating a creature grants a team-wide reward, but the fight leaves players exposed and away from their Town Hall.
- **Ruined watchtower:** Players can temporarily reveal part of the map, but the tower's signal reveals their location. Unlike the overlook, it provides limited information rather than revealing every player.

## Gameplay systems

### Combat and weapons

These numbers are starting points for playtesting, not final balance. Players move and aim with the keyboard, use a basic attack with their equipped weapon, and can equip up to four special moves. Attacks must connect with a target; facing and positioning matter.

#### Health and damage

- **Maximum health:** `150 + 15 × Health skill level`. At levels 0, 5, and 10, this gives 150, 225, and 300 health.
- **Damage per hit:** `base damage × (1 + 0.05 × Combat skill level)`. Combat levels 0, 5, and 10 therefore deal 100%, 125%, and 150% of base damage.
- The damage formula applies to regular weapon attacks and damaging special moves. Cursed abilities have their own proposed values below; bosses and damage to buildings need separate balancing.

For example, a sword hit has 25 base damage. At Combat level 5, it deals 31.25 damage; five such hits defeat a player with 150 health, assuming no healing or other modifiers.

#### Weapons

One world unit is approximately one hero's width. A regular hero's starting movement speed is **4 units per second**. Attack interval is the minimum time between starting basic attacks; range is the maximum reach of a melee attack or distance traveled by a projectile.

| Weapon | Base damage | Attack interval | Range | Movement speed | Role |
|---|---:|---:|---:|---:|---|
| Knife | 15 | 0.55 s | 0.8 units | 4.4 units/s | Fast movement and attacks, but very short reach. |
| Sword | 25 | 0.9 s | 1.3 units | 4 units/s | Balanced reach, speed, and damage. |
| Long axe | 40 | 1.5 s | 1.8 units | 3.6 units/s | Strong, long-reaching hits, but slower movement and attacks. |
| Bow | 22 | 1.05 s | 8 units | 3.8 units/s | Ranged projectile attacks with lower sustained damage; requires aim. |

The bow is a proposed interpretation of the original "arching" idea. Melee attacks strike in the aimed direction; bow projectiles travel toward the aimed direction rather than automatically hitting a target.

#### Special moves

Special moves are found at locations or points of interest, and some may require certain skill levels. A menu should show each move's effect, source, cooldown, and requirements. As a starting proposal, unlocked moves and acquired weapons stay with the player through respawns but reset between matches. A player equips up to four moves, replacing one to make room for another.

| Move | Source | Effect | Cooldown |
|---|---|---|---:|
| Heavy strike | Blacksmith or ancient forge | A close-range hit with 45 base damage. | 8 s |
| Sweeping blow | Underground demon boss | A melee swing with 30 base damage to each enemy hit. | 10 s |
| Dash | Beast's den | Move 4 units in the aimed direction. | 8 s |
| Second wind | Whispering grove | Restore 45 health, up to maximum health. Gathering its ingredients means giving up the grove's base resources. | 18 s |
| Sanctuary | Sunken shrine | Create a 2-unit-radius zone for 4 s that heals allied players inside it for 8 health per second. | 24 s |

These are individual rewards; the beast's den may also grant a separate team-wide reward. Since some locations are random or rare, their specific moves will not be available in every match. Exact requirements, availability, and team-wide rewards need playtesting.

#### Point-of-interest weapons

These proposed alternatives occupy the player's weapon slot rather than stacking with the standard weapon. They use the normal Combat skill damage formula and keep the movement speeds of their standard weapon types. Their location and crafting costs are starting ideas:

| Weapon | Source | Base damage | Attack interval | Range | Trade-off |
|---|---|---:|---:|---:|---|
| Stalker's knife | Beast's den | 18 | 0.65 s | 0.8 units | Stronger individual hits than the knife, but slower attacks. |
| Forged sword | Ancient forge, using ore | 30 | 1.1 s | 1.3 units | Harder hits than the sword, but slower attacks. Using the forge reveals the player. |
| Ruin axe | Underground demon boss | 48 | 1.8 s | 1.8 units | Heavy hits, but a long interval between attacks. |
| Grove bow | Whispering grove | 26 | 1.3 s | 8 units | Higher damage per arrow, but slower shots; obtaining it competes with harvesting the grove for base resources. |

Exact attack animations and hit areas, crafting costs, skill requirements, friendly fire, respawn timing, armor, and building damage are still to be decided.

### Horses

Players can find and tame horses for themselves or their teammates. Higher Taming skill speeds up taming. A magical lake that buffs horses is another possibility.

Mounted combat should make horses useful for travel, scouting, and hit-and-run attacks without replacing on-foot fighting. Proposed starting rules:

- A mounted hero moves at **6 units per second**, regardless of equipped weapon, and can attack with their weapon. Weapon damage and attack intervals stay unchanged.
- A horse has **150 health** and can be targeted separately from its rider. If the horse is defeated, the rider is dismounted and continues on foot. The horse cannot be used again.
- Players can mount or dismount with the contextual interaction key. They must dismount to gather resources, interact with points of interest, or swim.
- **Mounted charge:** After moving continuously for 2 seconds, the rider's next melee basic attack deals **15 extra base damage** and ends the charge. The bonus uses the normal Combat skill formula and cannot be triggered again until the rider has moved continuously for another 2 seconds. It does not apply to bow attacks.

Turning, terrain restrictions, horse recovery, and the magical lake's buff still need to be designed.

### Resources and building

Players gather resources through woodcutting, mining, and foraging, then carry them back to their Town Hall. When a player dies while carrying resources, those resources drop and anyone, including teammates, can pick them up. Nearby resources can be depleted.

Resources deposited at the Town Hall are shared by the team and subject to a storage cap. Building warehouses increases the team's storage capacity. If warehouses are destroyed and the remaining storage cannot hold all the team's resources, the excess is lost.

Any player on a team can build using wood from their Town Hall's shared storage. Building should be simple: players place a structure and it appears in the world. Buildings could include barricades, turrets, and warehouses.

### Water

Players can swim through water, but cannot attack while swimming. They can still be attacked, making swimming risky.

## The Cursed

Becoming Cursed means betraying the regular team and fighting for the Cursed faction. Any player can choose to become Cursed at any time, up to a limit based on lobby size and configurable by the host. A 6v6 match allows two Cursed by default; the Cursed are not suited to a 1v1 match. Limits should prevent either regular team from being left without defenders.

Players become Cursed by reading a book at a sinister, black-and-red point of interest in a cave and accepting the change. Before accepting, show a warning explaining what will change. The player’s interface then turns red, and they can see everyone on the minimap. This deliberately overrides normal scouting limitations: other players cannot hide their locations from the Cursed.

Cursed players become formidable fire-wielding sorcerers with powerful magic. They can burn trees and use a flying spell to reach the upper layer without an entrance.

### Cursed moveset

The following is a first-pass kit for playtesting. Becoming Cursed replaces the player's regular weapon and equipped moves with this kit. Their Health skill still applies, but their proposed maximum health becomes `350 + 15 × Health skill level`. Cursed spell damage uses the normal Combat skill damage formula; shields do not scale with Combat. The Cursed remain vulnerable to attacks during flight and have only one life.

| Input | Move | Effect | Cooldown |
|---|---|---|---:|
| Space | Ember bolt | Aimed projectile dealing 30 base damage, with an 8-unit range. | 0.9 s between attacks |
| 1 | Fireball | Aimed projectile exploding within a 2-unit radius for 55 base damage to enemies. | 7 s |
| 2 | Inferno | Create a 3-unit-radius burning area at a chosen point within 8 units for 5 s; enemies inside take 10 base damage each second. Trees exposed to it for 3 seconds burn down. | 16 s |
| 3 | Ashen ward | Gain a shield that absorbs up to 100 damage for 5 s. | 18 s |
| 4 | Flight | Fly for up to 4 s at 7 units per second, crossing terrain and reaching the upper layer without an entrance. | 20 s |

Flight must end at a valid walkable location; if the spell expires over impassable terrain, its landing behavior needs to be defined. Fire spread, damage to structures, and how the Cursed interact with horses also need balancing.

The regular players must hunt the Cursed. If all active Cursed players are killed before the final hunt begins, the match continues in its regular form; if one Town Hall has already fallen, the team with the remaining Town Hall wins. A player who is killed after becoming Cursed becomes a ghost supporting their former team. Ghosts cannot see everyone's location and can only help by sending blessings to players.

### Final hunt

When both Town Halls are destroyed while the Cursed are active, both regular teams have a short time to kill all remaining Cursed players. If they succeed before time runs out, both regular teams share the win. Teams may choose to cooperate toward this outcome, but the Cursed should be difficult to defeat. If time runs out first, the Cursed win. The timer's duration still needs to be decided.

## Controls and accessibility

- **WASD:** Move and face the direction of movement.
- **Arrow keys:** Aim independently of movement.
- **Space:** Perform a basic attack.
- **E:** Perform a contextual interaction, such as gathering, mining, or opening the book. Show the available action on screen.
- **1–4:** Use special moves.
- **Tab:** Show the scoreboard.
- Use the keyboard for combat and movement; use the mouse for placing buildings and managing menus.

Controls should be remappable. Test whether aiming with the arrow keys while using special moves feels comfortable.

An accessibility mode should show small contextual pop-ups explaining what to do during each phase of the game. It can also point out nearby options and suggest actions. Players can turn it off in the round settings or global UI settings.

## Technical direction

Game state should be managed by the backend, including player inventories. Keep as little game state on the client as possible, and have the backend check for cheating.

Use a C#/.NET multiplayer server for internet play, with a browser-based client if practical. The server should own authoritative match state; the client handles rendering and input. ASP.NET Core with WebSockets or SignalR is a possible starting point for communication. Hosting and deployment remain to be decided.
