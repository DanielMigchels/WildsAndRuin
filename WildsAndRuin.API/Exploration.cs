namespace WildsAndRuin;

public sealed partial class Match
{
    record Ping(float X, float Y, int Layer, int Until, string Name);
    readonly Ping?[] pings = new Ping?[3];
    readonly TeamVision[] views = [new(), new(), new()];
    readonly record struct Source(float X, float Y, int Layer, int Radius);

    sealed class TeamVision
    {
        public readonly HashSet<int> Known = [];
        public readonly List<Source> Sources = [];
        // One bit per cell, shared by all teammates rather than one grid per player.
        public readonly byte[][] Masks = [new byte[World.Size * World.Size / 8],
            new byte[World.Size * World.Size / 8], new byte[World.Size * World.Size / 8]];

        public bool Sees(Entity e)
        {
            foreach (var s in Sources)
                if (s.Layer == e.Layer && System.Numerics.Vector2.DistanceSquared(e.Pos, new(s.X, s.Y)) <= s.Radius * s.Radius)
                    return true;
            return false;
        }

        public void Reveal(Entity e, int radius)
        {
            Sources.Add(new(e.Pos.X, e.Pos.Y, e.Layer, radius));
            var mask = Masks[e.Layer + 1];
            int cx = (int)e.Pos.X, cy = (int)e.Pos.Y;
            for (int y = Math.Max(0, cy - radius); y <= Math.Min(World.Size - 1, cy + radius); y++)
            {
                int dx = (int)Math.Sqrt(radius * radius - (y - cy) * (y - cy));
                for (int x = Math.Max(0, cx - dx); x <= Math.Min(World.Size - 1, cx + dx); x++)
                {
                    int bit = y * World.Size + x;
                    mask[bit / 8] |= (byte)(1 << (bit % 8));
                }
            }
        }
    }

    void Explore()
    {
        foreach (var vision in views) vision.Sources.Clear();
        foreach (var p in Players)
            if (p.Alive) views[p.Team].Reveal(p, p.Sight > Time ? 32 : 10 + p.Skills[5]);
        foreach (var e in World.Things)
            if (e.Kind == "Lookout" && e.ReadyAt <= Time) views[e.Team].Reveal(e, 22);
        foreach (var vision in views)
            foreach (var site in World.Landmarks)
                if (site.Kind != "Book" && !vision.Known.Contains(site.Id) && vision.Sees(site))
                    vision.Known.Add(site.Id);
    }
}
