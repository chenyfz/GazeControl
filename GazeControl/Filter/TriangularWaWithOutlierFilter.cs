using GazeControl.EyeTrackingProvider;

namespace GazeControl.Filter;

public abstract class TriangularWaWithOutlierFilter : IFilter
{
    private const int WindowSize = 18;
    private const double SaccadeThreshold = 65;

    public static ScreenPoint Filter(List<ScreenPoint> recentData)
    {
        var data = recentData.Count > WindowSize
            ? recentData.GetRange(recentData.Count - WindowSize, WindowSize)
            : [..recentData];

        var n = data.Count;
        if (n < 3) return ScreenPoint.FromPercentage(0f, 0f);

        var filteredPoints = new List<(ScreenPoint point, int weight)>();
        var weight = n;

        for (var i = 1; i < n - 1; i++)
        {
            var prev = data[i - 1];
            var curr = data[i];
            var next = data[i + 1];

            var distPrev = Distance(curr, prev);
            var distNext = Distance(curr, next);

            if (distPrev > SaccadeThreshold)
            {
                if (distNext < SaccadeThreshold) continue;
                filteredPoints.Add((curr, 1));
                continue;
            }

            filteredPoints.Add((curr, weight));
            weight--;
        }

        double totalWeight = filteredPoints.Sum(p => p.weight);
        if (totalWeight == 0) return ScreenPoint.FromPercentage(0f, 0f);

        return ScreenPoint.FromPercentage(
            (float)(filteredPoints.Sum(p => p.point.PercentageX * p.weight) / totalWeight),
            (float)(filteredPoints.Sum(p => p.point.PercentageY * p.weight) / totalWeight)
        );
    }

    private static double Distance(ScreenPoint a, ScreenPoint b)
    {
        double dx = a.PercentageX - b.PercentageX;
        double dy = a.PercentageY - b.PercentageY;
        return Math.Sqrt(dx * dx + dy * dy);
    }
}