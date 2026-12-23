# Wilds & Ruin

An overhead 3D browser game for two teams of up to six friends. Gather, build, protect your Town Hall and raid the other team.

## Screenshots

**Main menu**

![Wilds & Ruin main menu](docs/screenshots/main-menu.png)

**Tutorial gameplay**

![Gathering and defending the Town Hall in the tutorial](docs/screenshots/tutorial-gameplay.png)

**World atlas**

![The world atlas showing discovered landmarks and terrain](docs/screenshots/world-map.png)

## Play locally

Install the .NET 10 SDK and Node.js 24 or newer with npm. Run this from the repository root:

```powershell
dotnet run --project .\WildsAndRuin.API --urls http://127.0.0.1:5147
```

The build installs the locked UI packages when needed and bundles the SPA. Open [the game](http://127.0.0.1:5147) in a desktop browser with WebGL 2, keyboard and mouse. Choose a name. **Tutorial** has three solo chapters. To play alone, create a lobby, add bots with **+ Blue bot** and **+ Yellow bot** (up to six per team, the host can remove them again), ready up and start. Bots gather, build, fight and raid, which makes them useful for testing mechanics. You can also start with no opponents at all. For a match with friends, have them join your lobby. Every human must ready up before the host starts; bots are always ready. Moving players between teams clears readiness.

Everyone starts with a knife and 20 points to allocate from zero. Use an editable preset in the War Council or build from scratch. Unspent points carry into the match. Press K to spend them, even while waiting to respawn.

## Play over the internet

Run one instance on a host reachable by your friends. The loopback URL above is local to your machine. To run the published image behind a reverse proxy on the same host:

```powershell
docker run --rm --pull always -p 127.0.0.1:8080:8080 danielmigchels/wildsandruin:latest
```

The **Publish to Docker Hub** GitHub Actions workflow runs on pushes to `main` or manually from `main`. It publishes `danielmigchels/wildsandruin` with both `latest` and the full commit SHA as tags. Set the repository secrets `DOCKER_USERNAME` and `DOCKER_PASSWORD` to the Docker Hub username and a Docker Hub access token with write permission.

To build locally instead, run `docker build -f WildsAndRuin.Docker\Dockerfile -t wilds-and-ruin .` from the repository root and use `wilds-and-ruin` without `--pull always` in the command above.

Forward HTTPS to `http://127.0.0.1:8080`, preserving the original `Host` and allowing WebSocket upgrades at `/play`. Share the **HTTPS site URL**, not the loopback address. `/health` is the readiness endpoint. Alternatively, `dotnet publish .\WildsAndRuin.API -c Release` produces a self-contained **site** including the SPA; running it requires the .NET 10 ASP.NET Core runtime.

Each browser build fingerprints its HTML, JavaScript and CSS. The server sends `Cache-Control: no-store` for client files; preserve this at the proxy. Tabs check `/version.json` at startup, every 15 seconds, on returning to the tab, when connectivity returns and when the game socket closes. A new version triggers an immediate reload, **even during a match**. In-memory matches cannot be resumed after a server restart.

Use a trusted group or a private network. There are no accounts, private lobby passwords, or chat moderation. Everyone with access can see joinable lobbies. Matches live in server memory; leaving removes your hero, and there is no mid-match reconnect. If an entire original team disconnects the contest is abandoned. Settings, names, and personal results are local to the browser. There is no cross-device history or public service included.

## Field guide

| Default control | Action |
| --- | --- |
| WASD / arrows | Move / aim independently |
| Shift | Sprint on foot until stamina runs out |
| Space | Attack; hold to repeat at your weapon's swing speed |
| E | Use the displayed action, gather, deposit, tame, mount or dismount |
| 1 through 4 | Use a learned move |
| K / G | Spend skill points / switch weapons or equip a reserve move |
| B then click | Place a structure on clear ground within six units |
| M / Tab / Enter | Layer map / hold scoreboard / chat with everyone |
| Escape | Close, cancel construction, or open the menu |

**Gather and craft.** Press E once per ordinary tree, mineral or forageable. Your pack holds 50; anyone can take it if you die. Crystal is found underground and requires Mining 4. Every 12 units deposited or used for personal crafting earns a skill point. Take wood and ore to the Blacksmith to craft weapons, or four ore to the Forge for an upgraded sword. Weapons persist through respawns.

**Explore.** Walk through caves and inclines on foot. Your team shares discoveries. Dark terrain on the atlas is unknown; dim terrain is explored. Press E at the Overlook to survey all three layers and click the map to ping teammates. The observer is exposed until they move, take damage or close the map.

**Build.** Construction uses Town Hall storage (200 units, plus 150 per finished warehouse). Click two endpoints for a connected wall, or the same spot twice for one segment. Replace a wall with a Gate to let allies through. Farms grow collectible food, Lookouts extend sight, and each team can place four damaging turrets.

**Besiege.** Build Workshops for 40 wood and 20 ore each. Press E at one to order a ram (40 wood, 15 ore), or a catapult (180 wood, 100 ore, 40 crystal, 75 s) after your team has three finished Workshops. No clock unlock: the crystal requires Mining 4 and a cave expedition, and the stockpile exceeds the Hall's base capacity, so prepare Stores too. Stand together nearby to speed up production. Each team can field two rams and one catapult, including unfinished orders. Press E to operate or leave a machine; its health shows in your HUD and above the machine. Aim at an enemy structure and hold Space. Rams strike up close; catapults must stop to fire at range 5–14.

**Defend and expand.** Build a Ballista (80 wood, 50 ore, 16 crystal) at a finished Workshop to shoot enemy siege machines within 17 units, hitting catapults hardest. With one finished Farm, your team can build as many Houses as space and resources allow (35 wood, 10 ore each). Each House supplies a grunt that gathers wood and ore across the surface. When no reachable nodes remain, it delivers what it can and joins the warband. A fallen gatherer drops its cargo and respawns at its House after 20 seconds.

**Raise a warband.** Build a Barracks (120 wood, 60 ore, 20 crystal) after finishing a House. Each finished House then trains a free warrior every 30 seconds. There is no lifetime limit, but only 50 fighters per team can be alive at once, including enlisted gatherers. Destroying the Barracks stops training, not warriors already in the field.

**March on the enemy Hall.** Every minute, both teams send their waiting warriors together. With a Barracks, gatherers still unable to unload at a full Hall join that wave too. Warbands fight enemy grunts, heroes and siege machines, break through walls and focus on the enemy Hall once they reach it. The Town Hall panel shows your warband size and the time to the next march.

The last standing Hall wins.

## Development

`WildsAndRuin.API` runs the authoritative simulation and serves `WildsAndRuin.UI`. `wwwroot` is generated, not source. The art uses procedural Three.js models. The audio is synthesized with Web Audio: `music.js` holds a four minute, 96 bar composition and `audio.js` schedules it, fading stems in and out as the match changes (combat, working, depth, low health). See `WildsAndRuin.Spec` for the design and playtest choices.

```powershell
dotnet test .\WildsAndRuin.Tests
Set-Location .\WildsAndRuin.UI
npm.cmd test
```

The browser suite starts the built API on port 5148 and uses installed Edge on Windows. On other systems use `npx playwright install chromium` and `npm test` after the .NET build.
