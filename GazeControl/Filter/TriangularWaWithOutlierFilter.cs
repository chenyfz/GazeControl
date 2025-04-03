using GazeControl.EyeTrackingProvider;

namespace GazeControl.Filter;

public abstract class TriangularWaWithOutlierFilter: IFilter
{
    private const int WindowSize = 36;
    private const double SaccadeThreshold = 65;

    public static EyeTrackingData Filter(List<EyeTrackingData> recentData)
    {
        var data = recentData.Count > WindowSize
            ? recentData.GetRange(recentData.Count - WindowSize, WindowSize)
            : new List<EyeTrackingData>(recentData);

        int n = data.Count;
        if (n < 3) return new EyeTrackingData();

        var filteredPoints = new List<(EyeTrackingData point, int weight)>();
        int weight = n;

        for (int i = 1; i < n - 1; i++)
        {
            var prev = data[i - 1];
            var curr = data[i];
            var next = data[i + 1];

            double distPrev = Distance(curr, prev);
            double distNext = Distance(curr, next);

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
        if (totalWeight == 0) return new EyeTrackingData();

        return new EyeTrackingData
        {
            Timestamp = DateTime.Now,
            PhysicalX = (int)(filteredPoints.Sum(p => p.point.PhysicalX * p.weight) / totalWeight),
            PhysicalY = (int)(filteredPoints.Sum(p => p.point.PhysicalY * p.weight) / totalWeight),
            PercentageX = (float)(filteredPoints.Sum(p => p.point.PercentageX * p.weight) / totalWeight),
            PercentageY = (float)(filteredPoints.Sum(p => p.point.PercentageY * p.weight) / totalWeight),
            LogicalX = (int)(filteredPoints.Sum(p => p.point.LogicalX * p.weight) / totalWeight),
            LogicalY = (int)(filteredPoints.Sum(p => p.point.LogicalY * p.weight) / totalWeight)
        };
    }

    private static double Distance(EyeTrackingData a, EyeTrackingData b)
    {
        double dx = a.PercentageX - b.PercentageX;
        double dy = a.PercentageY - b.PercentageY;
        return Math.Sqrt(dx * dx + dy * dy);
    }
}