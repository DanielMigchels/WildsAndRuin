using System.Numerics;

namespace WildsAndRuin;

public sealed partial class Match
{
    const int GruntPack = 12, GruntYield = 4, GruntRespawn = 20;
    const int DrillSeconds = 30, WaveSeconds = 60, WarbandCap = 50, WarriorDamage = 12;
    const float GruntSpeed = 4, WarriorAggro = 6, WarriorReach = 1, WarriorGuard = 10;
    const int Cells = World.Size * World.Size;
    static readonly (int dx, int dy)[] Around = [(1, 0), (-1, 0), (0, 1), (0, -1), (1, 1), (1, -1), (-1, 1), (-1, -1)];
    readonly Dictionary<int, Grunt> crews = [];
    readonly List<Grunt>[] warbands = [[], []];
    readonly float[][] marches = [new float[Cells], new float[Cells]];
    readonly int[] marchedAt = [-99, -99];
    readonly List<Entity> solids = [], machines = [];

    int NextWave => Time - Time % (WaveSeconds * Hz) + WaveSeconds * Hz;
    bool WaveDue => Time % (WaveSeconds * Hz) == 0;

    void Grunts()
    {
        var quarters = World.Things.Where(e => e.Kind is "House" or "Barracks" && e.Alive && e.ReadyAt <= Time).ToArray();
        if (quarters.Length == 0 && crews.Count == 0 && warbands[0].Count + warbands[1].Count == 0) return;
        Refresh();
        foreach (var house in quarters)
        {
            if (house.Kind != "House" || !World.Halls[house.Team].Alive) continue;
            if (!crews.ContainsKey(house.Id) && house.Next <= Time) Muster(house, false);
            if (warbands[house.Team].Count >= WarbandCap) continue;
            var barracks = Array.Find(quarters, e => e.Kind == "Barracks" && e.Team == house.Team);
            if (barracks == null) continue;
            var training = Time - Math.Max(house.ReadyAt, barracks.ReadyAt);
            if (training > 0 && training % (DrillSeconds * Hz) == 0) Muster(house, true);
        }
        foreach (var grunt in crews.Values)
            if (!grunt.Warrior) Work(grunt);
        if (warbands[0].Count + warbands[1].Count == 0) return;
        solids.Clear();
        machines.Clear();
        foreach (var e in World.Things)
            if (e.Layer == 0 && e.Alive && (e.Structure || e.Machine)) (e.Structure ? solids : machines).Add(e);
        for (int team = 0; team < warbands.Length; team++)
        {
            if (WaveDue && World.Halls[1 - team].Alive)
            {
                var ready = warbands[team].Where(w => w.Mode == "rally").ToList();
                foreach (var w in ready) { w.Mode = "march"; w.Target = null; }
                if (ready.Count > 0) Say($"{(team == 0 ? "Blue" : "Yellow")} warband marches · {ready.Count} warriors.");
            }
            foreach (var warrior in warbands[team].ToArray())
            {
                if (Phase == "end") return;
                Brawl(warrior);
            }
        }
    }

    void Muster(Entity house, bool warrior)
    {
        var turn = warrior ? warbands[house.Team].Count * 5 : 0;
        for (int i = 0; i < 16; i++)
        {
            var angle = (i + turn) * MathF.PI / 8;
            var pos = house.Pos + new Vector2(MathF.Cos(angle), MathF.Sin(angle)) * (warrior ? 2.8f : 2.3f);
            if (World.Tile(pos, 0) != '.' || Pathing.Blocked(World, pos, 0, obstacles[house.Team], pos, true)) continue;
            var grunt = new Grunt(pos, house.Team, house.Id, warrior);
            World.Add(grunt);
            if (warrior) warbands[house.Team].Add(grunt);
            else crews[house.Id] = grunt;
            return;
        }
    }

    void Work(Grunt g)
    {
        var hall = World.Halls[g.Team];
        if (!hall.Alive || g.Wait > Time) return;
        if ((Time + g.Id) % 60 == 0)
        {
            if (Vector2.Distance(g.Pos, g.Last) < .5f)
            {
                if (g.Mode == "gather" && g.Target is { } stuck && stuck.Distance(g) > 1.4f) { g.Skip[stuck.Id] = Time + 90 * Hz; g.Target = null; }
                g.Replan = 0;
            }
            g.Last = g.Pos;
        }
        if (g.Mode == "gather" && g.Cargo.Sum() >= GruntPack) g.Mode = "deliver";
        if (g.Mode == "deliver")
        {
            if (hall.Distance(g) > hall.Radius + 1.6f) { Steer(g, hall.Pos, hall.Radius + 1.2f); return; }
            Transfer(g.Cargo, banks[g.Team], Capacity(g.Team));
            if (g.Cargo.Sum() == 0) g.Mode = "gather";
            else if ((WaveDue && Built(g.Team, "Barracks") > 0) || PickNode(g) == null) Enlist(g);
            else g.Wait = Math.Min(NextWave, Time + 5 * Hz);
            return;
        }
        var node = g.Target;
        if (node is not { Count: > 0 })
        {
            node = g.Target = PickNode(g);
            if (node == null)
            {
                if (g.Cargo.Sum() > 0) g.Mode = "deliver";
                else Enlist(g);
                return;
            }
        }
        if (node.Distance(g) > 1.4f) { Steer(g, node.Pos, 1.2f); return; }
        g.Cargo[node.Kind == "Tree" ? 0 : 1] += Math.Min(GruntYield, GruntPack - g.Cargo.Sum());
        node.Count = 0;
        World.Things.Remove(node);
        g.Target = null;
    }

    // The same 70 HP worker keeps its house slot and any cargo the Hall couldn't take.
    void Enlist(Grunt g)
    {
        if (warbands[g.Team].Count >= WarbandCap) { g.Wait = Time + Hz; return; }
        g.Kind = "Warrior";
        g.Mode = "rally";
        g.Target = null;
        warbands[g.Team].Add(g);
    }

    // Nearby nodes are preferred, but a gatherer walks as far as it must instead of idling once its surroundings are bare.
    Entity? PickNode(Grunt g)
    {
        var bank = banks[g.Team];
        var wantOre = bank[1] + g.Cargo[1] < (bank[0] + g.Cargo[0]) / 2;
        var taken = crews.Values.Select(c => c.Target?.Id ?? 0).ToHashSet();
        var origin = World.Things.Find(e => e.Id == g.House)?.Pos ?? g.Pos;
        var enemy = World.Halls[1 - g.Team].Pos;
        return World.Things.Where(e => e.Kind is "Tree" or "Ore" && e.Layer == 0 && e.Count > 0 &&
            !taken.Contains(e.Id) && !(g.Skip.TryGetValue(e.Id, out var until) && until > Time) &&
            Dry(g.Team, e.Pos))
            .MinBy(e => (Vector2.Distance(e.Pos, enemy) <= 20, (e.Kind == "Ore") != wantOre,
                Vector2.Distance(e.Pos, g.Pos) + Vector2.Distance(e.Pos, origin) * .5f));
    }

    // Grunts never swim, so nodes across water or rock are skipped instead of searched for in vain.
    readonly bool[]?[] drylands = new bool[]?[2];
    bool Dry(int team, Vector2 pos)
    {
        const int N = World.Size;
        if (drylands[team] is not { } land)
        {
            land = drylands[team] = new bool[Cells];
            var start = World.Halls[team].Pos;
            var queue = new Queue<int>();
            for (int dy = -3; dy <= 3; dy++)
                for (int dx = -3; dx <= 3; dx++)
                {
                    int x = (int)start.X + dx, y = (int)start.Y + dy;
                    if (x < 0 || y < 0 || x >= N || y >= N || World.Maps[0][y][x] != '.' || land[y * N + x]) continue;
                    land[y * N + x] = true;
                    queue.Enqueue(y * N + x);
                }
            while (queue.TryDequeue(out var at))
                foreach (var (dx, dy) in Around.Take(4))
                {
                    int x = at % N + dx, y = at / N + dy;
                    if (x < 0 || y < 0 || x >= N || y >= N || land[y * N + x] || World.Maps[0][y][x] != '.') continue;
                    land[y * N + x] = true;
                    queue.Enqueue(y * N + x);
                }
        }
        return land[Math.Clamp((int)pos.Y, 0, N - 1) * N + Math.Clamp((int)pos.X, 0, N - 1)];
    }

    void Steer(Grunt g, Vector2 goal, float stop)
    {
        if (Vector2.Distance(g.Pos, goal) <= stop) return;
        if (g.Replan <= Time || Vector2.Distance(g.PathGoal, goal) > 2.5f)
        {
            pathing ??= new(World);
            g.Path = pathing.Route(g.Pos, goal, stop, 0, obstacles[g.Team], true);
            g.PathGoal = goal;
            g.Replan = Time + 2 * Hz;
        }
        while (g.Path.Count > 0 && Vector2.Distance(g.Pos, g.Path[0]) < .5f) g.Path.RemoveAt(0);
        var next = g.Path.Count > 0 ? g.Path[0] : goal;
        var dir = Direction(next.X - g.Pos.X, next.Y - g.Pos.Y);
        var step = g.Pos + dir * GruntSpeed / Hz;
        if (Pathing.Blocked(World, step, 0, obstacles[g.Team], goal, true)) { g.Replan = Math.Min(g.Replan, Time + Hz / 2); return; }
        g.Pos = step;
        g.Angle = MathF.Atan2(dir.Y, dir.X);
    }

    bool Fair(Grunt w, Entity e) => e.Alive && e.Layer == 0 && e.Team != w.Team && !(e is Hero { Fly: var fly } && fly > Time) &&
        (w.Mode == "march" || Vector2.Distance(e.Pos, w.Home) <= WarriorGuard);

    void Brawl(Grunt w)
    {
        if ((Time + w.Id) % 5 == 0 || w.Target is not { } current || !Fair(w, current)) w.Target = Quarry(w);
        if (w.Target is { } foe)
        {
            if (Vector2.Distance(w.Pos, foe.Pos) - foe.Radius <= WarriorReach)
            {
                w.Angle = MathF.Atan2(foe.Pos.Y - w.Pos.Y, foe.Pos.X - w.Pos.X);
                if (w.Next <= Time) { w.Next = Time + Hz; Hit(foe, WarriorDamage, null); }
            }
            else if (!Advance(w, foe.Pos) && w.Target == foe && w.Mode == "march") Advance(w, null);
            return;
        }
        if (w.Mode == "march" && World.Halls[1 - w.Team].Alive) Advance(w, null);
        else if (Vector2.Distance(w.Pos, w.Home) > 2) Advance(w, w.Home);
    }

    // Rallying warriors guard their house. Marching warriors ignore everything once they reach the enemy Hall;
    // on the way they fight whatever comes close and break the structures they bump into.
    Entity? Quarry(Grunt w)
    {
        var hall = World.Halls[1 - w.Team];
        if (w.Mode == "march" && hall.Alive && Vector2.Distance(hall.Pos, w.Pos) - hall.Radius < 8) return hall;
        Entity? best = null;
        var nearest = WarriorAggro;
        void Weigh(Entity e)
        {
            if (!Fair(w, e)) return;
            var gap = Vector2.Distance(e.Pos, w.Pos) - e.Radius;
            if (gap < nearest) { nearest = gap; best = e; }
        }
        foreach (var h in Players) Weigh(h);
        foreach (var g in warbands[1 - w.Team]) Weigh(g);
        foreach (var g in crews.Values)
            if (!g.Warrior) Weigh(g);
        foreach (var m in machines) Weigh(m);
        if (best != null || w.Mode != "march") return best;
        nearest = 1.2f;
        foreach (var s in solids) Weigh(s);
        return best;
    }

    // Warriors charge a nearby foe or follow their team's march field, and bash enemy structures that stand in the way.
    bool Advance(Grunt w, Vector2? goal)
    {
        var dir = goal is { } spot ? Direction(spot.X - w.Pos.X, spot.Y - w.Pos.Y) : Downhill(w);
        if (dir == default) return false;
        var stride = GruntSpeed / Hz;
        foreach (var step in new[] { dir, new Vector2(dir.X, 0), new Vector2(0, dir.Y) })
        {
            if (step == default) continue;
            var next = w.Pos + step * stride;
            if (World.Tile(next, 0) is '#' or '~') continue;
            var wall = Obstruction(w, next);
            if (wall == null)
            {
                w.Pos = next;
                w.Angle = MathF.Atan2(dir.Y, dir.X);
                return true;
            }
            if (wall.Team != w.Team) { w.Target = wall; return true; }
        }
        return false;
    }

    // Only moving deeper into a structure is blocked, so a warrior caught by fresh construction can still walk out.
    Entity? Obstruction(Grunt w, Vector2 pos)
    {
        foreach (var s in solids)
        {
            if (!s.Alive || s.Kind == "Gate" && s.Team == w.Team) continue;
            var reach = (s.Radius + .3f) * (s.Radius + .3f);
            var after = Vector2.DistanceSquared(s.Pos, pos);
            if (after < reach && after < Vector2.DistanceSquared(s.Pos, w.Pos)) return s;
        }
        return null;
    }

    Vector2 Downhill(Grunt w)
    {
        const int N = World.Size;
        var field = March(w.Team);
        int x = Math.Clamp((int)w.Pos.X, 0, N - 1), y = Math.Clamp((int)w.Pos.Y, 0, N - 1);
        var best = field[y * N + x];
        var pick = -1;
        foreach (var (dx, dy) in Around)
        {
            int nx = x + dx, ny = y + dy;
            if (nx < 0 || ny < 0 || nx >= N || ny >= N) continue;
            if (dx != 0 && dy != 0 && (field[y * N + nx] == float.MaxValue || field[ny * N + x] == float.MaxValue)) continue;
            if (field[ny * N + nx] < best) { best = field[ny * N + nx]; pick = ny * N + nx; }
        }
        var goal = pick < 0 ? World.Halls[1 - w.Team].Pos : new Vector2(pick % N + .5f, pick / N + .5f);
        return Direction(goal.X - w.Pos.X, goal.Y - w.Pos.Y);
    }

    // One shared distance field per team leads every warrior to the enemy Hall, so a large warband costs no extra pathfinding.
    float[] March(int team)
    {
        const int N = World.Size;
        var field = marches[team];
        if (Time - marchedAt[team] < Hz) return field;
        marchedAt[team] = Time;
        var extra = new float[Cells];
        foreach (var s in solids)
        {
            var reach = s.Radius + .4f;
            var cost = s.Team != team ? 6 : s.Kind == "Gate" ? 0 : float.MaxValue;
            for (int cy = Math.Max(0, (int)(s.Pos.Y - reach)); cy <= Math.Min(N - 1, (int)(s.Pos.Y + reach)); cy++)
                for (int cx = Math.Max(0, (int)(s.Pos.X - reach)); cx <= Math.Min(N - 1, (int)(s.Pos.X + reach)); cx++)
                    if (Vector2.DistanceSquared(new(cx + .5f, cy + .5f), s.Pos) < reach * reach)
                        extra[cy * N + cx] = Math.Max(extra[cy * N + cx], cost);
        }
        bool Open(int cx, int cy) => extra[cy * N + cx] != float.MaxValue && World.Maps[0][cy][cx] == '.';
        Array.Fill(field, float.MaxValue);
        var open = new PriorityQueue<int, float>();
        var hall = World.Halls[1 - team];
        var seed = hall.Radius + 1.5f;
        for (int cy = Math.Max(0, (int)(hall.Pos.Y - seed)); cy <= Math.Min(N - 1, (int)(hall.Pos.Y + seed)); cy++)
            for (int cx = Math.Max(0, (int)(hall.Pos.X - seed)); cx <= Math.Min(N - 1, (int)(hall.Pos.X + seed)); cx++)
                if (World.Maps[0][cy][cx] == '.' && Vector2.Distance(new(cx + .5f, cy + .5f), hall.Pos) <= seed)
                {
                    field[cy * N + cx] = 0;
                    open.Enqueue(cy * N + cx, 0);
                }
        while (open.TryDequeue(out var at, out var distance))
        {
            if (distance > field[at]) continue;
            int x = at % N, y = at / N;
            foreach (var (dx, dy) in Around)
            {
                int nx = x + dx, ny = y + dy;
                if (nx < 0 || ny < 0 || nx >= N || ny >= N || !Open(nx, ny)) continue;
                if (dx != 0 && dy != 0 && (!Open(nx, y) || !Open(x, ny))) continue;
                var next = distance + (dx != 0 && dy != 0 ? 1.414f : 1) + extra[ny * N + nx];
                if (next >= field[ny * N + nx]) continue;
                field[ny * N + nx] = next;
                open.Enqueue(ny * N + nx, next);
            }
        }
        return field;
    }

    void Fall(Grunt g)
    {
        if (g.Cargo.Sum() > 0) World.Add(new("Loot", g.Pos, 0) { Cargo = g.Cargo });
        g.Cargo = [0, 0, 0, 0];
        g.Hp = 0;
        g.Count = 0;
        World.Things.Remove(g);
        if (g.Warrior) warbands[g.Team].Remove(g);
        if (crews.GetValueOrDefault(g.House) != g) return;
        crews.Remove(g.House);
        if (World.Things.Find(e => e.Id == g.House) is { } house) house.Next = Time + GruntRespawn * Hz;
    }
}
