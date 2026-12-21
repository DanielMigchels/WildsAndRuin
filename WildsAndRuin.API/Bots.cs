using System.Numerics;

namespace WildsAndRuin;

public sealed class BotMind
{
    public List<Vector2> Path = [];
    public Vector2 PathGoal, Last;
    public Entity? Target;
    public string Mode = "idle";
    public int Role, Replan, Nudge, NextBuild, Spent;
    public bool Solo;
    public bool Raider => Solo || Role == 1 || Role >= 3;
    public float Side = 1;
}

// Grid search over one layer. Buildings and cave mouths are avoided; the goal itself may be blocked.
public sealed class Pathing(World world)
{
    const int N = World.Size;
    static readonly (int dx, int dy)[] Steps = [(1, 0), (-1, 0), (0, 1), (0, -1), (1, 1), (1, -1), (-1, 1), (-1, -1)];
    readonly float[] cost = new float[N * N];
    readonly int[] came = new int[N * N];
    readonly bool[] closed = new bool[N * N];
    readonly PriorityQueue<int, float> open = new();

    public static bool Blocked(World w, Vector2 p, int layer, IReadOnlyList<(Vector2 pos, float radius)> obstacles, Vector2 goal, bool dry = false)
    {
        if (w.Tile(p, layer) == '#' || dry && w.Tile(p, layer) == '~') return true;
        foreach (var (pos, radius) in obstacles)
            if (Vector2.DistanceSquared(p, pos) < radius * radius && Vector2.DistanceSquared(pos, goal) > .01f) return true;
        return false;
    }

    public List<Vector2> Route(Vector2 from, Vector2 to, float stop, int layer, IReadOnlyList<(Vector2 pos, float radius)> obstacles, bool dry = false)
    {
        Array.Fill(cost, float.MaxValue);
        Array.Clear(closed);
        open.Clear();
        int start = (int)from.Y * N + (int)from.X;
        cost[start] = 0;
        came[start] = -1;
        open.Enqueue(start, 0);
        while (open.TryDequeue(out var at, out _))
        {
            if (closed[at]) continue;
            closed[at] = true;
            int x = at % N, y = at / N;
            var center = new Vector2(x + .5f, y + .5f);
            if (Vector2.Distance(center, to) <= MathF.Max(stop, .75f))
            {
                var path = new List<Vector2>();
                for (int i = at; i != start; i = came[i]) path.Add(new(i % N + .5f, i / N + .5f));
                path.Reverse();
                return path;
            }
            foreach (var (dx, dy) in Steps)
            {
                int nx = x + dx, ny = y + dy;
                if (nx < 0 || ny < 0 || nx >= N || ny >= N) continue;
                var next = new Vector2(nx + .5f, ny + .5f);
                if (Blocked(world, next, layer, obstacles, to, dry)) continue;
                if (dx != 0 && dy != 0 && (Blocked(world, new(x + dx + .5f, y + .5f), layer, obstacles, to, dry) ||
                    Blocked(world, new(x + .5f, y + dy + .5f), layer, obstacles, to, dry))) continue;
                int index = ny * N + nx;
                var g = cost[at] + (dx != 0 && dy != 0 ? 1.414f : 1) * (world.Tile(next, layer) == '~' ? 3 : 1);
                if (g >= cost[index]) continue;
                cost[index] = g;
                came[index] = at;
                open.Enqueue(index, g + Vector2.Distance(next, to));
            }
        }
        return [];
    }
}

public sealed partial class Match
{
    static readonly int[] SkillOrder = [0, 4, 2, 0, 4, 2, 6];
    Pathing? pathing;
    readonly List<(Vector2 pos, float radius)>[] obstacles = [[], []];
    int obstaclesAt = -99;

    void Equip(Hero p)
    {
        var team = Players.Where(h => h.Bot && h.Team == p.Team).ToList();
        p.Mind = new BotMind { Role = team.IndexOf(p), Solo = team.Count == 1 };
        p.Skills = [4, 2, 4, 2, 4, 2, 2];
    }

    void Refresh()
    {
        if (Time - obstaclesAt < 10) return;
        obstaclesAt = Time;
        for (int team = 0; team < obstacles.Length; team++)
        {
            var blocked = obstacles[team];
            blocked.Clear();
            foreach (var e in World.Things)
                if (e.Solid && !(e.Kind == "Gate" && e.Team == team))
                    blocked.Add((e.Pos, e.Radius + .6f));
            foreach (var e in World.Landmarks)
                if (e.Kind is "Cave" or "Incline") blocked.Add((e.Pos, 1.3f));
        }
    }

    // Layer matters only for the surface; bots never leave it.
    bool Clear(Hero p, Vector2 to)
    {
        var steps = (int)(Vector2.Distance(p.Pos, to) / .4f) + 1;
        for (int i = 1; i <= steps; i++)
            if (Pathing.Blocked(World, Vector2.Lerp(p.Pos, to, i / (float)steps), p.Layer, obstacles[p.Team], to, true)) return false;
        return true;
    }

    void GoTo(Hero p, BotMind m, Vector2 goal, float stop)
    {
        if (Vector2.Distance(p.Pos, goal) <= stop) return;
        if (Vector2.Distance(p.Pos, goal) < 14 && Clear(p, goal))
        {
            p.Move = Direction(goal.X - p.Pos.X, goal.Y - p.Pos.Y);
            return;
        }
        if (m.Replan <= Time || Vector2.Distance(m.PathGoal, goal) > 2.5f)
        {
            pathing ??= new(World);
            m.Path = pathing.Route(p.Pos, goal, stop, p.Layer, obstacles[p.Team], true);
            if (m.Path.Count == 0 && p.Mount == null)
                m.Path = pathing.Route(p.Pos, goal, stop, p.Layer, obstacles[p.Team]);
            m.PathGoal = goal;
            m.Replan = Time + 30 + p.Id % 10;
        }
        while (m.Path.Count > 0 && Vector2.Distance(p.Pos, m.Path[0]) < .6f) m.Path.RemoveAt(0);
        for (int i = Math.Min(m.Path.Count - 1, 8); i > 0; i--)
            if (Clear(p, m.Path[i])) { m.Path.RemoveRange(0, i); break; }
        var next = m.Path.Count > 0 ? m.Path[0] : goal;
        p.Move = Direction(next.X - p.Pos.X, next.Y - p.Pos.Y);
    }

    Entity? Foe(Hero p, BotMind m)
    {
        var sight = 11 + p.Skills[5];
        var hero = Players.Where(h => h.Alive && h.Layer == p.Layer && h.Team != p.Team &&
            (Phase == "hunt" || h.Distance(p) <= sight)).MinBy(h => h.Distance(p));
        if (hero != null && (Phase == "hunt" || hero.Distance(p) <= 7)) return hero;
        var building = World.Things.Where(e => e.Layer == p.Layer && e.Team is 0 or 1 && e.Team != p.Team && e.Alive &&
            (e.Structure && e.Kind != "Hall" || e.Machine) && e.Distance(p) < (m.Raider ? 9 : 5)).MinBy(e => e.Distance(p));
        return hero ?? building;
    }

    void Think(Hero p)
    {
        var m = p.Mind!;
        p.LastInput = Time;
        p.Move = default;
        p.Attack = p.Tap = false;
        Refresh();
        if (p.Points > 0) Action(p, new("skill", N: SkillOrder[m.Spent++ % SkillOrder.Length]));
        var hall = World.Halls[p.Home];
        if ((Time + p.Id) % 8 == 0 || m.Mode == "idle" || m.Target is { Count: 0 }) Decide(p, m, hall);
        if (Wet(p) && m.Target != null && m.Target.Distance(p) < 4)
        {
            var shore = m.Target.Pos;
            if (World.Tile(shore, 0) == '~') shore = hall.Pos;
            p.Move = Direction(shore.X - p.Pos.X, shore.Y - p.Pos.Y);
            return;
        }
        switch (m.Mode)
        {
            case "fight" when m.Target is { Alive: true } foe:
                Fight(p, m, foe);
                break;
            case "crew" when m.Target is { Alive: true } vehicle:
                if (vehicle.Distance(p) > 2) GoTo(p, m, vehicle.Pos, 1.5f);
                else { Action(p, new("use", Id: vehicle.Id)); m.Mode = "idle"; m.Replan = 0; }
                break;
            case "order" when m.Target is { Alive: true } workshop:
                if (workshop.Distance(p) > workshop.Radius + 1.8f) GoTo(p, m, workshop.Pos, workshop.Radius + 1.3f);
                else
                {
                    var kind = Count(p.Team, "Ram") > 0 && Count(p.Team, "Catapult") == 0 ? "Catapult" : "Ram";
                    Action(p, new("use", kind, workshop.Id));
                    m.Mode = "idle";
                }
                break;
            case "escort" when m.Target is { Alive: true } ally:
                GoTo(p, m, ally.Pos, 2.3f);
                break;
            case "guard":
                if (hall.Distance(p) > 6) GoTo(p, m, hall.Pos, 4);
                break;
            case "rest":
                if (hall.Distance(p) > 4.5f) GoTo(p, m, hall.Pos, 3.5f);
                else if (p.Hp < p.Max * .6f && banks[p.Home][2] > 0) Action(p, new("use", "heal", hall.Id));
                break;
            case "deliver":
                if (hall.Distance(p) > hall.Radius + 1.6f) GoTo(p, m, hall.Pos, hall.Radius + 1.2f);
                else
                {
                    Action(p, new("use", Id: hall.Id));
                    Fortify(p, m, hall);
                    m.Mode = "idle";
                }
                break;
            case "gather" when m.Target is { Count: > 0 } node:
                if (node.Distance(p) > 1.6f) GoTo(p, m, node.Pos, 1.3f);
                else Action(p, new("use", Id: node.Id));
                break;
            default:
                m.Mode = "idle";
                break;
        }
        if (p.Move != default && !p.Attack) p.Aim = p.Move;
        if ((Time + p.Id) % 20 == 0)
        {
            if (p.Move != default && Vector2.Distance(p.Pos, m.Last) < .8f)
            {
                m.Replan = 0;
                m.Nudge = Time + 10;
                m.Side = -m.Side;
            }
            m.Last = p.Pos;
        }
        if (m.Nudge > Time && p.Move != default) p.Move = new(-p.Move.Y * m.Side, p.Move.X * m.Side);
    }

    void Decide(Hero p, BotMind m, Entity hall)
    {
        var enemy = World.Halls[1 - p.Home];
        var foe = Foe(p, m);
        if (p.Mount is { Machine: true })
        {
            if (!enemy.Alive) { Dismount(p); m.Mode = "idle"; return; }
            m.Mode = "fight";
            m.Target = World.Things.Where(e => e.Team == enemy.Team && e.Solid && e.Distance(p) < 4)
                .MinBy(e => e.Distance(p) - e.Radius) ?? enemy;
            return;
        }
        var bank = banks[p.Team];
        var workshop = World.Things.Find(e => e.Team == p.Team && e.Kind == "Workshop");
        var machine = World.Things.Where(e => e.Team == p.Team && e.Machine && e.Rider == 0).MinBy(e => e.Distance(p));
        var crew = Players.Where(h => h.Team == p.Team && h.Mount is { Machine: true }).MinBy(h => h.Distance(p));
        // In large games send skirmishers first; keep a reserve for the siege.
        bool siege = Players.Count < 7 || Time >= 18 * 60 * Hz || enemy.Hp < enemy.Max * .5f;
        // Give raiders a common regroup window instead of sending each respawn straight back.
        bool raid = enemy.Alive && (!hall.Alive || m.Raider && (siege || m.Solo || m.Role is 1 or 3 || crew != null) && Time >= 120 * Hz &&
            ((Time - 120 * Hz) % (150 * Hz) < 105 * Hz || crew != null || enemy.Distance(p) < 12));
        if (raid && enemy.Distance(p) < 10)
        { m.Mode = "fight"; m.Target = foe is { Structure: true } && foe.Distance(p) < 3 ? foe : enemy; return; }
        if (raid && machine != null && (m.Solo || m.Role == 1 || machine.Distance(p) < 8))
        { m.Mode = "crew"; m.Target = machine; return; }
        if (raid && crew != null && (foe == null || foe.Distance(crew) > 5))
        { m.Mode = "escort"; m.Target = crew; return; }
        var weak = hall.Alive && p.Hp < p.Max * (m.Mode == "rest" ? .9f : .4f);
        if (weak && (foe == null || foe.Distance(p) > 3)) { m.Mode = "rest"; m.Target = hall; return; }
        if (foe != null) { m.Mode = "fight"; m.Target = foe; return; }
        if (Phase == "hunt") { m.Mode = "idle"; return; }
        if (siege && workshop is { Order: null } && workshop.ReadyAt <= Time && m.Role == 0 && hall.Alive)
        {
            var rams = Count(p.Team, "Ram");
            var cat = rams > 0 && Count(p.Team, "Catapult") == 0;
            var price = Machines[cat ? "Catapult" : "Ram"];
            if ((cat || rams < price.Limit) && bank[0] >= price.Wood && bank[1] >= price.Ore)
            { m.Mode = "order"; m.Target = workshop; return; }
        }
        if (raid) { m.Mode = "fight"; m.Target = enemy; return; }
        if (!hall.Alive) { m.Mode = "idle"; return; }
        var full = bank.Sum() >= Capacity(p.Team) - 5;
        if (full && (StoreCount(p.Team) >= 2 || bank[0] < 25) || m.Role == 2 && Time > 120 * Hz)
        { m.Mode = "guard"; m.Target = hall; return; }
        if (p.Cargo.Sum() >= 20 || full || workshop == null && bank[0] >= 40 && bank[1] >= 20)
        { m.Mode = "deliver"; m.Target = hall; return; }
        var ore = bank[1] + p.Cargo[1] < (bank[0] + p.Cargo[0]) / 2 + (m.Role % 2) * 8;
        var want = ore ? "Ore" : "Tree";
        var node = World.Things.Where(e => e.Layer == 0 && e.Count > 0 &&
            (e.Kind == want || e.Kind == "Loot" && e.Cargo.Sum() > 0) && e.Distance(p) < 65)
            .MinBy(e => e.Distance(p) - (e.Kind == "Loot" ? 6 : 0));
        if (node != null) { m.Mode = "gather"; m.Target = node; return; }
        if (p.Cargo.Sum() > 0 && hall.Alive) { m.Mode = "deliver"; m.Target = hall; return; }
        m.Mode = "guard";
    }

    void Fight(Hero p, BotMind m, Entity target)
    {
        var arm = Arms[p.Weapon];
        var aim = Direction(target.Pos.X - p.Pos.X, target.Pos.Y - p.Pos.Y);
        var gap = Vector2.Distance(p.Pos, target.Pos) - target.Radius;
        if (aim != default) p.Aim = aim;
        if (p.Mount is { Machine: true } machine)
        {
            var range = machine.Kind == "Ram" ? 1.8f : 14;
            if (gap > range) GoTo(p, m, target.Pos, target.Radius + range * .8f);
            else if (machine.Kind == "Catapult" && target.Distance(p) < 5) p.Move = -aim;
            else p.Attack = true;
            return;
        }
        var ranged = arm.Reach >= 8;
        var hold = ranged ? 4.5f : arm.Reach * .6f;
        if (gap > hold) GoTo(p, m, target.Pos, hold + target.Radius);
        else if (ranged && gap < 2.5f) p.Move = -aim;
        p.Attack = p.Tap = gap <= (ranged ? 7 : arm.Reach);
    }

    void Fortify(Hero p, BotMind m, Entity hall)
    {
        if (m.NextBuild > Time) return;
        m.NextBuild = Time + 3 * Hz;
        var bank = banks[p.Home];
        var kind = Count(p.Team, "Workshop") == 0 ? "Workshop" :
            StoreCount(p.Home) < 2 && bank.Sum() > Capacity(p.Home) * .7f ? "Store" :
            bank[0] >= 95 && bank[1] >= 40 && Count(p.Home, "Turret") < 2 ? "Turret" : null;
        if (kind == null) return;
        var around = MathF.Atan2(p.Pos.Y - hall.Pos.Y, p.Pos.X - hall.Pos.X) + (Hash(Time, p.Id) - .5f) * 1.8f;
        var pos = hall.Pos + new Vector2(MathF.Cos(around), MathF.Sin(around)) * 5.4f;
        Build(p, new("place", kind, X: pos.X, Y: pos.Y));
    }

    int Count(int team, string kind) => World.Things.Count(e => e.Team == team && e.Kind == kind && e.Alive);
    int StoreCount(int team) => Count(team, "Store");

    static float Hash(int a, int b) => (uint)(a * 73856093 ^ b * 19349663) % 1000 / 1000f;
}
