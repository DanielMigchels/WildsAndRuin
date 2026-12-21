using System.Numerics;
using WildsAndRuin;

namespace WildsAndRuin.Tests;

public class WorldTests
{
    static bool Walkable(World w, Vector2 from, Vector2 to, int layer = 0)
    {
        var seen = new HashSet<(int, int)> { ((int)from.X, (int)from.Y) };
        var queue = new Queue<(int x, int y)>(seen);
        while (queue.Count > 0)
        {
            var (x, y) = queue.Dequeue();
            if (x == (int)to.X && y == (int)to.Y) return true;
            foreach (var (dx, dy) in new[] { (1, 0), (-1, 0), (0, 1), (0, -1) })
                if (w.Tile(new(x + dx + .5f, y + dy + .5f), layer) != '#' && seen.Add((x + dx, y + dy)))
                    queue.Enqueue((x + dx, y + dy));
        }
        return false;
    }

    [Theory]
    [InlineData(1)]
    [InlineData(135)]
    [InlineData(2024)]
    [InlineData(987654)]
    [InlineData(-31337)]
    public void SurfaceHasMountainsAndEverySiteIsReachableOnFoot(int seed)
    {
        var w = new World(seed, true, 0);
        var rock = w.Maps[0].Skip(3).Take(90).Sum(r => r.Skip(3).Take(90).Count(c => c == '#'));
        Assert.InRange(rock, 600, 3200);
        foreach (var site in w.Landmarks.Where(e => e.Layer == 0).Append(w.Halls[1]))
            Assert.True(Walkable(w, w.Halls[0].Pos, site.Pos), $"{site.Kind} at {site.Pos} is cut off");
        foreach (var site in w.Landmarks.Where(e => e.Layer != 0))
            Assert.True(Walkable(w, w.Landmarks.First(e => e.Layer == site.Layer).Pos, site.Pos, site.Layer));
        Assert.DoesNotContain(w.Things, e => e.Layer == -1 && e.Kind is "Berry" or "Bloom" or "Mushroom");
        foreach (var cave in w.Landmarks.Where(e => e.Kind is "Cave" or "Incline"))
        {
            Assert.All(w.Halls, h => Assert.True(cave.Distance(h) >= 23));
            Assert.Contains(Enumerable.Range(-5, 11).SelectMany(dx => Enumerable.Range(-5, 11).Select(dy => (dx, dy))),
                d => w.Tile(cave.Pos + new Vector2(d.dx, d.dy), 0) == '#');
        }
    }

    [Fact]
    public void ForestsAreDenseAndTreesStandOnOpenGround()
    {
        var w = new World(135, false, 0);
        var trees = w.Things.Where(e => e.Kind == "Tree" && e.Layer == 0).ToList();
        Assert.InRange(trees.Count, 450, 1200);
        Assert.All(trees, t => Assert.Equal('.', w.Tile(t.Pos, 0)));
        Assert.All(trees, t => Assert.Equal(1, t.Count));
        Assert.All(trees, t => Assert.Equal(t.Count, t.Full));
        Assert.All(w.Landmarks.Where(e => e.Kind is "Cave" or "Exit" or "Incline" or "Descent" && e.Layer == 0),
            site => Assert.DoesNotContain(trees, t => Vector2.Distance(t.Pos, site.Pos) < 6));
    }

    [Fact]
    public void AllLayersAreReproducibleAndVaryWithTheSeed()
    {
        var a = new World(7, true, 0);
        var b = new World(7, true, 0);
        var c = new World(8, true, 0);
        foreach (int layer in a.Maps.Keys)
        {
            Assert.Equal(a.Maps[layer], b.Maps[layer]);
            Assert.False(a.Maps[layer].SequenceEqual(c.Maps[layer]));
        }
        Assert.Equal(a.Landmarks.Select(e => e.Pos), b.Landmarks.Select(e => e.Pos));
    }
}
