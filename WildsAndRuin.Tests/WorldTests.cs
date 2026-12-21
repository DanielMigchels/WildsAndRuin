using System.Numerics;
using WildsAndRuin;

namespace WildsAndRuin.Tests;

public class WorldTests
{
    static bool Walkable(World w, Vector2 from, Vector2 to)
    {
        var seen = new HashSet<(int, int)> { ((int)from.X, (int)from.Y) };
        var queue = new Queue<(int x, int y)>(seen);
        while (queue.Count > 0)
        {
            var (x, y) = queue.Dequeue();
            if (x == (int)to.X && y == (int)to.Y) return true;
            foreach (var (dx, dy) in new[] { (1, 0), (-1, 0), (0, 1), (0, -1) })
                if (w.Tile(new(x + dx + .5f, y + dy + .5f), 0) != '#' && seen.Add((x + dx, y + dy)))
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
        foreach (var cave in w.Landmarks.Where(e => e.Kind == "Cave"))
            Assert.Contains(Enumerable.Range(-5, 11).SelectMany(dx => Enumerable.Range(-5, 11).Select(dy => (dx, dy))),
                d => w.Tile(cave.Pos + new Vector2(d.dx, d.dy), 0) == '#');
    }

    [Fact]
    public void ForestsAreDenseAndTreesStandOnOpenGround()
    {
        var w = new World(135, false, 0);
        var trees = w.Things.Where(e => e.Kind == "Tree" && e.Layer == 0).ToList();
        Assert.InRange(trees.Count, 450, 1200);
        Assert.All(trees, t => Assert.Equal('.', w.Tile(t.Pos, 0)));
        Assert.All(trees, t => Assert.InRange(t.Count, 2, 4));
        Assert.All(trees, t => Assert.Equal(t.Count, t.Full));
    }
}
