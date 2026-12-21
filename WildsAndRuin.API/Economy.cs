using System.Numerics;

namespace WildsAndRuin;

public sealed partial class Match
{
    public const int PackSize = 50;
    int Capacity(int team) => !World.Halls[team].Alive ? 0 :
        200 + 150 * World.Things.Count(e => e.Team == team && e.Kind == "Store" && e.Alive && e.ReadyAt <= Time);

    static void Credit(Hero p, int amount)
    {
        p.Deliveries += amount;
        p.Points += p.Deliveries / 12;
        p.Deliveries %= 12;
    }

    void ClampStorage(int team)
    {
        var bank = banks[team];
        int excess = bank.Sum() - Capacity(team);
        // Food spoils first and hard-won crystal last.
        foreach (var i in new[] { 2, 1, 0, 3 })
        {
            if (excess <= 0) break;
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

    void Drop(Hero p)
    {
        if (p.Cargo.Sum() == 0) return;
        World.Add(new("Loot", p.Pos, p.Layer) { Cargo = p.Cargo });
        p.Cargo = [0, 0, 0, 0];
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
        if (Time < p.NextUse && e.Full > 1) return;
        if (e.ReadyAt > Time) { Notify(p, "Still under construction."); return; }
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
                Credit(p, delivered);
                Notify(p, delivered == 0 ? "No cargo or storage full." : $"+{delivered} to the Hall");
                break;
            case "Workshop" when e.Team == p.Team: OrderMachine(p, e, c.Text); break;
            case "Ram" or "Catapult" when e.Team == p.Team && e.Rider == 0:
                e.Rider = p.Id;
                p.Mount = e;
                p.Pos = e.Pos;
                p.Charge = 0;
                break;
            case "Farm" when e.Team == p.Team:
                int food = Math.Min(e.Cargo[2], PackSize - p.Cargo.Sum());
                e.Cargo[2] -= food;
                p.Cargo[2] += food;
                Notify(p, food > 0 ? $"+{food} food" : "No ripe food or pack full.");
                break;
            case "Overlook":
                p.Watching = true;
                p.Move = default;
                p.Attack = p.Tap = false;
                break;
            case "Tree": case "Ore": case "Crystal": case "Bloom": case "Mushroom": case "Berry": case "Sawmill":
                if (e.Kind == "Crystal" && p.Skills[3] < 4) { Notify(p, "Mining 4 required."); return; }
                if (e.Kind == "Mushroom" && p.Skills[1] < 2 || e.Kind == "Bloom" && p.Skills[1] < 4) return;
                int index = e.Kind switch { "Tree" or "Sawmill" => 0, "Ore" => 1, "Crystal" => 3, _ => 2 };
                var yield = Math.Min(PackSize - p.Cargo.Sum(), e.Kind switch
                {
                    "Sawmill" => 8, "Tree" => 5 + p.Skills[2] / 2,
                    "Ore" or "Crystal" => (e.Kind == "Crystal" ? 6 : 4) + p.Skills[3] / 2,
                    _ => (e.Kind == "Berry" ? 4 : 5) + p.Skills[1] / 2
                });
                if (yield <= 0) { Notify(p, "Pack full. Return to your Hall."); break; }
                p.Cargo[index] += yield;
                if (--e.Count == 0) World.Things.Remove(e);
                else p.NextUse = Time + 12;
                Notify(p, $"+{yield} {new[] { "wood", "ore", "food", "crystal" }[index]}");
                break;
            case "Loot":
                Transfer(e.Cargo, p.Cargo, PackSize);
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
                if (converted >= limit || (Tutorial == 0 && Players.Count(h => h.Team == p.Team) < 2))
                { Notify(p, "The book will not open for you."); break; }
                Drop(p);
                shots.RemoveAll(s => s.Owner == p);
                zones.RemoveAll(z => z.Owner == p);
                converted++;
                p.KeptMoves.Clear();
                p.KeptMoves.AddRange(p.Moves);
                p.KeptWeapon = p.Weapon;
                p.Team = 2;
                p.Hp = p.Max = 1000 + 50 * p.Skills[0];
                p.Moves.Clear();
                p.Moves.AddRange(["Fireball", "Inferno", "Ashen ward", "Flight"]);
                p.Weapon = "Ember bolt";
                p.Cool = new int[5];
                Say($"{p.Name} has betrayed their team!");
                break;
            case "Blacksmith":
                if (c.Text == "Heavy strike") { Reward(p, "Heavy strike"); break; }
                if (c.Text == null || !Smith.TryGetValue(c.Text, out var price) || p.Weapons.Contains(c.Text))
                { Notify(p, "Choose a new weapon."); break; }
                if (!Pay(p, price, p.Cargo, 1)) break;
                Credit(p, price.Wood + price.Ore);
                p.Weapons.Add(c.Text);
                p.Weapon = c.Text;
                Notify(p, $"{c.Text} equipped.");
                break;
            case "Forge":
                if (p.Weapons.Contains("Forged sword")) { Notify(p, "Already forged."); break; }
                if (p.Cargo[1] < 4) { Notify(p, "Bring 4 ore in your pack."); break; }
                p.Cargo[1] -= 4;
                Credit(p, 4);
                Reward(p, "Heavy strike", "Forged sword");
                p.Reveal = Time + 10 * Hz;
                break;
            case "Grove":
                if (c.Text == "wood")
                {
                    if (p.Cargo.Sum() >= PackSize) { Notify(p, "Pack full."); break; }
                    p.Cargo[0] += PackSize - p.Cargo.Sum();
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
                    World.Add(new("Ore", e.Pos, e.Layer));
                }
                else { p.NextUse = Time + 12; Notify(p, $"Clear rubble · {e.Count} left"); }
                break;
        }
    }
}
