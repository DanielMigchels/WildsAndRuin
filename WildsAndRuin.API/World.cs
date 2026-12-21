using System.Numerics;

namespace WildsAndRuin;

public class Entity(string kind, Vector2 pos, int layer = 0, int team = -1, float health = 0)
{
    public int Id;
    public string Kind = kind;
    public Vector2 Pos = pos;
    public int Team = team, Layer = layer;
    public float Hp = health, Max = health;
    public int Count = 1, Full, Next, Rider;
    public int[] Cargo = [0, 0, 0];
    public bool Alive => Hp > 0;
    public float Radius => Kind switch { "Hall" => 1.9f, "Wall" or "Turret" or "Store" => 1, _ => .5f };
    public float Distance(Entity other) => Layer == other.Layer ? Vector2.Distance(Pos, other.Pos) : float.MaxValue;
    public bool Solid => Kind is "Hall" or "Turret" or "Store" or "Wall" && Alive;
    public object Public() => new { Id, Kind, x = Pos.X, y = Pos.Y, Team, Hp, Max, Rider, Count, Full };
}

public sealed class Hero() : Entity("Hero", default, team: 0)
{
    public string Name = "", Weapon = "Sword", Notice = "";
    public int Home, Kills, Deaths, Points, Respawn, Fly, Ward, Reveal, Sight, NextUse, Bless, LastInput, NoticeUntil, Swing, Deliveries;
    public float Shield;
    public int[] Skills = new int[7], Cool = new int[5];
    public bool Ready, Attack, Tap, Ghost, Watching, AtGate, Bot;
    public BotMind? Mind;
    public Vector2 Move, Aim = Vector2.UnitX, Landing;
    public Entity? Mount;
    public float Charge;
    public readonly List<string> Moves = [];
    public readonly List<string> Weapons = ["Knife", "Sword", "Long axe", "Bow"];
    public bool Cursed => Team == 2 && !Ghost;
    public float Damage(float amount) => amount * (1 + Skills[4] * .05f);
    public void Heal(float amount) => Hp = Math.Min(Max, Hp + amount);

    public void Reset()
    {
        Home = Team = Layer = Kills = Deaths = Points = Respawn = Fly = Ward = Reveal = Sight =
            NextUse = Bless = LastInput = NoticeUntil = Swing = Deliveries = 0;
        Shield = Charge = Hp = Max = 0;
        Tap = Attack = Ready = Ghost = Watching = AtGate = false;
        Mount = null;
        Move = default;
        Aim = Vector2.UnitX;
        Skills = new int[7];
        Cool = new int[5];
        Cargo = [0, 0, 0];
        Weapon = "Sword";
        Moves.Clear();
        Weapons.Clear();
        Weapons.AddRange(["Knife", "Sword", "Long axe", "Bow"]);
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

    // Ridges and massifs for the surface. Evaluated at a tile and its point mirror so both teams get the same land.
    static float Elevation(float x, float y, int seed)
    {
        var hall = MathF.Min(MathF.Sqrt((x - 8) * (x - 8) + (y - 8) * (y - 8)),
            MathF.Sqrt((x - 88) * (x - 88) + (y - 88) * (y - 88)));
        var calm = Math.Clamp((hall - 9) / 14, 0, 1);
        return Fbm(x, y, seed) * calm + 1.3f * (Bump(x, y, 26, 18, 8.5f) + Bump(x, y, 13, 83, 9.5f));
    }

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
                if (nx < 0 || ny < 0 || nx >= Size || ny >= Size || seen[ny, nx] || map[ny][nx] == '#') continue;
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
                        if (x > 2 && y > 2 && x < Size - 3 && y < Size - 3 && map[y][x] == '#') map[y][x] = '.';
                    }
                map[sy][sx] = map[sy][sx] == '#' ? '.' : map[sy][sx];
                return;
            }
            foreach (var (dx, dy) in new[] { (1, 0), (-1, 0), (0, 1), (0, -1) })
            {
                int nx = cur.x + dx, ny = cur.y + dy;
                if (nx < 3 || ny < 3 || nx >= Size - 3 || ny >= Size - 3) continue;
                var next = cost + (map[ny][nx] == '#' ? 3 + 2 * Hash(nx, ny, seed + 5) : 1);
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
        var open = new List<(Vector2 pos, float radius)> { (Halls[0].Pos, 9), (Halls[1].Pos, 9) };
        foreach (var site in Landmarks.Where(e => e.Layer == 0))
            open.Add((site.Pos, site.Kind switch { "Cave" or "Incline" => 1.9f, "Shrine" => 9.5f, "Blacksmith" => 4.5f, _ => 3.6f }));
        for (int y = 0; y < Size; y++)
        {
            map[y] = new char[Size];
            for (int x = 0; x < Size; x++)
            {
                float px = x + .5f, py = y + .5f;
                var rock = MathF.Max(Elevation(px, py, seed), Elevation(Size - px, Size - py, seed)) > .7f;
                if (rock && open.Any(o => Vector2.Distance(o.pos, new(px, py)) < o.radius)) rock = false;
                rock |= x < 2 || y < 2 || x >= Size - 2 || y >= Size - 2;
                var d = MathF.Min(Math.Abs(x - y), Math.Abs(x + y - 96));
                var cross = Math.Min(Math.Abs(x - 48), Math.Abs(y - 48));
                var pool = Vector2.Distance(new(x, y), new(24, 72));
                var stream = MathF.Abs(x + y - 96 + 13 * MathF.Sin(y * .17f + seed % 37));
                map[y][x] = rock ? '#' : pool is >= 3 and <= 7 || stream < 2.6f && d > 4 && cross > 7 && pool > 9 ? '~' : '.';
            }
        }
        foreach (var target in Landmarks.Where(e => e.Layer == 0).Select(e => e.Pos).Append(Halls[1].Pos))
        {
            var reached = Flood(map, Halls[0].Pos);
            if (!reached[(int)target.Y, (int)target.X]) Pass(map, reached, target, seed);
        }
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
        foreach (var c in new[] { 19, 77 })
        {
            Site("Cave", c, c);
            Site("Exit", c, c, -1);
            Site("Incline", c, 96 - c);
            Site("Descent", c, 96 - c, 1);
        }
        Site("Overlook", 48, 48, 1);
        if (curse) Site("Book", 48, 48, -1);
        Site("Demon", 62, 34, -1, 440);
        Site("Blacksmith", 48, 48);
        Site("Shrine", 24, 72);
        string[] sites = ["Forge", "Grove", "Den", "Sawmill", "Watchtower"];
        rng.Shuffle(sites);
        (int x, int y)[] slots = [(30, 48), (66, 48), (48, 30), (48, 66), (72, 24)];
        for (int i = 0; i < slots.Length; i++)
        {
            if (i == 4 && rng.Next(2) == 0) continue;
            var site = Site(sites[i], slots[i].x, slots[i].y, hp: sites[i] == "Den" ? 270 : 0);
            if (site.Kind == "Sawmill") site.Count = 6;
        }
        if (rng.Next(3) == 0) Site("Spring", 34, 62);
        if (rng.Next(4) != 0) Site("Collapse", 34, 62, -1).Count = 4;
        if (tutorial == 2) Site("Dummy", 15, 10, hp: 90);
        if (tutorial == 3) Site("Book", 23, 23, -1);
        foreach (var layer in new[] { -1, 1 })
        {
            var rows = new string[Size];
            for (int y = 0; y < Size; y++)
            {
                var row = new char[Size];
                for (int x = 0; x < Size; x++)
                {
                    var d = MathF.Min(Math.Abs(x - y), Math.Abs(x + y - 96));
                    var cross = Math.Min(Math.Abs(x - 48), Math.Abs(y - 48));
                    row[x] = layer == -1
                        ? d <= 4 || cross <= 4 || Math.Max(Math.Abs(x - 48), Math.Abs(y - 48)) <= 10 ? '.' : '#'
                        : d <= 6 || cross <= 4 ? '.' : '#';
                }
                rows[y] = new(row);
            }
            Maps[layer] = rows;
        }
        Maps[0] = Surface(seed).Select(row => new string(row)).ToArray();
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
                        Vector2.Distance(pos, e.Pos) < (e.Kind == "Hall" ? 8 : fixedSites.Contains(e) ? 3 : spacing)))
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
            Put(Add(new("Tree", Halls[a].Pos + new Vector2(4, 2) * dir) { Count = 4 }));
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
                    < 23 => layer switch { -1 => "Mushroom", 1 => "Bloom", _ => "Berry" },
                    < 40 => "Ore",
                    _ when layer == -1 => "Crystal",
                    _ when layer == 0 => null,
                    _ => "Tree"
                };
                if (kind != null) Grow(kind, pos, layer, kind == "Tree" ? rng.Next(2, 4) : rng.Next(2, 6));
            }
        }
        // Forests: dense where the noise is high, sparse elsewhere.
        for (int i = 0; i < 6000; i++)
        {
            var pos = new Vector2(rng.Next(2, 94) + rng.NextSingle(), rng.Next(2, 94) + rng.NextSingle());
            var density = Fbm(pos.X + 91, pos.Y + 37, seed + 99);
            if (rng.NextSingle() > (density > .54f ? .92f : density > .47f ? .4f : .06f) ||
                Tile(pos, 0) != '.' || Crowded(pos, 0, 1.4f)) continue;
            Grow("Tree", pos, 0, rng.Next(2, 4));
        }
        foreach (var e in Things) e.Full = e.Count;
    }
}
