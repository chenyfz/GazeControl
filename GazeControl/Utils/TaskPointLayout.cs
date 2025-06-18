using GazeControl.Screen;

namespace GazeControl.Utils;

/// <summary>
///     Generates and caches the common set of target points (percentage space) used by both
///     accuracy-assessment and pointing tasks, so they share identical spatial layout.
/// </summary>
public static class TaskPointLayout
{
    private static readonly List<ScreenPoint> _points;

    static TaskPointLayout()
    {
        _points = GeneratePoints();
    }

    public static IReadOnlyList<ScreenPoint> Points => _points;

    /// <summary>
    ///     4×3 网格，边距 10%，与旧实现保持一致。
    /// </summary>
    private static List<ScreenPoint> GeneratePoints()
    {
        const int totalCols = 5; // grid columns
        const int totalRows = 4; // grid rows

        const int innerCols = totalCols - 2; // 5 columns after removing left + right margin
        const int innerRows = totalRows - 2; // 4 rows after removing top + bottom margin

        var list = new List<ScreenPoint>();

        var stepX = 1f / totalCols;
        var stepY = 1f / totalRows;

        var marginX = stepX; // one-cell margin on both sides
        var marginY = stepY;

        for (var y = 0; y < innerRows; y++)
        for (var x = 0; x < innerCols; x++)
        {
            var px = marginX + (x + 0.5f) * stepX;
            var py = marginY + (y + 0.5f) * stepY;
            list.Add(ScreenPoint.FromPercentage(px, py));
        }

        return list;
    }
}