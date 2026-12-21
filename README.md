# Wilds & Ruin

An overhead 3D browser game for two teams of up to six friends. Gather, build, protect your Town Hall and raid the other team.

## Play locally

Install the .NET 10 SDK and Node.js 24 or newer with npm. Run this from the repository root:

```powershell
dotnet run --project .\WildsAndRuin.API --urls http://127.0.0.1:5147
```

The build installs the locked UI packages when needed and bundles the SPA. Open [the game](http://127.0.0.1:5147) in a desktop browser with WebGL 2, keyboard and mouse. Choose a name. **Tutorial** has three solo chapters. To play alone, create a lobby, add bots with **+ Blue bot** and **+ Yellow bot** (up to six per team, the host can remove them again), ready up and start. Bots gather, build, fight and raid, which makes them useful for testing mechanics. You can also start with no opponents at all. For a match with friends, have them join your lobby. Every human must ready up before the host starts; bots are always ready. Moving players between teams clears readiness.

Everyone starts with every skill at 0 and 20 points to spend in the lobby. Unspent points carry into the match and can be spent with K at any time.

## Play over the internet

Run one instance on a host reachable by your friends. The loopback URL above is local to your machine. To run the published image behind a reverse proxy on the same host:

```powershell
docker run --rm --pull always -p 127.0.0.1:8080:8080 danielmigchels/wildsandruin:latest
```

The **Publish to Docker Hub** GitHub Actions workflow runs on pushes to `main` or manually from `main`. It publishes `danielmigchels/wildsandruin` with both `latest` and the full commit SHA as tags. Set the repository secrets `DOCKER_USERNAME` and `DOCKER_PASSWORD` to the Docker Hub username and a Docker Hub access token with write permission.

To build locally instead, run `docker build -f WildsAndRuin.Docker\Dockerfile -t wilds-and-ruin .` from the repository root and use `wilds-and-ruin` without `--pull always` in the command above.

Forward HTTPS to `http://127.0.0.1:8080`, preserving the original `Host` and allowing WebSocket upgrades at `/play`. Share the **HTTPS site URL**, not the loopback address. `/health` is the readiness endpoint. Alternatively, `dotnet publish .\WildsAndRuin.API -c Release` produces a self-contained **site** including the SPA; running it requires the .NET 10 ASP.NET Core runtime.

Use a trusted group or a private network. There are no accounts, private lobby passwords, or chat moderation. Everyone with access can see joinable lobbies. Matches live in server memory; leaving removes your hero, and there is no mid-match reconnect. If an entire original team disconnects the contest is abandoned. Settings, names, and personal results are local to the browser. There is no cross-device history or public service included.

## Field guide

| Default control | Action |
| --- | --- |
| WASD / arrows | Move / aim independently |
| Space | Attack; hold to repeat |
| E | Use the displayed action, gather, deposit, tame, mount or dismount |
| 1 through 4 | Use a learned move |
| K / G | Spend skill points / switch weapons or equip a reserve move |
| B then click | Place a structure on clear ground within six units |
| M / Tab / Enter | Layer map / hold scoreboard / chat with everyone |
| Escape | Close, cancel construction, or open the menu |

Deliver cargo before you die: anyone can take a dropped pack. Trees visibly shrink as you chop them and fall when depleted; every tree, ore vein or crystal you exhaust earns a skill point. Use shared wood for walls, warehouses and turrets. Food heals at your Hall; carry four ore to the forge for a sword. Mountains block movement on the surface, so follow the passes between them (the cave and incline sit at the foot of mountains). Walk through a cave or incline on foot to change layers. Stand on the overlook to see every hero, at the cost of revealing yourself.

The last standing Hall wins.

## Development

`WildsAndRuin.API` runs the authoritative simulation and serves `WildsAndRuin.UI`. `wwwroot` is generated, not source. The art uses procedural Three.js models. The audio is synthesized with Web Audio: `music.js` holds a four minute, 96 bar composition and `audio.js` schedules it, fading stems in and out as the match changes (combat, working, depth, low health). See `WildsAndRuin.Spec` for the design and playtest choices.

```powershell
dotnet test .\WildsAndRuin.Tests
Set-Location .\WildsAndRuin.UI
npm.cmd test
```

The browser suite starts the built API on port 5148 and uses installed Edge on Windows. On other systems use `npx playwright install chromium` and `npm test` after the .NET build.
