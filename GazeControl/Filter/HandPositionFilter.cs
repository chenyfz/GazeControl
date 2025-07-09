using System.Numerics;

namespace GazeControl.Filter;

public class HandPositionFilter
{
    private readonly Config _cfg;
    private readonly object _filterLock = new();

    private readonly Queue<Vector2> _fixBuf;

    public HandPositionFilter(Config? cfg = null)
    {
        _cfg = cfg ?? new Config();
        _fixBuf = new Queue<Vector2>(_cfg.Window + 2);
    }

    public Vector2 Filter(Vector2 sample)
    {
        lock (_filterLock)
        {
            _fixBuf.Enqueue(sample);
            while (_fixBuf.Count > _cfg.Window) _fixBuf.Dequeue();
            return TriangularSmooth(_fixBuf);
        }
    }

    private static Vector2 TriangularSmooth(IEnumerable<Vector2> buf)
    {
        var list = buf.ToList();
        var n = list.Count;
        if (n == 0) return Vector2.Zero;

        double sumX = 0, sumY = 0, tot = 0;
        for (var i = 0; i < n; i++)
        {
            var w = i + 1;
            tot += w;
            sumX += list[i].X * w;
            sumY += list[i].Y * w;
        }

        if (tot == 0) return Vector2.Zero;
        return new Vector2((float)(sumX / tot), (float)(sumY / tot));
    }

    public record Config(int Window = 4);
}