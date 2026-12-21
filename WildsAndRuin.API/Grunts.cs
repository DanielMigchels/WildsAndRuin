using System.Numerics;

namespace WildsAndRuin;

public sealed partial class Match
{
    const int GruntPack = 12, GruntYield = 4, GruntRespawn = 20;
    const float GruntSpeed = 4;
    readonly Dictionary<int, Grunt> crews = [];

    // Every finished house keeps one grunt on the job: it fetches wood and ore for the Hall and starts over if it falls.
    void Grunts()
    {
        var houses = World.Things.Where(e => e.Kind == "House" && e.Alive && e.ReadyAt <= Time).ToArray();
        if (houses.Length == 0 && crews.Count == 0) return;
        Refresh();
        foreach (var house in houses)
            if (!crews.ContainsKey(house.Id) && house.Next <= Time && World.Halls[house.Team].Alive) Muster(house);
        foreach (var grunt in crews.Values.ToArray()) Work(grunt);
    }

    void Muster(Entity house)
    {
        for (int i = 0; i < 16; i++)
        {
            var angle = i * MathF.PI / 8;
            var pos = house.Pos + new Vector2(MathF.Cos(angle), MathF.Sin(angle)) * 2.3f;
            if (World.Tile(pos, 0) != '.' || Pathing.Blocked(World, pos, 0, obstacles[house.Team], pos, true)) continue;
            var grunt = new Grunt(pos, house.Team, house.Id);
            World.Add(grunt);
            crews[house.Id] = grunt;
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
            else g.Wait = Time + 5 * Hz;
            return;
        }
        var node = g.Target;
        if (node is not { Count: > 0 })
        {
            node = g.Target = PickNode(g);
            if (node == null)
            {
                if (g.Cargo.Sum() > 0) g.Mode = "deliver";
                else g.Wait = Time + 3 * Hz;
                return;
            }
        }
        if (node.Distance(g) > 1.4f) { Steer(g, node.Pos, 1.2f); return; }
        g.Cargo[node.Kind == "Tree" ? 0 : 1] += Math.Min(GruntYield, GruntPack - g.Cargo.Sum());
        node.Count = 0;
        World.Things.Remove(node);
        g.Target = null;
    }

    Entity? PickNode(Grunt g)
    {
        var bank = banks[g.Team];
        var wantOre = bank[1] + g.Cargo[1] < (bank[0] + g.Cargo[0]) / 2;
        var taken = crews.Values.Select(c => c.Target?.Id ?? 0).ToHashSet();
        var origin = World.Things.Find(e => e.Id == g.House)?.Pos ?? g.Pos;
        Entity? Nearest(string kind) => World.Things.Where(e => e.Kind == kind && e.Layer == 0 && e.Count > 0 &&
            !taken.Contains(e.Id) && !(g.Skip.TryGetValue(e.Id, out var until) && until > Time) &&
            Vector2.Distance(e.Pos, origin) < 30).MinBy(e => Vector2.Distance(e.Pos, g.Pos));
        return Nearest(wantOre ? "Ore" : "Tree") ?? Nearest(wantOre ? "Tree" : "Ore");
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
        if (Pathing.Blocked(World, step, 0, obstacles[g.Team], goal, true)) { g.Replan = 0; return; }
        g.Pos = step;
        g.Angle = MathF.Atan2(dir.Y, dir.X);
    }

    void Fall(Grunt g)
    {
        if (g.Cargo.Sum() > 0) World.Add(new("Loot", g.Pos, 0) { Cargo = g.Cargo });
        g.Cargo = [0, 0, 0, 0];
        g.Count = 0;
        World.Things.Remove(g);
        crews.Remove(g.House);
        if (World.Things.Find(e => e.Id == g.House) is { } house) house.Next = Time + GruntRespawn * Hz;
    }
}
