## Purpose

Describe the proposed presentation, onboarding, menus, controls, and accessibility.

## ADDED Requirements

### Requirement: Account-free entry and menus

Players SHALL be able to play without creating an account, using a player ID and a chosen in-game name. After loading, the menu SHALL show a generated world with cinematic camera views, with Tutorial first and a larger, green-highlighted Start Playing option second. The menu SHALL show statistics including K/D ratio and games won; persistence and identity details remain open.

#### Scenario: Enter without an account
- **GIVEN** a new player opens the game
- **WHEN** the player chooses an in-game name
- **THEN** the player can proceed without creating an account

### Requirement: Tutorial and settings

The tutorial SHALL offer selectable chapters with a generated world and contextual instructions. Players SHALL be able to adjust local performance settings and separate music and sound-effect volumes. Starting a game SHALL lead to a list of joinable lobbies and an option to create a lobby.

#### Scenario: Select a tutorial chapter
- **GIVEN** the tutorial chapter list
- **WHEN** a player selects a chapter
- **THEN** a generated tutorial world and instructions are presented

#### Scenario: Start or join an online match
- **GIVEN** the player selects Start Playing
- **WHEN** the lobby browser opens
- **THEN** the player can join a listed lobby or create one

### Requirement: War Council and skills

The council SHALL separate Blue and Yellow rosters, host controls, readiness and chat from a build editor with a reset action and editable Warrior, Lumberjack, Miner, Scout, Hunter and Balanced presets. It SHALL NOT offer starting weapons. Both skill menus SHALL show levels, remaining points, effects and the next improvement.

#### Scenario: Customize a preset
- **WHEN** a player applies a preset, removes a point and readies up
- **THEN** the edited build starts with one spendable point and a knife

### Requirement: Readable resource HUD

The HUD SHALL distinguish personal and shared counts with icons, usage percentages, full-pack warnings, health, stamina and action progress. Build and craft menus SHALL show the source of payment, cost coverage by material and missing amounts. Ordinary harvesting SHALL NOT display a wait timer.

#### Scenario: Check affordability
- **WHEN** a hero carries enough ore but the Hall lacks ore for a Workshop
- **THEN** the construction menu shows the Hall shortfall, not the pack total

### Requirement: Controls and guidance

Default controls SHALL be remappable and provide WASD movement and facing, arrow-key independent aiming, Space basic attack, E contextual interaction, 1–4 special moves, and Tab scoreboard. The mouse SHALL be used for building placement and menus. Contextual interactions SHALL show the available action.

An optional accessibility mode SHALL provide contextual guidance and nearby action suggestions, and SHALL be configurable in round or global UI settings.

#### Scenario: Interact near a resource
- **GIVEN** an actionable resource is nearby
- **WHEN** the player is able to interact with it
- **THEN** the available contextual action is displayed
- **AND** the player can use the configured interaction key

### Requirement: Presentation and fairness

The game SHALL use an overhead 3D camera and SHOULD target 20–40 minute rounds with an accessible medieval fantasy feel. The preferred presentation includes colorful wilderness, wooden buildings, animation, particles, sound effects and responsive music.

The view SHOULD minimize competitive advantages from ultrawide aspect ratios and zooming out. The exact visual, camera, and audio designs remain open.

#### Scenario: Compare aspect ratios
- **GIVEN** players using different supported aspect ratios
- **WHEN** they view the same competitive situation
- **THEN** the camera design should minimize an ultrawide visibility advantage

### Requirement: Adaptive score

The game SHALL loop a four-minute, multi-section score starting at match start. Work adds percussion; depth, altitude, low health and the ghost state change the mix. The final hunt jumps to the tense section. Victory and defeat play separate stingers. Music and effects volumes remain separate.

#### Scenario: Enter a fight
- **GIVEN** a hero exploring in calm music
- **WHEN** the hero takes or deals damage or an enemy comes close
- **THEN** drums and a driving bass fade in without restarting the loop
- **AND** they fade out some seconds after the fight ends
