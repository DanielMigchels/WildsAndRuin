using System.Numerics;

namespace WildsAndRuin;

public sealed partial class Match(int id, int seed, int tutorial = 0)
{
    public int Id { get; } = id;
    public int Seed { get; private set; } = seed;
    public int Tutorial { get; } = tutorial;
    public List<Hero> Players { get; } = [];
    public string Phase { get; private set; } = "lobby";
    public string Result { get; private set; } = "";
    public int Winner { get; private set; } = -1;
    public World World { get; private set; } = null!;
    public int Time { get; private set; }
    public int Deadline { get; private set; }
    public const int Hz = 20;
    const int HuntSeconds = 90;
    readonly Queue<string> feed = new();
    readonly int[][] banks = [[0, 0, 0, 0], [0, 0, 0, 0]];
    int limit = 2, converted, botSerial;
    int Active => Players.Count(p => p.Cursed && p.Alive);
    int MaxCurse => Tutorial == 3 ? 1 : Math.Min(limit, Math.Max(0, Players.Count - 2));
    public Hero? Host => Players.Find(p => !p.Bot);
    static readonly string[] BotNames = ["Ash", "Birch", "Cedar", "Dusk", "Ember", "Flint", "Gale", "Hazel", "Iron", "Jade", "Kestrel", "Lark"];
    public void Say(string line)
    {
        if (feed.Count >= 9) feed.Dequeue();
        feed.Enqueue(line);
    }
    void Notify(Hero p, string message)
    {
        p.Notice = message;
        p.NoticeUntil = Time + 3 * Hz;
    }

    public void Join(Hero p)
    {
        p.Team = Players.Count(x => x.Team == 0) <= Players.Count(x => x.Team == 1) ? 0 : 1;
        Players.Add(p);
        Say($"{p.Name} joined.");
    }

    public void Remove(Hero p)
    {
        if (Phase is "play" or "hunt")
        {
            if (p.Alive) Die(p, null);
            shots.RemoveAll(s => s.Owner == p);
            zones.RemoveAll(z => z.Owner == p);
        }
        Players.Remove(p);
        Say($"{p.Name} left.");
        if (Phase is "play" or "hunt" && Tutorial == 0 && !Players.Any(h => h.Home == p.Home))
            Finish("Match abandoned");
    }

    public string? Configure(Hero p, Command c)
    {
        if (c.Op == "ready") { p.Ready = !p.Ready; return null; }
        if (c.Op == "build" && c.Skills is { Length: 7 } skills)
        {
            if (skills.Any(n => n is < 0 or > 10) || skills.Sum() > 20)
                return "Spend at most 20 points, up to 10 per skill.";
            p.Skills = skills;
            p.Ready = false;
            return null;
        }
        if (p != Host) return "Only the host can do that.";
        void Unready() => Players.ForEach(x => x.Ready = x.Bot);
        switch (c.Op)
        {
            case "settings":
                Seed = c.Seed;
                Unready();
                break;
            case "team":
                var h = Players.Find(x => x.Id == c.Id);
                if (h == null || Players.Count(x => x.Team != h.Team) >= 6) return "Team unavailable.";
                h.Team = 1 - h.Team;
                Unready();
                break;
            case "bot":
                if (c.N is not (0 or 1) || Players.Count >= 12 || Players.Count(x => x.Team == c.N) >= 6)
                    return "No room on that team.";
                var bot = new Hero { Id = 1_000_000 + ++botSerial, Bot = true, Ready = true, Team = c.N };
                bot.Name = $"{BotNames[(botSerial - 1) % BotNames.Length]} (bot)";
                Players.Add(bot);
                Say($"{bot.Name} joined.");
                break;
            case "unbot":
                if (Players.Find(x => x.Id == c.Id && x.Bot) is { } gone)
                {
                    Players.Remove(gone);
                    Say($"{gone.Name} left.");
                }
                break;
            case "start":
                if (Players.Any(x => !x.Ready)) return "Everyone must be ready.";
                Start();
                break;
        }
        return null;
    }

    public void Start()
    {
        limit = MaxCurse;
        World = new(Seed, limit > 0, Tutorial);
        Phase = "play";
        foreach (var p in Players)
        {
            p.Home = p.Team;
            if (p.Bot) Equip(p);
            p.Points = 20 - p.Skills.Sum();
            Spawn(p);
        }
        Explore();
        Say("Defend your Hall. Break theirs.");
    }

    void Spawn(Hero p)
    {
        p.Layer = 0;
        var position = Players.TakeWhile(h => h != p).Count(h => h.Team == p.Home);
        var offset = Vector2.Transform(new Vector2(2.3f, 2.3f), Matrix3x2.CreateRotation(position * MathF.PI / 3));
        p.Pos = World.Halls[p.Home].Pos + offset * (p.Home == 0 ? 1 : -1);
        p.Aim = Vector2.Normalize(new Vector2(p.Home == 0 ? 1 : -1));
        p.Hp = p.Max = 150 + 15 * p.Skills[0];
        p.Respawn = 0;
        p.Stamina = 100;
        p.Sprint = p.Sprinting = p.Exhausted = p.Watching = false;
        p.Move = default;
        p.AtGate = p.Tap = p.Attack = false;
    }

    void Finish(string result, int winner = -1)
    {
        if (Phase == "end") return;
        Result = result;
        Winner = winner;
        Phase = "end";
        Say(result);
    }

    void Resolve()
    {
        if (Phase == "end") return;
        int halls = World.Halls.Count(h => h.Alive);
        if (Active == 0)
        {
            if (halls == 0) Finish("Blue & Yellow win", 3);
            else if (halls == 1) Finish(World.Halls[0].Alive ? "Blue wins" : "Yellow wins", World.Halls[0].Alive ? 0 : 1);
        }
        else if (halls == 0 && Phase != "hunt")
        {
            Phase = "hunt";
            Deadline = Time + Hz * HuntSeconds;
            Say("Final hunt! Find the betrayers together.");
        }
    }

    public void Action(Hero p, Command c)
    {
        if (Phase is not ("play" or "hunt")) return;
        if (c.Op == "skill" && p.Points > 0 && c.N is >= 0 and < 7 && p.Skills[c.N] < 10)
        {
            p.Points--;
            p.Skills[c.N]++;
            if (p.Alive && c.N == 0) { var gain = p.Cursed ? 50 : 15; p.Max += gain; p.Heal(gain); }
            return;
        }
        if (!p.Alive || p.Mount is { Machine: true } && c.Op is not ("input" or "use")) return;
        switch (c.Op)
        {
            case "input":
                if (Math.Abs(c.X) > 1 || Math.Abs(c.Y) > 1 || Math.Abs(c.Ax) > 1 || Math.Abs(c.Ay) > 1) return;
                p.Move = Direction(c.X, c.Y);
                p.Sprint = c.Sprint;
                if (p.Move != default || c.Attack) p.Watching = false;
                var aim = Direction(c.Ax, c.Ay);
                if (aim != default) p.Aim = aim;
                else if (p.Move != default) p.Aim = p.Move;
                p.LastInput = Time;
                p.Tap |= c.Attack && !p.Attack;
                p.Attack = c.Attack;
                break;
            case "survey-end": p.Watching = false; break;
            case "ping" when p.Watching && p.NextPing <= Time && c.N is >= -1 and <= 1 && World.Inside(new(c.X, c.Y)):
                pings[p.Team] = new(c.X, c.Y, c.N, Time + 8 * Hz, p.Name);
                p.NextPing = Time + Hz;
                break;
            case "use": Interact(p, c); break;
            case "place" when !p.Cursed: Build(p, c); break;
            case "cast" when c.N is >= 1 and <= 4: Cast(p, c.N, Math.Clamp(c.X, 1, 8)); break;
            case "equip" when !p.Cursed && c.N is >= 0 and < 4 && c.Id >= 4 && c.Id < p.Moves.Count:
                if (p.Cool[c.N + 1] <= Time)
                    (p.Moves[c.N], p.Moves[c.Id]) = (p.Moves[c.Id], p.Moves[c.N]);
                else Notify(p, "Wait for this slot to cool down.");
                break;
            case "weapon" when !p.Cursed && p.Weapons.Contains(c.Text ?? ""):
                p.Weapon = c.Text!;
                break;
        }
    }

    static Vector2 Direction(float x, float y)
    {
        var v = new Vector2(x, y);
        return v.LengthSquared() < .001f ? default : Vector2.Normalize(v);
    }

    bool Wet(Hero p) => p.Fly <= Time && World.Tile(p.Pos, p.Layer) == '~';

    void Walk(Hero p, Vector2 step)
    {
        var dest = p.Pos + step;
        if (World.Tile(dest, p.Layer) == '#' && p.Fly <= Time || p.Fly > Time && !World.Inside(dest) ||
            p.Mount != null && World.Tile(dest, p.Layer) == '~') return;
        if (p.Fly <= Time && World.Things.Any(e => e.Solid && e.Layer == p.Layer && !(e.Kind == "Gate" && e.Team == p.Team) &&
            Vector2.Distance(e.Pos, dest) < e.Radius + .25f)) return;
        p.Pos = dest;
        if (p.Mount != null) p.Mount.Pos = p.Pos;
        if (p.Mount != null || p.Fly > Time) return;
        var gate = World.Landmarks.Find(e => e.Kind is "Cave" or "Exit" or "Descent" or "Incline" && e.Distance(p) < .85f);
        if (gate == null) { p.AtGate = false; return; }
        if (p.AtGate) return;
        p.AtGate = true;
        p.Layer = gate.Kind switch { "Cave" => -1, "Incline" => 1, _ => 0 };
        p.Fly = 0;
        Notify(p, p.Layer switch { 1 => "Highlands", -1 => "Underworld", _ => "Wildlands" });
    }

    public void Tick()
    {
        if (Phase is not ("play" or "hunt")) return;
        Time++;
        if (Phase == "hunt" && Time >= Deadline) { Finish("Betrayers win", 2); return; }
        Production();
        Grunts();
        foreach (var p in Players)
        {
            if (Phase == "end") return;
            if (!p.Alive) { if (Time >= p.Respawn) Spawn(p); continue; }
            if (p.Bot) Think(p);
            if (Time - p.LastInput > 10) { p.Move = default; p.Attack = p.Sprint = false; }
            if (p.Ward <= Time) p.Shield = 0;
            if (p.Fly == Time) p.Pos = p.Landing;
            var speed = p.Fly > Time ? 9 : p.Mount is { Machine: true } ? 3 : p.Mount != null ? 9 : Wet(p) ? 3 : Arms[p.Weapon].Speed;
            p.Sprinting = p.Sprint && !p.Exhausted && p.Stamina >= 1 && p.Move != default && !p.Attack && !p.Tap &&
                p.Cool[0] <= Time && p.Mount == null && !Wet(p) && p.Fly <= Time;
            if (p.Sprinting)
            {
                speed *= 1.35f;
                p.Stamina -= 20f / Hz;
                p.Exhausted = p.Stamina < 1;
                p.RecoverAt = Time + Hz;
            }
            else if (Time > p.RecoverAt)
            {
                p.Stamina = Math.Min(100, p.Stamina + 15f / Hz);
                if (p.Stamina >= 20) p.Exhausted = false;
            }
            var before = p.Pos;
            if (p.Move != default)
            {
                Walk(p, new(p.Move.X * speed / Hz, 0));
                Walk(p, new(0, p.Move.Y * speed / Hz));
            }
            if (p.Fly > Time && World.Tile(p.Pos, p.Layer) != '#' &&
                !World.Things.Any(e => e.Solid && e.Distance(p) < e.Radius + .3f)) p.Landing = p.Pos;
            p.Charge = p.Mount is { Machine: false } && p.Pos != before ? Math.Min(40, p.Charge + 1) : 0;
            if (p.Watching && !World.Landmarks.Any(e => e.Kind == "Overlook" && e.Distance(p) <= 2.5f)) p.Watching = false;
            if ((p.Tap || p.Attack) && p.Cool[0] <= Time && !Wet(p))
            {
                if (p.Mount is { Machine: true } machine) SiegeAttack(p, machine);
                else Basic(p);
            }
            p.Tap = false;
            if (!p.Cursed && Time % Hz == 0 && World.Halls[p.Team].Alive && World.Halls[p.Team].Distance(p) < 5)
                p.Heal(10);
        }
        if (Phase == "end") return;
        CombatTick();
        if (Time % 2 == 0) Explore();
        if (Tutorial != 0 && Phase == "play" && Players.Count == 1)
        {
            var trainee = Players[0];
            bool complete = Tutorial switch
            {
                1 => World.Things.Any(e => e.Team == trainee.Team && e.Kind == "Wall"),
                2 => World.Things.All(e => e.Kind != "Dummy") && trainee.Moves.Contains("Heavy strike"),
                3 => trainee.Cursed && trainee.Cool.Skip(1).All(t => t > 0),
                _ => false
            };
            if (complete) Finish("Training complete");
        }
    }

    public object View(Hero p, bool terrain, bool includeSurvey = true)
    {
        var roster = Players.Select(h => new { h.Id, h.Name, h.Team, h.Home, h.Ready, h.Bot, h.Kills, h.Deaths, alive = h.Alive });
        var common = new { Id, Seed, Tutorial, Phase, Time, Deadline, Result, Winner, host = Host?.Id, roster, feed };
        if (Phase == "lobby") return new { phase = Phase, common, p.Skills, p.Weapon };
        var team = p.Team;
        var vision = views[team];
        bool Visible(Hero h) => h == p || h.Team == p.Team || p.Cursed || p.Watching || h.Watching || h.Reveal > Time || vision.Sees(h);
        var heroes = Players.Where(h => h == p || h.Alive && Visible(h)).Select(h => new
        {
            h.Id, h.Name, h.Team, h.Layer, x = h.Pos.X, y = h.Pos.Y, ax = h.Aim.X, ay = h.Aim.Y,
            h.Hp, h.Max, h.Weapon, h.Swing, h.SwingLength, h.Shield, h.Sprinting, h.Watching,
            mounted = h.Mount is { Machine: false }, machine = h.Mount is { Machine: true } ? h.Mount.Kind : null,
            machineHp = h.Mount is { Machine: true } ? h.Mount.Hp : 0, machineMax = h.Mount is { Machine: true } ? h.Mount.Max : 0,
            flying = h.Fly > Time, moving = h.Move != default, wet = Wet(h)
        });
        var bank = banks[p.Home];
        return new
        {
            phase = Phase, common, heroes, p.Layer, p.Team, p.Home, p.Respawn, p.Skills, p.Points, p.Moves,
            p.Weapons, p.Weapon, p.Cool, p.Cargo, p.NextUse, p.Charge, p.Watching, p.Sight, p.Fly,
            p.Stamina, packSize = PackSize,
            recipes = terrain ? new { Buildings, Machines, Smith } : null,
            explored = vision.Masks[p.Layer + 1], visionSources = vision.Sources.Where(s => s.Layer == p.Layer),
            survey = p.Watching && includeSurvey ? World.Maps : null, ping = pings[team] is { } mark && mark.Until > Time ? mark : null,
            notice = Time < p.NoticeUntil ? p.Notice : "", bank = p.Team == 2 ? null : bank, capacity = Capacity(p.Home),
            built = World.Things.Where(e => e.Team == p.Home && e.Structure && e.Alive && e.ReadyAt <= Time)
                .GroupBy(e => e.Kind).ToDictionary(g => g.Key, g => g.Count()),
            warband = p.Team == 2 ? null : new { count = warbands[p.Home].Count, cap = WarbandCap, wave = NextWave },
            halls = World.Halls.Select(e => e.Public()),
            map = terrain ? World.Maps[p.Layer] : null,
            sites = World.Landmarks.Where(e => (e.Layer == p.Layer || p.Watching) && e.Count > 0 &&
                (Tutorial > 0 || e.Kind != "Book" && vision.Known.Contains(e.Id))).Select(e => e.Public()),
            things = World.Things.Where(e => e.Distance(p) < 23 && (e.Rider == 0 || e.Machine) &&
                (e.Team == p.Team || e.Kind == "Hall" || vision.Sees(e)) &&
                (e.Kind != "Mushroom" || p.Skills[1] >= 2) && (e.Kind != "Bloom" || p.Skills[1] >= 4))
                .Select(e => e.Public()),
            effects = Effects(p)
        };
    }
}
