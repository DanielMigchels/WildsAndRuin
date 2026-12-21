using System.Numerics;

namespace WildsAndRuin;

public sealed partial class Match
{
    int Capacity(int team) => !World.Halls[team].Alive ? 0 :
        60 + 40 * World.Things.Count(e => e.Team == team && e.Kind == "Store" && e.Alive);

    void ClampStorage(int team)
    {
        var bank = banks[team];
        int excess = bank.Sum() - Capacity(team);
        for (int i = 2; i >= 0 && excess > 0; i--)
        {
            int lost = Math.Min(excess, bank[i]);
            excess -= lost;
            bank[i] -= lost;
        }
    }

    static void Transfer(int[] from, int[] to, int capacity)
    {
        for (int i = 0; i < from.Length; i++)
        {
            int take = Math.Min(from[i], Math.Max(0, capacity - to.Sum()));
            from[i] -= take;
            to[i] += take;
        }
    }

    void Build(Hero p, Command c)
    {
        var (cost, hp) = c.Text switch { "Wall" => (6, 180), "Turret" => (25, 220), "Store" => (16, 160), _ => (0, 0) };
        if (cost == 0 || p.Layer != 0 || !World.Halls[p.Team].Alive || Wet(p))
        { Notify(p, "Build on dry ground with a standing Hall."); return; }
        var pos = new Vector2(c.X, c.Y);
        if (banks[p.Team][0] < cost) { Notify(p, "Not enough stored wood."); return; }
        if (Vector2.Distance(pos, p.Pos) > 6 || World.Tile(pos, 0) != '.' ||
            World.Things.Any(e => e.Layer == 0 && Vector2.Distance(e.Pos, pos) < (e.Kind == "Hall" ? 4.5f : e.Radius + 1.1f)) ||
            Players.Any(h => h.Layer == 0 && h.Alive && Vector2.Distance(h.Pos, pos) < 1.5f))
        { Notify(p, "Choose clear ground within 6 units."); return; }
        banks[p.Team][0] -= cost;
        World.Add(new(c.Text!, pos, 0, p.Team, hp));
        Notify(p, $"{c.Text} built.");
    }

    void Drop(Hero p)
    {
        if (p.Cargo.Sum() == 0) return;
        World.Add(new("Loot", p.Pos, p.Layer) { Cargo = p.Cargo });
        p.Cargo = [0, 0, 0];
    }

    void Reward(Hero p, string move, string? weapon = null)
    {
        if (!p.Moves.Contains(move)) p.Moves.Add(move);
        if (weapon != null && !p.Weapons.Contains(weapon)) p.Weapons.Add(weapon);
        if (weapon != null) p.Weapon = weapon;
        Notify(p, weapon == null ? $"Learned {move}" : $"{weapon} equipped · {move} learned");
    }

    void Dismount(Hero p)
    {
        if (p.Mount is not { } horse) return;
        horse.Rider = 0;
        p.Mount = null;
        p.Charge = 0;
    }

    void Interact(Hero p, Command c)
    {
        if (p.Cursed || Wet(p)) return;
        if (p.Mount != null) { Dismount(p); return; }
        var e = World.Things.Find(t => t.Id == c.Id);
        if (e == null || e.Distance(p) > e.Radius + 2 || e.Count == 0) return;
        p.NextUse = Time + 6;
        switch (e.Kind)
        {
            case "Hall" when e.Team == p.Team && e.Alive:
                if (c.Text == "heal" && banks[p.Team][2] > 0 && p.Hp < p.Max)
                {
                    banks[p.Team][2]--;
                    p.Heal(60);
                    Notify(p, "Ate provisions.");
                    break;
                }
                int amount = p.Cargo.Sum();
                Transfer(p.Cargo, banks[p.Team], Capacity(p.Team));
                int delivered = amount - p.Cargo.Sum();
                p.Deliveries += delivered;
                int points = p.Deliveries / 12;
                p.Deliveries %= 12;
                p.Points += points;
                Notify(p, delivered == 0 ? "No cargo or storage full." : $"+{delivered} to the Hall · +{points} skill points");
                break;
            case "Tree": case "Ore": case "Crystal": case "Bloom": case "Mushroom": case "Berry": case "Sawmill":
                if (e.Kind == "Crystal" && p.Skills[3] < 4) { Notify(p, "Mining 4 required."); return; }
                if (e.Kind == "Mushroom" && p.Skills[1] < 2 || e.Kind == "Bloom" && p.Skills[1] < 4) return;
                int index = e.Kind switch { "Tree" or "Sawmill" => 0, "Ore" or "Crystal" => 1, _ => 2 };
                var yield = Math.Min(24 - p.Cargo.Sum(), e.Kind switch
                {
                    "Sawmill" => 8, "Tree" => 6, "Crystal" or "Bloom" => 8, _ => 4
                });
                if (yield <= 0) { Notify(p, "Pack full. Return to your Hall."); break; }
                p.Cargo[index] += yield;
                p.NextUse = Time + (e.Kind == "Tree" ? 26 - 2 * p.Skills[2] : 14);
                var felled = --e.Count == 0;
                if (felled)
                {
                    World.Things.Remove(e);
                    p.Points++;
                }
                Notify(p, $"+{yield} {new[] { "wood", "ore", "food" }[index]}{(felled ? $" · {e.Kind.ToLower()} depleted · +1 skill point" : "")}");
                break;
            case "Loot":
                Transfer(e.Cargo, p.Cargo, 24);
                if (e.Cargo.Sum() == 0) World.Things.Remove(e);
                break;
            case "Horse" when e.Rider == 0:
                if (e.Team == -1)
                {
                    e.Count -= 1 + p.Skills[6];
                    p.NextUse = Time + 12;
                    if (e.Count > 0) { Notify(p, "Taming... interact again."); break; }
                    e.Count = 1;
                    e.Team = p.Team;
                    p.Points++;
                    Notify(p, "Tamed for your team. Interact to ride.");
                }
                else if (e.Team == p.Team)
                {
                    p.Mount = e;
                    e.Rider = p.Id;
                    e.Pos = p.Pos;
                }
                break;
            case "Spring":
                var mount = World.Things.Find(t => t.Kind == "Horse" && t.Team == p.Team && t.Distance(e) < 4);
                if (mount != null) { mount.Hp = mount.Max = 220; Notify(p, "Horse blessed · 220 HP"); }
                else Notify(p, "Bring a tamed horse to the spring.");
                break;
            case "Book":
                if (c.Text != "accept") break;
                if (converted >= limit || (Tutorial == 0 && Players.Count(h => h.Team == p.Team && !h.Ghost) < 2))
                { Notify(p, "The book will not open for you."); break; }
                Drop(p);
                shots.RemoveAll(s => s.Owner == p);
                zones.RemoveAll(z => z.Owner == p);
                converted++;
                p.Team = 2;
                p.Hp = p.Max = 350 + 15 * p.Skills[0];
                p.Moves.Clear();
                p.Moves.AddRange(["Fireball", "Inferno", "Ashen ward", "Flight"]);
                p.Weapon = "Ember bolt";
                p.Cool = new int[5];
                Say($"{p.Name} has betrayed their team!");
                break;
            case "Blacksmith": Reward(p, "Heavy strike"); break;
            case "Forge":
                if (p.Cargo[1] < 4) { Notify(p, "Bring 4 ore in your pack."); break; }
                p.Cargo[1] -= 4;
                Reward(p, "Heavy strike", "Forged sword");
                p.Reveal = Time + 10 * Hz;
                break;
            case "Grove":
                if (c.Text == "wood")
                {
                    if (p.Cargo.Sum() >= 24) { Notify(p, "Pack full."); break; }
                    p.Cargo[0] += 24 - p.Cargo.Sum();
                }
                else Reward(p, "Second wind", "Grove bow");
                e.Count = 0;
                World.Things.Remove(e);
                break;
            case "Shrine": Reward(p, "Sanctuary"); break;
            case "Watchtower": p.Sight = p.Reveal = Time + 12 * Hz; break;
            case "Collapse":
                if (--e.Count == 0)
                {
                    World.Things.Remove(e);
                    World.Add(new("Ore", e.Pos, e.Layer) { Count = 12 });
                    p.Points++;
                }
                else Notify(p, $"Clear rubble · {e.Count} left");
                break;
        }
    }
}
