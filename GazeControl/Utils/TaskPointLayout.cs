using GazeControl.Screen;

namespace GazeControl.Utils;

/// <summary>
///     Generates and caches the common set of target points (percentage space) used by both
///     accuracy-assessment and pointing tasks, so they share identical spatial layout.
/// </summary>
public static class TaskPointLayout
{
    public static readonly List<ScreenPoint> Points;

    static TaskPointLayout()
    {
        Points = GeneratePoints();
    }
    
    private static List<ScreenPoint> GeneratePoints()
    {
        const int totalCols = 7; // grid columns
        const int totalRows = 6; // grid rows

        const int innerCols = totalCols - 2; // 5 columns after removing left + right margin
        const int innerRows = totalRows - 2; // 4 rows after removing top + bottom margin

        var list = new List<ScreenPoint>();

        const float stepX = 1f / totalCols;
        const float stepY = 1f / totalRows;

        for (var y = 0; y < innerRows; y++)
        for (var x = 0; x < innerCols; x++)
        {
            var px = stepX + (x + 0.5f) * stepX; // 1 cell margin
            var py = stepY + (y + 0.5f) * stepY;
            list.Add(ScreenPoint.FromPercentage(px, py));
        }

        return list;
    }
}