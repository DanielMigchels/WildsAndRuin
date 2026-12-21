using System.Numerics;
using System.Text.Json;
using WildsAndRuin;

namespace WildsAndRuin.Tests;

public class MatchTests
{
    static Match Start(int players = 2)
    {
        var match = new Match(1, 135);
        for (int i = 1; i <= players; i++) match.Join(new Hero { Id = i, Name = $"Player {i}", Ready = true });
        Assert.Null(match.Configure(match.Players[0], new("start")));
        return match;
    }

    static void Advance(Match game, int ticks)
    {
        for (int i = 0; i < ticks; i++) game.Tick();
    }

    static void Strike(Match game, Hero attacker, Entity target)
    {
        target.Hp = 1;
        attacker.Pos = target.Pos - Vector2.UnitX * (target.Radius + .6f);
        attacker.Layer = target.Layer;
        game.Action(attacker, new("input", Ax: 1, Attack: true));
        game.Tick();
        game.Action(attacker, new("input"));
        Assert.False(target.Alive);
    }

    static Hero Convert(Match game, int index)
    {
        var p = game.Players[index];
        var book = game.World.Things.Single(e => e.Kind == "Book");
        p.Pos = book.Pos;
        p.Layer = book.Layer;
        game.Action(p, new("use", "accept", book.Id));
        return p;
    }

    static JsonElement State(Match m, Hero h) =>
        JsonSerializer.SerializeToElement(m.View(h, false), JsonSerializerOptions.Web);

    [Fact]
    public void HostStartsOnceEveryHumanIsReadyAndNeedsNoOpposition()
    {
        var game = new Match(1, 42);
        var host = new Hero { Id = 1, Ready = true };
        game.Join(host);
        var guest = new Hero { Id = 2 };
        game.Join(guest);
        Assert.NotNull(game.Configure(host, new("start")));
        Assert.NotNull(game.Configure(guest, new("settings", Seed: 132)));
        game.Configure(guest, new("ready"));
        Assert.Null(game.Configure(host, new("start")));
        Assert.Equal(42, game.Seed);
        Assert.DoesNotContain(game.World.Things, e => e.Kind == "Book");

        var solo = new Match(2, 7);
        var lone = new Hero { Id = 3, Ready = true };
        solo.Join(lone);
        Assert.Null(solo.Configure(lone, new("start")));
        Assert.Equal("play", solo.Phase);
        Assert.Single(solo.Players);
    }

    [Fact]
    public void StartingBuildBeginsAtZeroAndUnspentPointsCarryIntoTheMatch()
    {
        var game = new Match(1, 135);
        var a = new Hero { Id = 1, Name = "A" };
        var b = new Hero { Id = 2, Name = "B", Ready = true };
        game.Join(a);
        game.Join(b);
        Assert.All(a.Skills, s => Assert.Equal(0, s));
        Assert.NotNull(game.Configure(a, new("build", "Sword", Skills: [10, 10, 1, 0, 0, 0, 0])));
        Assert.NotNull(game.Configure(a, new("build", "Sword", Skills: [11, 0, 0, 0, 0, 0, 0])));
        Assert.Null(game.Configure(a, new("build", "Bow", Skills: [4, 0, 0, 0, 3, 0, 0])));
        game.Configure(a, new("ready"));
        Assert.Null(game.Configure(a, new("start")));
        Assert.Equal(13, a.Points);
        Assert.Equal("Knife", a.Weapon);
        Assert.Single(a.Weapons);
        Assert.Equal(150 + 15 * 4, a.Max);
        Assert.Equal(20, b.Points);
        Assert.Equal(150, b.Max);
    }

    [Fact]
    public void HostAddsAndRemovesBotsWithinTeamLimits()
    {
        var game = new Match(1, 135);
        var host = new Hero { Id = 1, Name = "Host", Ready = true };
        var guest = new Hero { Id = 2, Name = "Guest" };
        game.Join(host);
        game.Join(guest);
        Assert.NotNull(game.Configure(guest, new("bot", N: 1)));
        for (int i = 0; i < 5; i++) Assert.Null(game.Configure(host, new("bot", N: 1)));
        Assert.NotNull(game.Configure(host, new("bot", N: 1)));
        Assert.Null(game.Configure(host, new("bot", N: 0)));
        Assert.All(game.Players.Where(p => p.Bot), p => Assert.True(p.Ready));
        var gone = game.Players.First(p => p.Bot && p.Team == 1);
        game.Configure(host, new("unbot", Id: gone.Id));
        Assert.DoesNotContain(gone, game.Players);
        game.Configure(host, new("unbot", Id: guest.Id));
        Assert.Contains(guest, game.Players);
        game.Configure(host, new("team", Id: guest.Id));
        Assert.True(game.Players.Where(p => p.Bot).All(p => p.Ready));
        Assert.False(guest.Ready);
        Assert.Same(host, game.Host);
        game.Remove(host);
        Assert.Same(guest, game.Host);
    }

    [Fact]
    public void BotsGatherDeliverBuildAndRaidTheEnemyHall()
    {
        var game = new Match(1, 135);
        var host = new Hero { Id = 1, Name = "Host", Ready = true };
        game.Join(host);
        game.Configure(host, new("bot", N: 1));
        game.Configure(host, new("bot", N: 1));
        Assert.Null(game.Configure(host, new("start")));
        var gatherer = game.Players.Where(p => p.Bot).First();
        var start = gatherer.Pos;
        Advance(game, 90 * Match.Hz);
        Assert.True(Vector2.Distance(start, gatherer.Pos) > 2);
        Assert.True(State(game, game.Players[2])
            .GetProperty("bank").EnumerateArray().Sum(n => n.GetInt32()) > 0, "bots should deliver cargo");
        Assert.True(gatherer.Skills.Sum() > 20, "bots should spend earned skill points");
        var hall = game.World.Halls[0];
        for (int i = 0; i < 5 * 60 * Match.Hz && hall.Hp == hall.Max; i++) game.Tick();
        Assert.True(hall.Hp < hall.Max, "the raider should attack the opposing Hall");
    }

    [Fact]
    public void LoneBotCanCrewItsOwnSiegeMachineAndRaid()
    {
        var game = new Match(1, 135);
        var host = new Hero { Id = 1, Name = "Host", Ready = true };
        game.Join(host);
        game.Configure(host, new("bot", N: 1));
        Assert.Null(game.Configure(host, new("start")));
        var bot = game.Players.Single(h => h.Bot);
        var hall = game.World.Halls[0];
        for (int i = 0; i < 6 * 60 * Match.Hz && hall.Hp == hall.Max; i++) game.Tick();
        Assert.True(hall.Hp < hall.Max);
        Assert.True(bot.Mount is { Machine: true } vehicle && vehicle.Next > game.Time);
    }

    [Fact]
    public void BotsDefendAgainstAnIntruderAndRespawn()
    {
        var game = new Match(1, 135);
        var host = new Hero { Id = 1, Name = "Host", Ready = true };
        game.Join(host);
        game.Configure(host, new("team", Id: 1));
        game.Configure(host, new("ready"));
        game.Configure(host, new("bot", N: 0));
        Assert.Null(game.Configure(host, new("start")));
        var bot = game.Players.Single(p => p.Bot);
        host.Pos = bot.Pos + new Vector2(5, 0);
        host.Layer = 0;
        Advance(game, 30 * Match.Hz);
        Assert.True(host.Deaths > 0, "the bot should fight an intruder in its base");
    }

    [Theory]
    [InlineData(7)]
    [InlineData(135)]
    [InlineData(2024)]
    public void ElevenBotsAndAnIdleHostReachASiegeVictory(int seed)
    {
        var game = new Match(1, seed);
        var host = new Hero { Id = 1, Name = "Host", Ready = true };
        game.Join(host);
        for (int i = 0; i < 6; i++) Assert.Null(game.Configure(host, new("bot", N: 1)));
        for (int i = 0; i < 5; i++) Assert.Null(game.Configure(host, new("bot", N: 0)));
        Assert.Equal(12, game.Players.Count);
        Assert.Null(game.Configure(host, new("start")));
        bool fired = false;
        for (int i = 0; i < 40 * 60 * Match.Hz && game.Phase != "end"; i++)
        {
            game.Tick();
            if (i % Match.Hz == 0)
            {
                fired |= game.Players.Any(p => p.Mount is { Machine: true } vehicle && vehicle.Next > game.Time);
                Assert.All(game.Players, p => Assert.True(game.World.Inside(p.Pos) && float.IsFinite(p.Pos.X + p.Pos.Y)));
            }
        }
        Assert.True(fired, "a bot should hit an enemy structure with siege equipment");
        Assert.Equal("end", game.Phase);
        Assert.Single(game.World.Halls, h => !h.Alive);
        Assert.True(game.Players.Where(p => p.Bot).Sum(p => p.Skills.Sum()) > 11 * 20, "bots should keep earning and spending skill points");
    }

    [Fact]
    public void RegularVictoryCannotBeReplacedByALaterAttack()
    {
        var game = Start();
        Strike(game, game.Players[0], game.World.Halls[1]);
        Assert.Equal("Blue wins", game.Result);
        Assert.Equal(0, game.Winner);
        var hp = game.World.Halls[0].Hp;
        game.Action(game.Players[1], new("input", Attack: true));
        game.Tick();
        Assert.Equal(hp, game.World.Halls[0].Hp);
        Assert.Equal("Blue wins", game.Result);
    }

    static void WalkTo(Match game, Hero p, Vector2 goal)
    {
        var gates = game.World.Landmarks.Where(e => e.Kind is "Cave" or "Exit" or "Incline" or "Descent")
            .Select(e => (e.Pos, 1.3f)).ToArray();
        var path = new Pathing(game.World).Route(p.Pos, goal, .3f, p.Layer, gates);
        Assert.NotEmpty(path);
        foreach (var step in path)
            for (int i = 0; i < 40 && Vector2.Distance(p.Pos, step) > .45f; i++)
            {
                var dir = Vector2.Normalize(step - p.Pos);
                game.Action(p, new("input", X: dir.X, Y: dir.Y));
                game.Tick();
            }
        Assert.True(Vector2.Distance(p.Pos, goal) <= 1);
        game.Action(p, new("input"));
    }

    [Fact]
    public void FullDuelFromTheLobbyToTheOpposingHallUsingOnlyPlayerInputs()
    {
        var game = Start();
        var attacker = game.Players[0];
        var defender = game.Players[1];
        var hall = game.World.Halls[1];
        WalkTo(game, attacker, new(88, 85));
        for (int i = 0; i < 6; i++)
        {
            game.Action(attacker, new("input", Y: 1));
            game.Tick();
        }
        for (int i = 0; i < 3600 && game.Phase != "end"; i++)
        {
            game.Action(attacker, new("input", Ay: 1, Attack: true));
            game.Tick();
        }
        Assert.False(hall.Alive);
        Assert.Equal("Blue wins", game.Result);
        Assert.Equal(game.Result, State(game, defender).GetProperty("common").GetProperty("result").GetString());
    }

    [Fact]
    public void CaveTransitionIsReversibleAndRequiresLeavingTheEntrance()
    {
        var game = Start();
        var p = game.Players[0];
        var cave = game.World.Landmarks.First(e => e.Kind == "Cave");
        p.Pos = cave.Pos - Vector2.UnitX;
        for (int i = 0; i < 10 && p.Layer == 0; i++)
        {
            game.Action(p, new("input", X: 1));
            game.Tick();
        }
        Assert.Equal(-1, p.Layer);
        game.Action(p, new("input"));
        Advance(game, 60);
        Assert.Equal(-1, p.Layer);
        for (int i = 0; i < 7; i++)
        {
            game.Action(p, new("input", X: 1));
            game.Tick();
        }
        for (int i = 0; i < 120 && p.Layer == -1; i++)
        {
            game.Action(p, new("input", X: -1));
            game.Tick();
        }
        Assert.Equal(0, p.Layer);
    }

    [Theory]
    [InlineData(0, false, "")]
    [InlineData(1, false, "Blue wins")]
    [InlineData(2, false, "Blue & Yellow win")]
    [InlineData(2, true, "Betrayers win")]
    public void BetrayalOutcomeDependsOnHallsAndDeadline(int destroyed, bool expire, string expected)
    {
        var game = Start(4);
        var cursed = Convert(game, 2);
        Assert.True(cursed.Cursed);
        if (destroyed >= 1) Strike(game, game.Players[0], game.World.Halls[1]);
        if (destroyed == 2) Strike(game, game.Players[1], game.World.Halls[0]);
        Assert.Equal(destroyed == 2 ? "hunt" : "play", game.Phase);
        if (expire) Advance(game, game.Deadline - game.Time);
        else
        {
            Strike(game, game.Players[3], cursed);
            Assert.True(cursed.Ghost);
            Assert.DoesNotContain(State(game, cursed).GetProperty("heroes").EnumerateArray(),
                h => h.GetProperty("team").GetInt32() == 1);
        }
        Assert.Equal(expected, game.Result);
        Assert.Equal(expected.Length == 0 ? "play" : "end", game.Phase);
        Assert.DoesNotContain(State(game, game.Players[0]).GetProperty("common").GetProperty("feed").EnumerateArray(),
            line => line.GetString()!.Contains("Cursed"));
    }

    [Fact]
    public void TheBetrayalMechanicIsNotAdvertisedOutsideTheTutorial()
    {
        var game = Start(4);
        var p = game.Players[0];
        var view = State(game, p);
        Assert.False(view.GetProperty("common").TryGetProperty("limit", out _));
        Assert.False(view.GetProperty("common").TryGetProperty("max", out _));
        Assert.False(view.TryGetProperty("active", out _));
        Assert.False(view.TryGetProperty("slots", out _));
        p.Layer = -1;
        Assert.DoesNotContain(State(game, p).GetProperty("sites").EnumerateArray(), s => s.GetProperty("kind").GetString() == "Book");

        var tutorial = new Match(9, 135, 3);
        var trainee = new Hero { Id = 1, Name = "T" };
        tutorial.Join(trainee);
        tutorial.Start();
        trainee.Layer = -1;
        Assert.Contains(State(tutorial, trainee).GetProperty("sites").EnumerateArray(), s => s.GetProperty("kind").GetString() == "Book");
    }

    [Fact]
    public void ConversionsKeepADefenderAndChangeVisibility()
    {
        var game = Start(4);
        var first = game.Players[0];
        Assert.Equal(2, State(game, first).GetProperty("heroes").GetArrayLength());
        Convert(game, 0);
        Assert.Equal(4, State(game, first).GetProperty("heroes").GetArrayLength());
        Assert.False(Convert(game, 2).Cursed);
        Assert.True(Convert(game, 1).Cursed);
    }

    [Fact]
    public void OnlyDepositedWoodPaysForConstructionAndWarehouseLossClampsStorage()
    {
        var game = Start();
        var p = game.Players[0];
        var hall = game.World.Halls[0];
        var tree = game.World.Things.First(e => e.Kind == "Tree");
        game.Action(p, new("use", Id:tree.Id));
        Assert.Equal(5, p.Cargo[0]);
        var build = new Command("place", "Store", X: 8, Y: 13);
        game.Action(p, build);
        Assert.DoesNotContain(game.World.Things, e => e.Kind == "Store");
        p.Cargo[0] = 33;
        game.Action(p, new("use", Id:hall.Id));
        game.Action(p, build);
        var store = game.World.Things.Single(e => e.Kind == "Store");
        Assert.Equal(8, State(game, p).GetProperty("bank")[0].GetInt32());
        Assert.Equal(200, State(game, p).GetProperty("capacity").GetInt32());
        Advance(game, 8 * Match.Hz);
        Assert.Equal(350, State(game, p).GetProperty("capacity").GetInt32());
        for (int i = 0; i < 5; i++)
        {
            Advance(game, 6);
            p.Cargo[0] = 50;
            game.Action(p, new("use", Id:hall.Id));
        }
        Strike(game, game.Players[1], store);
        Assert.Equal(200, State(game, p).GetProperty("bank")[0].GetInt32());
    }

    [Fact]
    public void DefeatedCarrierDropsLootAndRespawnsWithoutIt()
    {
        var game = Start();
        var victim = game.Players[1];
        victim.Cargo[1] = 8;
        var killer = game.Players[0];
        Strike(game, killer, victim);
        var loot = game.World.Things.Single(e => e.Kind == "Loot");
        game.Action(killer, new("use", Id:loot.Id));
        Assert.Equal(8, killer.Cargo[1]);
        Advance(game, 8 * Match.Hz);
        Assert.True(victim.Alive);
        Assert.Equal(0, victim.Cargo.Sum());
    }

    [Fact]
    public void CursedSpellsConsumeCooldownAndFlightLandsOnLegalTerrain()
    {
        var game = Start(4);
        var cursed = Convert(game, 0);
        game.Action(cursed, new("cast", N: 3));
        Assert.Equal(100, cursed.Shield);
        cursed.Shield = 20;
        game.Action(cursed, new("cast", N: 3));
        Assert.Equal(20, cursed.Shield);
        cursed.Layer = 0;
        game.Action(cursed, new("cast", N: 4));
        Assert.Equal(1, cursed.Layer);
        for (int t = 0; t < 4 * Match.Hz; t++)
        {
            game.Action(cursed, new("input", X: 1, Y: .5f));
            game.Tick();
        }
        Assert.NotEqual('#', game.World.Tile(cursed.Pos, cursed.Layer));
    }

    [Theory]
    [InlineData("Tree", 0)]
    [InlineData("Ore", 1)]
    [InlineData("Berry", 2)]
    public void OrdinaryResourcesDisappearImmediatelyAndOnlyDeliveryGrantsProgress(string kind, int index)
    {
        var game = Start();
        var p = game.Players[0];
        for (int i = 0; i < 3; i++)
        {
            var node = game.World.Add(new Entity(kind, p.Pos));
            game.Action(p, new("use", Id: node.Id));
            Assert.DoesNotContain(node, game.World.Things);
        }
        Assert.True(p.Cargo[index] >= 12);
        Assert.Equal(20, p.Points);
        game.Action(p, new("use", Id: game.World.Halls[0].Id));
        Assert.Equal(21, p.Points);
    }

    [Fact]
    public void SprintDrainsAndRecoversAndMashingCannotSkipKnifeRecovery()
    {
        var game = Start();
        var p = game.Players[0];
        var start = p.Pos;
        game.Action(p, new("input", X: 1, Sprint: true));
        Advance(game, 10);
        Assert.InRange(p.Pos.X - start.X, 4.04f, 4.06f);
        Assert.Equal(90, p.Stamina);
        var victim = game.Players[1];
        victim.Pos = p.Pos + Vector2.UnitX;
        for (int i = 0; i < 6; i++)
        {
            game.Action(p, new("input", Ax: 1, Attack: true, Sprint: true));
            game.Tick();
            game.Action(p, new("input"));
        }
        Assert.False(p.Sprinting);
        Assert.Equal(victim.Max - 12, victim.Hp);
        Advance(game, 2 * Match.Hz);
        Assert.Equal(100, p.Stamina);
    }

    [Fact]
    public void ExhaustionAllowsRecoveryEvenWhileHoldingSprint()
    {
        var game = Start();
        game.World.Maps[0] = [.. Enumerable.Repeat(new string('.', World.Size), World.Size)];
        var p = game.Players[0];
        p.Stamina = 1;
        for (int i = 0; i < 2 * Match.Hz + 1; i++)
        {
            game.Action(p, new("input", X: 1, Sprint: true));
            game.Tick();
        }
        Assert.False(p.Sprinting);
        Assert.Equal(15, p.Stamina);
        Advance(game, 8);
        Assert.True(p.Sprinting);
    }

    [Fact]
    public void TamingRecoveryDoesNotBlockOrdinaryHarvesting()
    {
        var game = Start();
        var p = game.Players[0];
        var horse = game.World.Things.First(e => e.Kind == "Horse");
        p.Pos = horse.Pos;
        var tree = game.World.Add(new("Tree", p.Pos));
        game.Action(p, new("use", Id: horse.Id));
        game.Action(p, new("use", Id: horse.Id));
        Assert.Equal(7, horse.Count);
        game.Action(p, new("use", Id: tree.Id));
        Assert.DoesNotContain(tree, game.World.Things);
        Assert.Equal(5, p.Cargo[0]);
    }

    [Fact]
    public void UpgradingHealthWhileDeadCannotBypassRespawn()
    {
        var game = Start();
        var p = game.Players[0];
        Strike(game, game.Players[1], p);
        game.Action(p, new("skill", N: 0));
        Assert.Equal(19, p.Points);
        Advance(game, 8 * Match.Hz - 1);
        Assert.False(p.Alive);
        game.Tick();
        Assert.Equal(165, p.Hp);
    }

    [Fact]
    public void SmithConsumesCarriedMaterialsOnceAndDoesNotGrantUncraftedWeapons()
    {
        var game = Start();
        var p = game.Players[0];
        var site = game.World.Landmarks.Single(e => e.Kind == "Blacksmith");
        p.Pos = site.Pos;
        game.Action(p, new("weapon", "Bow"));
        Assert.Equal("Knife", p.Weapon);
        game.Action(p, new("use", "Bow", site.Id));
        Assert.Single(p.Weapons);
        p.Cargo = [20, 4, 0];
        game.Action(p, new("use", "Bow", site.Id));
        game.Action(p, new("use", "Bow", site.Id));
        Assert.Equal("Bow", p.Weapon);
        Assert.Equal(21, p.Points);
        Assert.Equal(new[] { 10, 2, 0 }, p.Cargo);
    }

    [Fact]
    public void DiscoveryIsSharedAndSurveyRevealsHeroesWithoutDiscoveringRemoteSites()
    {
        var game = Start(4);
        var scout = game.Players[0];
        var ally = game.Players[2];
        var enemy = game.Players[1];
        var smith = game.World.Landmarks.Single(e => e.Kind == "Blacksmith");
        bool Knows(Hero h, string kind) => State(game, h).GetProperty("sites").EnumerateArray()
            .Any(s => s.GetProperty("kind").GetString() == kind);
        Assert.False(Knows(ally, "Blacksmith"));
        scout.Pos = smith.Pos;
        Advance(game, 2);
        var overlook = game.World.Landmarks.Single(e => e.Kind == "Overlook");
        scout.Pos = overlook.Pos;
        scout.Layer = 1;
        Advance(game, 2);
        Assert.True(Knows(ally, "Blacksmith"));
        Assert.False(Knows(enemy, "Blacksmith"));
        Assert.False(scout.Watching);
        game.Action(scout, new("use", Id: overlook.Id));
        Assert.True(scout.Watching);
        Assert.Equal(4, State(game, scout).GetProperty("heroes").GetArrayLength());
        Assert.False(Knows(scout, "Demon"));
        game.Action(scout, new("ping", N: -1, X: 20, Y: 30));
        Assert.Equal(-1, State(game, ally).GetProperty("ping").GetProperty("layer").GetInt32());
        Assert.Equal(JsonValueKind.Null, State(game, enemy).GetProperty("ping").ValueKind);
        game.Action(scout, new("input", X: 1));
        Assert.False(scout.Watching);
        Assert.Equal(2, State(game, scout).GetProperty("heroes").GetArrayLength());
        Advance(game, 8 * Match.Hz);
        Assert.Equal(JsonValueKind.Null, State(game, ally).GetProperty("ping").ValueKind);
    }

    [Fact]
    public void WallPlacementIsAtomicAndAGateOnlyLetsAlliesThrough()
    {
        var game = Start();
        var p = game.Players[0];
        var opponent = game.Players[1];
        p.Cargo = [30, 5, 0];
        game.Action(p, new("use", Id: game.World.Halls[0].Id));
        p.Pos = new(8, 5);
        var line = new Command("place", "Wall", N: 1, Ax: 6, Ay: 3, X: 10, Y: 3);
        var obstacle = game.World.Add(new("Tree", new(10, 3)));
        game.Action(p, line);
        Assert.DoesNotContain(game.World.Things, e => e.Kind == "Wall");
        Assert.Equal(30, State(game, p).GetProperty("bank")[0].GetInt32());
        game.World.Things.Remove(obstacle);
        game.Action(p, line);
        Assert.Equal(3, game.World.Things.Count(e => e.Kind == "Wall"));
        game.Action(p, new("place", "Gate", X: 8, Y: 3));
        Assert.Single(game.World.Things, e => e.Kind == "Gate");
        Assert.Equal(0, State(game, p).GetProperty("bank")[0].GetInt32());
        p.Pos = opponent.Pos = new(8, 5);
        foreach (var h in game.Players) game.Action(h, new("input", Y: -1));
        Advance(game, 9);
        Assert.True(p.Pos.Y < 3);
        Assert.True(opponent.Pos.Y > 4);
    }

    [Theory]
    [InlineData("Ram", 3, 120, 30)]
    [InlineData("Catapult", 10, 150, 60)]
    public void WorkshopBuildsCrewedMachinesWithStructuralDamageOnly(string name, int distance, int damage, int seconds)
    {
        var game = Start();
        var p = game.Players[0];
        for (int i = 0; i < 3; i++)
        {
            p.Cargo = i == 2 ? [0, 50, 0] : [50, 0, 0];
            game.Action(p, new("use", Id: game.World.Halls[0].Id));
        }
        game.Action(p, new("place", "Workshop", X: 8, Y: 13));
        var workshop = game.World.Things.Single(e => e.Kind == "Workshop");
        p.Pos = new(8, 11);
        game.Action(p, new("use", name, workshop.Id));
        Assert.Null(workshop.Order);
        Advance(game, 15 * Match.Hz);
        game.Action(p, new("use", name, workshop.Id));
        Assert.Equal(name, workshop.Order);
        Advance(game, seconds * Match.Hz - 1);
        Assert.DoesNotContain(game.World.Things, e => e.Machine);
        game.Tick();
        var machine = game.World.Things.Single(e => e.Machine);
        p.Pos = machine.Pos;
        game.Action(p, new("use", Id: machine.Id));
        Assert.Same(machine, p.Mount);
        var hall = game.World.Halls[1];
        machine.Pos = p.Pos = hall.Pos - new Vector2(distance, 0);
        var enemy = game.Players[1];
        enemy.Pos = p.Pos + Vector2.UnitX;
        game.Action(p, new("input", Ax: 1, Attack: true));
        Advance(game, 5);
        Assert.Equal(hall.Max - damage, hall.Hp);
        Assert.Equal(enemy.Max, enemy.Hp);
        game.Action(p, new("use"));
        Assert.Null(p.Mount);
        Assert.Equal(0, machine.Rider);
    }

    [Fact]
    public void MountedChargeDoesNotLetARiderCollectResources()
    {
        var game = Start();
        game.World.Maps[0] = [.. Enumerable.Repeat(new string('.', 96), 96)];
        var p = game.Players[0];
        var horse = game.World.Things.First(e => e.Kind == "Horse");
        p.Pos = horse.Pos;
        for (int t = 0; t < 9; t++)
        {
            game.Action(p, new("use", Id: horse.Id));
            Advance(game, 12);
        }
        Assert.Same(horse, p.Mount);
        for (int t = 0; t < 40; t++)
        {
            game.Action(p, new("input", X: 1));
            game.Tick();
        }
        var victim = game.Players[1];
        victim.Pos = p.Pos + Vector2.UnitX;
        game.Action(p, new("input", X: 1, Attack: true));
        game.Tick();
        Assert.Equal(victim.Max - 27, victim.Hp);
        Assert.Equal(0, p.Charge);
        var tree = game.World.Add(new Entity("Tree", p.Pos));
        game.Action(p, new("use", Id:tree.Id));
        Assert.Null(p.Mount);
        Assert.Equal(0, p.Cargo.Sum());
    }
}
