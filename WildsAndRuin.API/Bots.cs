using System.Numerics;

namespace WildsAndRuin;

public sealed class BotMind
{
    public List<Vector2> Path = [];
    public Vector2 PathGoal, Last;
    public Entity? Target;
    public string Mode = "idle";
    public bool Raider;
    public int Replan, Nudge, NextBuild, Spent, Fails;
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

    public static bool Blocked(World w, Vector2 p, int layer, IReadOnlyList<(Vector2 pos, float radius)> obstacles, Vector2 goal)
    {
        if (w.Tile(p, layer) == '#') return true;
        foreach (var (pos, radius) in obstacles)
            if (Vector2.DistanceSquared(p, pos) < radius * radius && Vector2.DistanceSquared(pos, goal) > .01f) return true;
        return false;
    }

    public List<Vector2> Route(Vector2 from, Vector2 to, float stop, int layer, IReadOnlyList<(Vector2 pos, float radius)> obstacles)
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
                if (Blocked(world, next, layer, obstacles, to)) continue;
                if (dx != 0 && dy != 0 && (Blocked(world, new(x + dx + .5f, y + .5f), layer, obstacles, to) ||
                    Blocked(world, new(x + .5f, y + dy + .5f), layer, obstacles, to))) continue;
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
    List<(Vector2 pos, float radius)> obstacles = [];
    int obstaclesAt = -99;

    void Equip(Hero p)
    {
        var index = Players.Where(h => h.Bot && h.Team == p.Team).ToList().IndexOf(p);
        p.Mind = new BotMind { Raider = index % 2 == 1 };
        p.Skills = [4, 2, 4, 2, 4, 2, 2];
        p.Weapon = (index % 3) switch { 0 => "Sword", 1 => "Long axe", _ => "Bow" };
    }

    void Refresh()
    {
        if (Time - obstaclesAt < 10) return;
        obstaclesAt = Time;
        obstacles = [.. World.Things.Where(e => e.Solid).Select(e => (e.Pos, e.Radius + .6f)),
            .. World.Landmarks.Where(e => e.Kind is "Cave" or "Exit" or "Incline" or "Descent").Select(e => (e.Pos, 1.3f))];
    }

    // Layer matters only for the surface; bots never leave it.
    bool Clear(Hero p, Vector2 to)
    {
        var steps = (int)(Vector2.Distance(p.Pos, to) / .4f) + 1;
        for (int i = 1; i <= steps; i++)
            if (Pathing.Blocked(World, Vector2.Lerp(p.Pos, to, i / (float)steps), p.Layer, obstacles, to)) return false;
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
            m.Path = (pathing ??= new(World)).Route(p.Pos, goal, stop, p.Layer, obstacles);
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
            e.Kind is "Turret" or "Wall" or "Store" && e.Distance(p) < (m.Raider ? 9 : 5)).MinBy(e => e.Distance(p));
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
        if ((Time + p.Id) % 8 == 0 || m.Mode == "idle") Decide(p, m, hall);
        switch (m.Mode)
        {
            case "fight" when m.Target is { Alive: true } foe:
                Fight(p, m, foe);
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
        var weak = hall.Alive && p.Hp < p.Max * (m.Mode == "rest" ? .9f : .4f);
        if (weak && (foe == null || foe.Distance(p) > 3)) { m.Mode = "rest"; m.Target = hall; return; }
        if (foe != null) { m.Mode = "fight"; m.Target = foe; return; }
        if (Phase == "hunt") { m.Mode = "idle"; return; }
        var full = banks[p.Home].Sum() >= Capacity(p.Home) - 5;
        if (full && hall.Alive && banks[p.Home][0] >= 16 && StoreCount(p.Home) < 3 && m.Fails < 6)
        { m.Mode = "deliver"; m.Target = hall; return; }
        if (full && enemy.Alive) { m.Mode = "fight"; m.Target = enemy; return; }
        if (p.Cargo.Sum() >= 18 && hall.Alive) { m.Mode = "deliver"; m.Target = hall; return; }
        if (enemy.Alive && (m.Raider && Time > 120 * Hz || !hall.Alive)) { m.Mode = "fight"; m.Target = enemy; return; }
        var wantFood = p.Hp < p.Max * .8f;
        var node = World.Things.Where(e => e.Layer == p.Layer && e.Count > 0 && e.Distance(p) < 45 &&
            (e.Kind is "Tree" or "Loot" || wantFood && e.Kind == "Berry")).MinBy(e => e.Distance(p) - (e.Kind == "Loot" ? 6 : 0));
        if (node != null) { m.Mode = "gather"; m.Target = node; return; }
        if (p.Cargo.Sum() > 0 && hall.Alive) { m.Mode = "deliver"; m.Target = hall; return; }
        m.Mode = "idle";
    }

    void Fight(Hero p, BotMind m, Entity target)
    {
        var arm = Arms[p.Weapon];
        var aim = Direction(target.Pos.X - p.Pos.X, target.Pos.Y - p.Pos.Y);
        var gap = Vector2.Distance(p.Pos, target.Pos) - target.Radius;
        if (aim != default) p.Aim = aim;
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
        var kind = bank[0] >= 16 && StoreCount(p.Home) < 3 && bank.Sum() > Capacity(p.Home) * .7f ? "Store" :
            bank[0] >= 25 && Count(p.Home, "Turret") < 3 ? "Turret" :
            bank[0] >= 12 && Count(p.Home, "Wall") < 6 ? "Wall" : null;
        if (kind == null) return;
        var around = MathF.Atan2(p.Pos.Y - hall.Pos.Y, p.Pos.X - hall.Pos.X) + (Hash(Time, p.Id) - .5f) * 1.8f;
        var pos = hall.Pos + new Vector2(MathF.Cos(around), MathF.Sin(around)) * 5.4f;
        var before = World.Things.Count;
        Build(p, new("place", kind, X: pos.X, Y: pos.Y));
        m.Fails = World.Things.Count > before ? 0 : m.Fails + 1;
    }

    int Count(int team, string kind) => World.Things.Count(e => e.Team == team && e.Kind == kind && e.Alive);
    int StoreCount(int team) => Count(team, "Store");

    static float Hash(int a, int b) => (uint)(a * 73856093 ^ b * 19349663) % 1000 / 1000f;
}
