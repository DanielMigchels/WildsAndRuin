# Establish the game concept

## Why

Define a shared starting point for an accessible online game that friends can play together. This is a proposed game, not a description of an existing implementation.

## What changes

- Specify matches, player progression, Cursed victory conditions, the world, resources, combat, horses, and the player experience.
- Preserve initial combat numbers as playtest proposals rather than final balance decisions.
- Record the intended browser UI, .NET backend, and Docker directory layout.
- Exploration & Siege (0.2): replace the fixed layer layouts, share discoveries, redesign the council and HUD, and turn delivered resources into coordinated sieges.

## Capabilities

### New capabilities

- `match-and-progression`: lobbies, teams, skills, match outcomes, and the Cursed.
- `world-and-resources`: world generation, points of interest, gathering, storage, and construction.
- `combat-and-mounts`: controls during combat, weapons, special moves, Cursed abilities, and horses.
- `player-experience`: menus, tutorial, settings, presentation, and accessibility.
- `online-match-service`: browser clients, internet sessions, and authoritative multiplayer state.

## Scope and open decisions

This proposal captures the complete concept, not a commitment to implement all of it in a first release. `CONCEPT.md` remains the original draft and reference. No Helm chart is specified or created; it will be designed later.

The design records the current playtest defaults. Match pacing, construction prices, machine caps and damage still need group playtests.
