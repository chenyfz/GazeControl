using GazeControl.Screen;

namespace GazeControl.Filter;

public abstract class TriangularWaWithOutlierFilter : IFilter
{
    private const int WindowSize = 36;
    private const double SaccadeThreshold = 100;

    public static ScreenPoint Filter(List<ScreenPoint> recentData)
    {
        var data = recentData.Count > WindowSize
            ? recentData.GetRange(recentData.Count - WindowSize, WindowSize)
            : [..recentData];

        var n = data.Count;
        if (n < 3) return ScreenPoint.Zero();

        var filteredPoints = new List<(ScreenPoint point, int weight)>();
        var weight = n;

        for (var i = 1; i < n - 1; i++)
        {
            var prev = data[i - 1];
            var curr = data[i];
            var next = data[i + 1];

            var distPrevSquare = (curr - prev).LogicalLengthSquare();
            var distNextSquare = (curr - next).LogicalLengthSquare();

            if (distPrevSquare > SaccadeThreshold * SaccadeThreshold)
            {
                if (distNextSquare < SaccadeThreshold * SaccadeThreshold) continue;
                filteredPoints.Add((curr, 1));
                continue;
            }

            filteredPoints.Add((curr, weight));
            weight--;
        }

        double totalWeight = filteredPoints.Sum(p => p.weight);
        if (totalWeight == 0) return ScreenPoint.Zero();

        return ScreenPoint.FromPercentage(
            (float)(filteredPoints.Sum(p => p.point.PercentageX * p.weight) / totalWeight),
            (float)(filteredPoints.Sum(p => p.point.PercentageY * p.weight) / totalWeight)
        );
    }
}