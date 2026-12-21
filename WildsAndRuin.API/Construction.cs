using System.Numerics;

namespace WildsAndRuin;

public sealed partial class Match
{
    // Endgame recipes need finished buildings and cave crystal (Mining 4) instead of waiting for the clock.
    record Recipe(int Wood, int Ore, int Hp = 0, int Seconds = 0, int Limit = 0, int Crystal = 0, string? Needs = null, int NeedCount = 1);
    static readonly Dictionary<string, Recipe> Smith = new()
    {
        ["Sword"] = new(2, 6), ["Long axe"] = new(6, 10), ["Bow"] = new(10, 2)
    };
    static readonly Dictionary<string, Recipe> Buildings = new()
    {
        ["Wall"] = new(5, 0, 180), ["Stone wall"] = new(4, 8, 450),
        ["Gate"] = new(15, 5, 300), ["Barricade"] = new(4, 0, 90),
        ["Store"] = new(25, 0, 220, 8), ["Lookout"] = new(20, 5, 200, 10),
        ["Farm"] = new(30, 0, 180, 10), ["Turret"] = new(35, 10, 280, 15, 4),
        ["Workshop"] = new(40, 20, 350, 15),
        ["House"] = new(35, 10, 240, 12, 5, Needs: "Farm"),
        ["Ballista"] = new(80, 50, 420, 20, 3, 16, "Workshop"),
        ["Barracks"] = new(120, 60, 500, 25, 1, 20, "House")
    };
    static readonly Dictionary<string, Recipe> Machines = new()
    {
        ["Ram"] = new(40, 15, 600, 30, 2), ["Catapult"] = new(180, 100, 350, 75, 1, 40, "Workshop", 3)
    };

    int Built(int team, string kind) =>
        World.Things.Count(e => e.Team == team && e.Kind == kind && e.Alive && e.ReadyAt <= Time);

    bool Unmet(Recipe price, Hero p, string name)
    {
        if (price.Needs == null) return false;
        var have = Built(p.Team, price.Needs);
        if (have >= price.NeedCount) return false;
        Notify(p, price.NeedCount == 1 ? $"{name} needs a finished {price.Needs}." :
            $"{name} needs {price.NeedCount} finished {price.Needs}s ({have}/{price.NeedCount}).");
        return true;
    }

    bool Pay(Hero p, Recipe price, int[] stock, int count)
    {
        var missing = new List<string>();
        if (stock[0] < price.Wood * count) missing.Add($"{price.Wood * count - stock[0]} wood");
        if (stock[1] < price.Ore * count) missing.Add($"{price.Ore * count - stock[1]} ore");
        if (stock[3] < price.Crystal * count) missing.Add($"{price.Crystal * count - stock[3]} crystal");
        if (missing.Count > 0)
        {
            Notify(p, $"Need {string.Join(" and ", missing)} {(stock == p.Cargo ? "in your pack." : "in storage.")}");
            return false;
        }
        stock[0] -= price.Wood * count;
        stock[1] -= price.Ore * count;
        stock[3] -= price.Crystal * count;
        return true;
    }

    static bool Segment(Entity e) => e.Kind is "Wall" or "Stone wall" or "Gate";

    void Build(Hero p, Command c)
    {
        if (c.Text == null || !Buildings.TryGetValue(c.Text, out var price) || p.Layer != 0 ||
            !World.Halls[p.Team].Alive || Wet(p) || p.Mount != null)
        { Notify(p, "Build on foot on dry ground with a standing Hall."); return; }
        if (price.Limit > 0 && Count(p.Team, c.Text) >= price.Limit)
        { Notify(p, $"Team limit: {price.Limit} {c.Text}."); return; }
        if (Unmet(price, p, c.Text)) return;
        var end = new Vector2(c.X, c.Y);
        bool wall = c.Text is "Wall" or "Stone wall";
        var start = wall && c.N == 1 ? new Vector2(c.Ax, c.Ay) : end;
        if (Vector2.Distance(start, p.Pos) > 6 || Vector2.Distance(end, p.Pos) > 6)
        { Notify(p, "Build within 6 units."); return; }
        var replace = c.Text == "Gate" ? World.Things.Find(e => e.Team == p.Team &&
            e.Kind is "Wall" or "Stone wall" && Vector2.Distance(e.Pos, end) < 1) : null;
        if (replace != null)
        {
            if (replace.Distance(p) > 6) { Notify(p, "Move closer to the wall."); return; }
            start = end = replace.Pos;
        }
        int steps = (int)MathF.Ceiling(Vector2.Distance(start, end) / 2);
        float angle = replace?.Angle ?? MathF.Atan2(end.Y - start.Y, end.X - start.X);
        var line = new List<Vector2>();
        for (int i = 0; i <= steps; i++)
        {
            var pos = Vector2.Lerp(start, end, i / (float)Math.Max(1, steps));
            if (wall && steps > 0 && (i == 0 || i == steps) && World.Things.Any(e =>
                e.Team == p.Team && Segment(e) && Vector2.Distance(e.Pos, pos) < .4f)) continue;
            if (World.Tile(pos, 0) != '.' || World.Things.Any(e => e != replace && e.Layer == 0 &&
                Vector2.Distance(e.Pos, pos) < (e.Kind == "Hall" ? 4.5f :
                    (wall || c.Text == "Gate") && Segment(e) ? 1f : e.Radius + 1.1f)) ||
                Players.Any(h => h.Layer == 0 && h.Alive && Vector2.Distance(h.Pos, pos) < 1.5f))
            { Notify(p, "Choose clear ground away from players and structures."); return; }
            line.Add(pos);
        }
        if (line.Count == 0) { Notify(p, "These segments already exist."); return; }
        if (!Pay(p, price, banks[p.Team], line.Count)) return;
        if (replace != null) World.Things.Remove(replace);
        foreach (var pos in line)
            World.Add(new(c.Text, pos, 0, p.Team, price.Hp)
            {
                Started = Time, ReadyAt = Time + price.Seconds * Hz, Angle = angle,
                Next = Time + (price.Seconds + (c.Text == "Farm" ? 15 : 0)) * Hz
            });
        obstaclesAt = -99;
        Notify(p, price.Seconds == 0 ? $"{c.Text} built." : $"{c.Text} under construction.");
    }

    void OrderMachine(Hero p, Entity workshop, string? name)
    {
        if (name == null || !Machines.TryGetValue(name, out var recipe) || workshop.Order != null ||
            !World.Halls[p.Team].Alive) { Notify(p, "Workshop unavailable."); return; }
        if (World.Things.Count(e => e.Team == p.Team && (e.Kind == name || e.Order == name)) >= recipe.Limit)
        { Notify(p, $"Team limit: {recipe.Limit} {name}."); return; }
        if (Unmet(recipe, p, name)) return;
        if (!Pay(p, recipe, banks[p.Team], 1)) return;
        workshop.Order = name;
        workshop.Work = 0;
        workshop.Duration = recipe.Seconds * Hz;
        Notify(p, $"{name} ordered. Allies nearby help build it.");
    }

    void Production()
    {
        foreach (var e in World.Things.Where(e => e.Order != null || e.Kind == "Farm" && e.Next <= Time).ToArray())
        {
            if (e.Kind == "Farm")
            {
                e.Cargo[2] = Math.Min(12, e.Cargo[2] + 3);
                e.Next = Time + 15 * Hz;
                continue;
            }
            int helpers = Players.Count(h => h.Alive && h.Team == e.Team && h.Distance(e) <= 4);
            e.Work = Math.Min(e.Duration, e.Work + Math.Clamp(helpers, 1, 3));
            if (e.Work < e.Duration) continue;
            for (int i = 0; i < 16; i++)
            {
                var angle = i * MathF.PI / 8;
                var pos = e.Pos + new Vector2(MathF.Cos(angle), MathF.Sin(angle)) * 2.4f;
                if (World.Tile(pos, 0) != '.' || World.Things.Any(t => t.Layer == 0 && (t.Solid || t.Machine) &&
                    Vector2.Distance(pos, t.Pos) < t.Radius + .7f)) continue;
                World.Add(new(e.Order!, pos, 0, e.Team, Machines[e.Order!].Hp));
                e.Work = e.Duration = 0;
                e.Order = null;
                break;
            }
        }
    }

    void SiegeAttack(Hero p, Entity machine)
    {
        bool ranged = machine.Kind == "Catapult";
        if (machine.Next > Time || ranged && p.Move != default) return;
        var target = World.Things.Where(e => e.Structure && e.Alive && e.Team != p.Team &&
            e.Distance(p) - e.Radius <= (ranged ? 14 : 1.8f) && (!ranged || e.Distance(p) >= 5) &&
            Vector2.Dot(e.Pos - p.Pos, p.Aim) >= e.Distance(p) * .75f).MinBy(e => e.Distance(p) - e.Radius);
        if (target == null) return;
        p.Swing = Time;
        p.SwingLength = Hz;
        machine.Next = Time + (ranged ? 5 : 2) * Hz;
        var damage = ranged ? 150 : 120;
        Hit(target, damage, p);
        Notify(p, $"{machine.Kind} hit {target.Kind} for {damage} · {Math.Ceiling(target.Hp)} HP left");
    }
}
