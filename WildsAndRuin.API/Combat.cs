using System.Numerics;

namespace WildsAndRuin;

public sealed partial class Match
{
    record Arm(int Damage, int Interval, float Reach, float Speed);
    static readonly Dictionary<string, Arm> Arms = new()
    {
        ["Knife"] = new(12, 6, .8f, 6), ["Stalker's knife"] = new(18, 7, .8f, 6.6f),
        ["Sword"] = new(24, 11, 1.3f, 6), ["Forged sword"] = new(30, 12, 1.3f, 6),
        ["Long axe"] = new(48, 23, 1.8f, 5.4f), ["Ruin axe"] = new(56, 24, 1.8f, 5.4f),
        ["Bow"] = new(22, 16, 8, 5.7f), ["Grove bow"] = new(26, 16, 8, 5.7f),
        ["Ember bolt"] = new(70, 8, 8, 7.5f)
    };
    sealed class Shot(Hero owner, float damage, bool fireball)
    {
        public Hero Owner = owner;
        public Vector2 Pos = owner.Pos, Aim = owner.Aim;
        public int Layer = owner.Layer, Life = 16;
        public float Damage = damage;
        public bool Fireball = fireball;
    }
    record Zone(Hero Owner, Vector2 Pos, int Layer, int Start, bool Fire);
    readonly List<Shot> shots = [];
    readonly List<Zone> zones = [];

    IEnumerable<object> Effects(Hero p)
    {
        foreach (var s in shots.Where(s => s.Layer == p.Layer && Vector2.Distance(p.Pos, s.Pos) < 16))
            yield return new { x = s.Pos.X, y = s.Pos.Y, kind = s.Fireball ? "Fireball" : s.Owner.Cursed ? "Bolt" : "Arrow" };
        foreach (var z in zones.Where(z => z.Layer == p.Layer && Vector2.Distance(p.Pos, z.Pos) < 16))
            yield return new { x = z.Pos.X, y = z.Pos.Y, kind = z.Fire ? "Inferno" : "Sanctuary" };
    }

    IEnumerable<Entity> Targets(Hero p, Vector2 pos, int layer, float radius) =>
        World.Things.Concat(Players).Where(e => e.Layer == layer && e.Team != p.Team && e.Alive &&
            Vector2.Distance(pos, e.Pos) <= radius + e.Radius);

    void Basic(Hero p)
    {
        var arm = Arms[p.Weapon];
        p.Cool[0] = Time + arm.Interval;
        p.Swing = Time;
        p.SwingLength = arm.Interval;
        if (arm.Reach == 8) shots.Add(new(p, p.Damage(arm.Damage), false) { Life = p.Cursed ? 22 : 16 });
        else
        {
            bool charged = p.Charge >= 40;
            if (Melee(p, arm.Reach, arm.Damage + (charged ? 15 : 0), false) && charged) p.Charge = 0;
        }
    }

    bool Melee(Hero p, float range, float damage, bool sweep)
    {
        var foes = Targets(p, p.Pos, p.Layer, range)
            .Where(e => sweep || Vector2.Dot(e.Pos - p.Pos, p.Aim) >= e.Distance(p) * .45f)
            .OrderBy(e => e.Distance(p) - e.Radius).Take(sweep ? int.MaxValue : 1).ToArray();
        foreach (var foe in foes) Hit(foe, p.Damage(damage), p);
        return foes.Length > 0;
    }

    void Cast(Hero p, int slot, float range)
    {
        if (p.Cool[slot] > Time || slot > p.Moves.Count || Wet(p)) return;
        int seconds;
        switch (p.Moves[slot - 1])
        {
            case "Heavy strike": seconds = 8; Melee(p, 1.5f, 45, false); break;
            case "Sweeping blow": seconds = 10; Melee(p, 2, 30, true); break;
            case "Dash":
                seconds = 8;
                for (int i = 0; i < 16; i++) Walk(p, p.Aim * .25f);
                break;
            case "Second wind": seconds = 18; p.Heal(45); break;
            case "Sanctuary": seconds = 24; zones.Add(new(p, p.Pos, p.Layer, Time, false)); break;
            case "Fireball": seconds = 4; shots.Add(new(p, p.Damage(180), true) { Life = 22 }); break;
            case "Inferno":
                seconds = 10;
                zones.Add(new(p, p.Pos + p.Aim * range, p.Layer, Time, true));
                break;
            case "Ashen ward": seconds = 12; p.Shield = 400; p.Ward = Time + 6 * Hz; break;
            case "Flight":
                seconds = 12;
                p.Fly = Time + 5 * Hz;
                p.Landing = p.Pos;
                if (p.Layer == 0 && World.Tile(p.Pos, 1) != '#') p.Layer = 1;
                break;
            default: return;
        }
        p.Swing = Time;
        p.SwingLength = 8;
        p.Sprint = p.Sprinting = p.Watching = false;
        p.Cool[slot] = Time + seconds * Hz;
    }

    void CombatTick()
    {
        foreach (var s in shots.ToArray())
        {
            s.Pos += s.Aim * .5f;
            var target = Targets(s.Owner, s.Pos, s.Layer, .1f).FirstOrDefault();
            if (--s.Life > 0 && target == null && World.Tile(s.Pos, s.Layer) != '#') continue;
            shots.Remove(s);
            if (s.Fireball)
                foreach (var foe in Targets(s.Owner, s.Pos, s.Layer, 2.5f).ToArray()) Hit(foe, s.Damage, s.Owner);
            else if (target != null) Hit(target, s.Damage, s.Owner);
        }
        foreach (var z in zones.ToArray())
        {
            int age = Time - z.Start;
            if (age % Hz != 0) continue;
            if (z.Fire)
            {
                foreach (var foe in Targets(z.Owner, z.Pos, z.Layer, 4).ToArray()) Hit(foe, z.Owner.Damage(60), z.Owner);
                if (age == 3 * Hz)
                    foreach (var tree in World.Things.Where(e => e.Kind == "Tree" && e.Layer == z.Layer &&
                        Vector2.Distance(e.Pos, z.Pos) <= 4).ToArray())
                    {
                        tree.Count = 0;
                        World.Things.Remove(tree);
                    }
            }
            else
                foreach (var ally in Players.Where(h => h.Team == z.Owner.Team && h.Alive && z.Layer == h.Layer && Vector2.Distance(h.Pos, z.Pos) <= 2))
                    ally.Heal(8);
            if (age >= (z.Fire ? 5 : 4) * Hz) zones.Remove(z);
        }
        foreach (var e in World.Things.Where(t => (t.Kind is "Den" or "Demon" or "Turret" or "Ballista") && t.Next <= Time && t.ReadyAt <= Time).ToArray())
        {
            if (e.Kind == "Ballista") { Volley(e); continue; }
            var range = e.Kind == "Turret" ? 7 : 9;
            Entity? closest = Players.Where(h => h.Alive && h.Team != e.Team && h.Distance(e) <= range)
                .MinBy(h => h.Distance(e));
            if (closest == null && e.Kind == "Turret")
                closest = World.Things.Where(g => g.Kind == "Grunt" && g.Team != e.Team && g.Distance(e) <= range)
                    .MinBy(g => g.Distance(e));
            if (closest == null) continue;
            Hit(closest, e.Kind switch { "Demon" => 32, "Turret" => 14, _ => 21 }, null);
            e.Next = Time + Hz;
        }
    }

    // Ballistae only shoot siege machines; a catapult dies fast, a ram needs several volleys.
    void Volley(Entity tower)
    {
        var target = World.Things.Where(m => m.Machine && m.Alive && m.Team != tower.Team && m.Distance(tower) <= 17)
            .OrderBy(m => m.Kind == "Catapult" ? 0 : 1).ThenBy(m => m.Distance(tower)).FirstOrDefault();
        if (target == null) return;
        tower.Next = Time + 2 * Hz;
        var crew = Players.Find(h => h.Mount == target);
        Hit(target, target.Kind == "Catapult" ? 70 : 35, null);
        if (crew != null && target.Alive) Notify(crew, $"A ballista hit your {target.Kind.ToLower()} · {Math.Ceiling(target.Hp)} HP left");
    }

    void Hit(Entity e, float damage, Hero? attacker)
    {
        if (!e.Alive || Phase == "end") return;
        if (e is Hero observer) observer.Watching = false;
        // Cursed magic is made for heroes; structures keep their usual siege pace.
        if (attacker is { Cursed: true } && e.Structure) damage *= .25f;
        if (e is Hero h && h.Shield > 0)
        {
            var absorbed = Math.Min(h.Shield, damage);
            h.Shield -= absorbed;
            damage -= absorbed;
        }
        var before = e.Hp;
        e.Hp = Math.Max(0, e.Hp - damage);
        if (attacker is { Cursed: true } && e is Hero or Grunt) attacker.Heal((before - e.Hp) * .3f);
        if (e.Alive) return;
        if (e is Hero victim) { Die(victim, attacker); return; }
        if (e is Grunt fallen) { Fall(fallen); return; }
        if (e.Kind == "Hall")
        {
            ClampStorage(e.Team);
            Say($"{(e.Team == 0 ? "Blue" : "Yellow")} Hall fell!");
            Resolve();
            return;
        }
        World.Things.Remove(e);
        e.Count = 0;
        if (e.Kind == "Store") ClampStorage(e.Team);
        if (e.Kind == "House" && crews.TryGetValue(e.Id, out var worker)) Fall(worker);
        if ((e.Kind == "Horse" || e.Machine) && Players.Find(p => p.Mount == e) is { } rider) Dismount(rider);
        if (attacker == null || attacker.Cursed) return;
        if (e.Kind == "Den")
        {
            Reward(attacker, "Dash", "Stalker's knife");
            foreach (var ally in Players.Where(h => h.Team == attacker.Team && h.Alive)) ally.Heal(55);
        }
        if (e.Kind == "Demon") Reward(attacker, "Sweeping blow", "Ruin axe");
        if (e.Kind is "Demon" or "Den" or "Dummy") attacker.Points += 3;
    }

    void Die(Hero victim, Hero? killer)
    {
        victim.Hp = 0;
        victim.Deaths++;
        victim.Watching = false;
        victim.Reveal = victim.Sight = 0;
        Dismount(victim);
        Drop(victim);
        if (killer != null) { killer.Kills++; killer.Points += 2; }
        Say($"{victim.Name} fell{(killer == null ? "" : $" to {killer.Name}")}.");
        victim.Respawn = Time + 8 * Hz;
        if (!victim.Cursed) return;
        // A fallen betrayer is forgiven and respawns with their team; the book then closes for everyone this match.
        shots.RemoveAll(s => s.Owner == victim);
        zones.RemoveAll(z => z.Owner == victim);
        foreach (var book in World.Landmarks.Where(e => e.Kind == "Book")) book.Count = 0;
        World.Things.RemoveAll(e => e.Kind == "Book");
        victim.Team = victim.Home;
        victim.Shield = 0;
        victim.Cool = new int[5];
        victim.Moves.Clear();
        victim.Moves.AddRange(victim.KeptMoves);
        victim.Weapon = victim.KeptWeapon;
        Say($"{victim.Name} is back with {(victim.Home == 0 ? "Blue" : "Yellow")}.");
        Resolve();
    }
}
