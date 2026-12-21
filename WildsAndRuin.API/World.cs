using System.Numerics;

namespace WildsAndRuin;

public class Entity(string kind, Vector2 pos, int layer = 0, int team = -1, float health = 0)
{
    public int Id;
    public string Kind = kind;
    public Vector2 Pos = pos;
    public int Team = team, Layer = layer;
    public float Hp = health, Max = health;
    public int Count = 1, Full, Next, Rider, Started, ReadyAt, Work, Duration;
    public string? Order;
    public float Angle;
    public bool Machine => Kind is "Ram" or "Catapult";
    public bool Structure => Kind is "Hall" or "Turret" or "Store" or "Wall" or "Stone wall" or "Gate" or "Workshop" or "Farm"
        or "Lookout" or "Barricade" or "House" or "Ballista" or "Barracks";
    public int[] Cargo = [0, 0, 0, 0];
    public bool Alive => Hp > 0;
    public float Radius => Kind == "Hall" ? 1.9f : Structure ? 1 : .5f;
    public float Distance(Entity other) => Layer == other.Layer ? Vector2.Distance(Pos, other.Pos) : float.MaxValue;
    public bool Solid => Structure && Alive;
    public object Public() => new { Id, Kind, x = Pos.X, y = Pos.Y, Team, Hp, Max, Rider, Count, Full,
        Layer, Started, ReadyAt, Order, Work, Duration, Angle, food = Cargo[2], load = Cargo[0] + Cargo[1] + Cargo[3] };
}

// Gatherers fetch resources for their house; warriors trained by a Barracks rally at home and march in waves.
public sealed class Grunt(Vector2 pos, int team, int house, bool warrior = false)
    : Entity(warrior ? "Warrior" : "Grunt", pos, 0, team, warrior ? 100 : 70)
{
    public readonly int House = house;
    public bool Warrior => Kind == "Warrior";
    public string Mode = warrior ? "rally" : "gather";
    public Entity? Target;
    public List<Vector2> Path = [];
    public Vector2 PathGoal, Last = pos, Home = pos;
    public int Replan, Wait;
    public readonly Dictionary<int, int> Skip = [];
}

public sealed class Hero() : Entity("Hero", default, team: 0)
{
    public string Name = "", Weapon = "Knife", Notice = "";
    public int Home, Kills, Deaths, Points, Respawn, Fly, Ward, Reveal, Sight, NextUse, LastInput, NoticeUntil, Swing, Deliveries;
    public float Shield, Stamina = 100;
    public bool Sprint, Sprinting, Exhausted;
    public int RecoverAt, SwingLength, NextPing;
    public int[] Skills = new int[7], Cool = new int[5];
    public bool Ready, Attack, Tap, Watching, AtGate, Bot;
    public BotMind? Mind;
    public Vector2 Move, Aim = Vector2.UnitX, Landing;
    public Entity? Mount;
    public float Charge;
    public readonly List<string> Moves = [];
    public readonly List<string> Weapons = ["Knife"];
    public readonly List<string> KeptMoves = [];
    public string KeptWeapon = "Knife";
    public bool Cursed => Team == 2;
    public float Damage(float amount) => amount * (1 + Skills[4] * .05f);
    public void Heal(float amount) => Hp = Math.Min(Max, Hp + amount);

    public void Reset()
    {
        Home = Team = Layer = Kills = Deaths = Points = Respawn = Fly = Ward = Reveal = Sight =
            NextUse = LastInput = NoticeUntil = Swing = Deliveries = 0;
        Shield = Charge = Hp = Max = 0;
        Tap = Attack = Ready = Watching = AtGate = false;
        Mount = null;
        Move = default;
        Aim = Vector2.UnitX;
        Skills = new int[7];
        Cool = new int[5];
        Cargo = [0, 0, 0, 0];
        Weapon = "Knife";
        Stamina = 100;
        RecoverAt = SwingLength = NextPing = 0;
        Sprint = Sprinting = Exhausted = false;
        Moves.Clear();
        Weapons.Clear();
        Weapons.Add("Knife");
        KeptMoves.Clear();
        KeptWeapon = "Knife";
    }
}

public sealed class World
{
    public const int Size = 96;
    public readonly Dictionary<int, string[]> Maps = [];
    public readonly List<Entity> Things = [];
    public readonly Entity[] Halls = new Entity[2];
    public readonly List<Entity> Landmarks = [];
    int serial;
    public Entity Add(Entity e)
    {
        e.Id = --serial;
        Things.Add(e);
        return e;
    }

    public bool Inside(Vector2 p) => p.X >= 1 && p.Y >= 1 && p.X < Size - 1 && p.Y < Size - 1;

    public char Tile(Vector2 p, int layer) => !Inside(p) ? '#' : Maps[layer][(int)p.Y][(int)p.X];

    static float Hash(int x, int y, int seed)
    {
        unchecked
        {
            var h = (uint)(x * 374761393 + y * 668265263 + seed * 1442695041);
            h = (h ^ (h >> 13)) * 1274126177u;
            return ((h ^ (h >> 16)) & 0xFFFFFF) / 16777216f;
        }
    }

    static float Noise(float x, float y, int seed)
    {
        int ix = (int)MathF.Floor(x), iy = (int)MathF.Floor(y);
        float fx = x - ix, fy = y - iy;
        fx *= fx * (3 - 2 * fx);
        fy *= fy * (3 - 2 * fy);
        var top = Hash(ix, iy, seed) + (Hash(ix + 1, iy, seed) - Hash(ix, iy, seed)) * fx;
        var bottom = Hash(ix, iy + 1, seed) + (Hash(ix + 1, iy + 1, seed) - Hash(ix, iy + 1, seed)) * fx;
        return top + (bottom - top) * fy;
    }

    static float Fbm(float x, float y, int seed) =>
        .55f * Noise(x * .06f, y * .06f, seed) + .3f * Noise(x * .13f, y * .13f, seed + 7) +
        .15f * Noise(x * .29f, y * .29f, seed + 13);

    static float Bump(float x, float y, float cx, float cy, float radius) =>
        MathF.Max(0, 1 - MathF.Sqrt((x - cx) * (x - cx) + (y - cy) * (y - cy)) / radius);

    static bool[,] Flood(char[][] map, Vector2 start)
    {
        var seen = new bool[Size, Size];
        var queue = new Queue<(int x, int y)>();
        queue.Enqueue(((int)start.X, (int)start.Y));
        seen[(int)start.Y, (int)start.X] = true;
        while (queue.Count > 0)
        {
            var (x, y) = queue.Dequeue();
            foreach (var (dx, dy) in new[] { (1, 0), (-1, 0), (0, 1), (0, -1) })
            {
                int nx = x + dx, ny = y + dy;
                if (nx < 0 || ny < 0 || nx >= Size || ny >= Size || seen[ny, nx] || map[ny][nx] != '.') continue;
                seen[ny, nx] = true;
                queue.Enqueue((nx, ny));
            }
        }
        return seen;
    }

    // Cut a three-tile pass from an isolated spot through the mountains to the nearest reachable ground.
    static void Pass(char[][] map, bool[,] reached, Vector2 from, int seed)
    {
        var dist = new float[Size, Size];
        var prev = new (int x, int y)[Size, Size];
        for (int y = 0; y < Size; y++)
            for (int x = 0; x < Size; x++) dist[y, x] = float.MaxValue;
        var queue = new PriorityQueue<(int x, int y), float>();
        int sx = (int)from.X, sy = (int)from.Y;
        dist[sy, sx] = 0;
        queue.Enqueue((sx, sy), 0);
        while (queue.TryDequeue(out var cur, out var cost))
        {
            if (cost > dist[cur.y, cur.x]) continue;
            if (reached[cur.y, cur.x])
            {
                for (var at = cur; at != (sx, sy); at = prev[at.y, at.x])
                    foreach (var (dx, dy) in new[] { (0, 0), (1, 0), (-1, 0), (0, 1), (0, -1) })
                    {
                        int x = at.x + dx, y = at.y + dy;
                        if (x > 2 && y > 2 && x < Size - 3 && y < Size - 3) map[y][x] = '.';
                    }
                map[sy][sx] = map[sy][sx] == '#' ? '.' : map[sy][sx];
                return;
            }
            foreach (var (dx, dy) in new[] { (1, 0), (-1, 0), (0, 1), (0, -1) })
            {
                int nx = cur.x + dx, ny = cur.y + dy;
                if (nx < 3 || ny < 3 || nx >= Size - 3 || ny >= Size - 3) continue;
                var next = cost + (map[ny][nx] != '.' ? 3 + 2 * Hash(nx, ny, seed + 5) : 1);
                if (next >= dist[ny, nx]) continue;
                dist[ny, nx] = next;
                prev[ny, nx] = cur;
                queue.Enqueue((nx, ny), next);
            }
        }
    }

    char[][] Surface(int seed)
    {
        var map = new char[Size][];
        var peaks = Landmarks.Where(e => e.Kind is "Cave" or "Incline")
            .Select(e => e.Pos + new Vector2(4, -3)).ToArray();
        var open = new List<(Vector2 pos, float radius)> { (Halls[0].Pos, 9), (Halls[1].Pos, 9) };
        foreach (var site in Landmarks.Where(e => e.Layer == 0))
            open.Add((site.Pos, site.Kind switch { "Cave" or "Incline" => 1.9f, "Shrine" => 9.5f, "Blacksmith" => 4.5f, _ => 3.6f }));
        for (int y = 0; y < Size; y++)
        {
            map[y] = new char[Size];
            for (int x = 0; x < Size; x++)
            {
                float px = x + .5f, py = y + .5f;
                var elevation = Fbm(px, py, seed);
                foreach (var peak in peaks) elevation = MathF.Max(elevation, Bump(px, py, peak.X, peak.Y, 12));
                var rock = elevation > .645f;
                var clear = open.Any(o => Vector2.Distance(o.pos, new(px, py)) < o.radius);
                if (clear) rock = false;
                rock |= x < 2 || y < 2 || x >= Size - 2 || y >= Size - 2;
                var water = Fbm(px, py, seed + 381) < .31f;
                map[y][x] = rock ? '#' : !clear && water ? '~' : '.';
            }
        }
        foreach (var target in Landmarks.Where(e => e.Layer == 0).Select(e => e.Pos).Append(Halls[1].Pos))
        {
            var reached = Flood(map, Halls[0].Pos);
            if (!reached[(int)target.Y, (int)target.X]) Pass(map, reached, target, seed);
        }
        return map;
    }

    char[][] Paths(int layer, Random rng)
    {
        bool high = layer == 1;
        var map = Enumerable.Range(0, Size).Select(_ => new string('#', Size).ToCharArray()).ToArray();
        var rooms = Landmarks.Where(e => e.Layer == layer).Select(e => e.Pos).ToList();
        for (int i = 0; i < 13; i++) rooms.Add(new(rng.Next(7, 89), rng.Next(7, 89)));
        void Carve(Vector2 center, float radius)
        {
            for (int y = Math.Max(3, (int)(center.Y - radius)); y <= Math.Min(Size - 4, center.Y + radius); y++)
                for (int x = Math.Max(3, (int)(center.X - radius)); x <= Math.Min(Size - 4, center.X + radius); x++)
                    if (Vector2.DistanceSquared(center, new(x + .5f, y + .5f)) <= radius * radius) map[y][x] = '.';
        }
        void Connect(Vector2 a, Vector2 b)
        {
            var bend = (a + b) / 2 + new Vector2(rng.Next(-13, 14), rng.Next(-13, 14));
            bend = Vector2.Clamp(bend, new(5), new(Size - 5));
            var width = high ? rng.Next(2, 5) : rng.Next(2, 4);
            for (int i = 0; i <= 150; i++)
            {
                float t = i / 150f;
                Carve(Vector2.Lerp(Vector2.Lerp(a, bend, t), Vector2.Lerp(bend, b, t), t), width);
            }
        }
        // Join each chamber to the existing network, then cut independent loops.
        for (int i = 0; i < rooms.Count; i++)
        {
            var room = rooms[i];
            Carve(room, high ? rng.Next(8, 16) : rng.Next(4, 9));
            if (i > 0) Connect(room, rooms.Take(i).MinBy(p => Vector2.DistanceSquared(room, p)));
        }
        for (int i = 0; i < 5; i++) Connect(rooms[i], rooms[^(i + 1)]);
        var seen = Flood(map, rooms[0]);
        foreach (var room in rooms)
            if (!seen[(int)room.Y, (int)room.X]) Pass(map, seen, room, rng.Next());
        return map;
    }

    public World(int seed, bool curse, int tutorial)
    {
        var rng = new Random(seed);
        Entity Site(string kind, int x, int y, int layer = 0, int hp = 0)
        {
            var e = Add(new(kind, new(x + .5f, y + .5f), layer, health: hp));
            Landmarks.Add(e);
            return e;
        }
        Halls[0] = Add(new("Hall", new(8, 8), 0, 0, 2400));
        Halls[1] = Add(new("Hall", new(88, 88), 0, 1, tutorial > 0 ? 220 : 2400));
        Vector2 Spot(int layer)
        {
            int start = rng.Next(76 * 76);
            for (int n = 0; n < 76 * 76; n++)
            {
                var index = (start + n * 853) % (76 * 76);
                var p = new Vector2(10.5f + index % 76, 10.5f + index / 76);
                if (Halls.All(h => Vector2.Distance(h.Pos, p) >= 23) &&
                    Landmarks.All(e => e.Layer != layer || Vector2.Distance(e.Pos, p) >= 11)) return p;
            }
            throw new InvalidOperationException("No clear landmark position.");
        }
        Entity RandomSite(string kind, int layer = 0, int hp = 0)
        {
            var pos = Spot(layer);
            return Site(kind, (int)pos.X, (int)pos.Y, layer, hp);
        }
        if (tutorial > 0) Site("Blacksmith", 48, 48);
        else RandomSite("Blacksmith");
        for (int i = 0; i < 6; i++)
        {
            bool cave = i < 3;
            var pos = i == 0 && tutorial > 0 ? new Vector2(19.5f) : Spot(0);
            Site(cave ? "Cave" : "Incline", (int)pos.X, (int)pos.Y);
            Site(cave ? "Exit" : "Descent", (int)pos.X, (int)pos.Y, cave ? -1 : 1);
        }
        RandomSite("Overlook", 1);
        if (tutorial == 3) Site("Book", 23, 23, -1);
        else if (curse) RandomSite("Book", -1);
        RandomSite("Demon", -1, 440);
        RandomSite("Shrine");
        string[] sites = ["Forge", "Grove", "Den", "Sawmill", "Watchtower"];
        rng.Shuffle(sites);
        for (int i = 0; i < sites.Length; i++)
        {
            if (i == 4 && rng.Next(2) == 0) continue;
            var site = RandomSite(sites[i], hp: sites[i] == "Den" ? 270 : 0);
            if (site.Kind == "Sawmill") site.Count = 6;
        }
        if (rng.Next(3) == 0) RandomSite("Spring");
        if (rng.Next(4) != 0) RandomSite("Collapse", -1).Count = 4;
        if (tutorial == 2) Site("Dummy", 15, 10, hp: 90);
        foreach (var layer in new[] { -1, 1 })
            Maps[layer] = Paths(layer, rng).Select(row => new string(row)).ToArray();
        var surface = Surface(seed);
        if (tutorial > 0)
            for (int y = 7; y <= 20; y++)
                for (int x = 7; x <= 20; x++)
                    if (Math.Abs(x - y) <= 2 || y == 10) surface[y][x] = '.';
        Maps[0] = surface.Select(row => new string(row)).ToArray();
        var cells = new Dictionary<(int, int, int), List<Entity>>();
        var fixedSites = new HashSet<Entity>(Landmarks);
        void Put(Entity e)
        {
            var key = (e.Layer, (int)e.Pos.X / 4, (int)e.Pos.Y / 4);
            if (!cells.TryGetValue(key, out var list)) cells[key] = list = [];
            list.Add(e);
        }
        bool Crowded(Vector2 pos, int layer, float spacing)
        {
            int cx = (int)pos.X / 4, cy = (int)pos.Y / 4;
            for (int x = cx - 2; x <= cx + 2; x++)
                for (int y = cy - 2; y <= cy + 2; y++)
                    if (cells.TryGetValue((layer, x, y), out var list) && list.Any(e =>
                        Vector2.Distance(pos, e.Pos) < (e.Kind == "Hall" ? 8 :
                            e.Kind is "Cave" or "Exit" or "Incline" or "Descent" ? 6.5f : fixedSites.Contains(e) ? 3 : spacing)))
                        return true;
            return false;
        }
        Entity Grow(string kind, Vector2 pos, int layer, int chops)
        {
            var e = Add(new(kind, pos, layer, health: kind == "Horse" ? 150 : 0) { Count = chops });
            Put(e);
            return e;
        }
        foreach (var e in Things) Put(e);
        foreach (var a in new[] { 0, 1 })
        {
            var dir = a == 0 ? 1 : -1;
            Put(Add(new("Tree", Halls[a].Pos + new Vector2(4, 2) * dir)));
            Put(Add(new("Horse", Halls[a].Pos + new Vector2(2, 6) * dir, health: 150) { Count = 8 }));
        }
        foreach (var layer in new[] { 0, -1, 1 })
        {
            for (int i = 0; i < (layer == 0 ? 650 : 350); i++)
            {
                var pos = new Vector2(rng.Next(3, 93) + .5f, rng.Next(3, 93) + .5f);
                if (Tile(pos, layer) != '.' || Crowded(pos, layer, 1.6f)) continue;
                var roll = rng.Next(100);
                var kind = roll switch
                {
                    < 3 when layer == 0 => "Horse",
                    < 23 => layer switch { -1 => "Ore", 1 => "Bloom", _ => roll < 8 ? "Mushroom" : "Berry" },
                    < 40 => "Ore",
                    _ when layer == -1 => "Crystal",
                    _ when layer == 0 => null,
                    _ => "Tree"
                };
                if (kind != null) Grow(kind, pos, layer, kind == "Horse" ? 8 : 1);
            }
        }
        // Forests: dense where the noise is high, sparse elsewhere.
        for (int i = 0; i < 6000; i++)
        {
            var pos = new Vector2(rng.Next(2, 94) + rng.NextSingle(), rng.Next(2, 94) + rng.NextSingle());
            var density = Fbm(pos.X + 91, pos.Y + 37, seed + 99);
            if (rng.NextSingle() > (density > .54f ? .92f : density > .47f ? .4f : .06f) ||
                Tile(pos, 0) != '.' || Crowded(pos, 0, 1.4f)) continue;
            Grow("Tree", pos, 0, 1);
        }
        // Ore seams hug the rock, so mining outlasts the first minutes of a crowded match.
        var reach = new bool[Size, Size];
        var open = new Queue<(int x, int y)>();
        reach[(int)Halls[0].Pos.X, (int)Halls[0].Pos.Y] = true;
        open.Enqueue(((int)Halls[0].Pos.X, (int)Halls[0].Pos.Y));
        while (open.TryDequeue(out var at))
            foreach (var (dx, dy) in new[] { (1, 0), (-1, 0), (0, 1), (0, -1) })
            {
                int nx = at.x + dx, ny = at.y + dy;
                if (nx < 0 || ny < 0 || nx >= Size || ny >= Size || reach[nx, ny] || Tile(new(nx + .5f, ny + .5f), 0) == '#') continue;
                reach[nx, ny] = true;
                open.Enqueue((nx, ny));
            }
        bool NearRock(Vector2 pos) => Enumerable.Range(-3, 7).Any(dx => Enumerable.Range(-3, 7).Any(dy =>
            Tile(pos + new Vector2(dx, dy), 0) == '#'));
        for (int i = 0; i < 9000; i++)
        {
            var pos = new Vector2(rng.Next(3, 93) + .5f, rng.Next(3, 93) + .5f);
            if (Tile(pos, 0) != '.' || !reach[(int)pos.X, (int)pos.Y] || !NearRock(pos) || Crowded(pos, 0, 1.8f)) continue;
            Grow("Ore", pos, 0, 1);
        }
        foreach (var e in Things) e.Full = e.Count;
    }
}
