using GazeControl.Screen;
using GazeControl.UserControls.Visualization;
using GazeControl.Windows;
using MathNet.Numerics.LinearAlgebra;
using MathNet.Numerics.LinearAlgebra.Double;
using Serilog;

namespace GazeControl.Calibration;

public class PolynomialMappingCalibrator : ICalibrator
{
    private const int GridCols = 5;
    private const int GridRows = 3;

    private readonly Dictionary<(int, int), (ScreenPoint estimated, ScreenPoint actual, bool isUpdated)> _gridData =
        new();

    private Vector<double>? _polynomialParams;

    public PolynomialMappingCalibrator()
    {
        InitializeGrid();
        FitPolynomialModel();
    }

    public void AddCalibrationData(ScreenPoint estimatedPoint, ScreenPoint actualPoint)
    {
        var (closestKey, _) = GetClosestGridKey(estimatedPoint.PercentageX, estimatedPoint.PercentageY);

        if (closestKey != null) _gridData[closestKey.Value] = (estimatedPoint, actualPoint, true);

        var controllerName = DeviceManager.Instance.CurrentController?.ControllerName ?? "Unknown";

        Log.ForContext("estimatedPoint", estimatedPoint, true)
            .ForContext("actualPoint", actualPoint, true)
            .ForContext("gridData", _gridData, true)
            .ForContext("Controller", controllerName)
            .Information("New Point - Calibration Grid Updated");
        FitPolynomialModel();
        CalibrationVisualizationEvent.InvokeUpdateVisualization();
    }

    public void Reset()
    {
        _gridData.Clear();
        _polynomialParams = null;
        InitializeGrid();
        FitPolynomialModel();
        Log.Information("[PolynomialMappingCalibrator] Calibration Reset");
    }

    public ScreenPoint GetCalibratedGaze(ScreenPoint point)
    {
        if (_polynomialParams is not { Count: 12 })
            return point;

        var x = point.PercentageX;
        var y = point.PercentageY;
        var x2 = x * x;
        var y2 = y * y;
        var xy = x * y;

        var calibratedX = _polynomialParams[0] + _polynomialParams[1] * x + _polynomialParams[2] * y
                          + _polynomialParams[3] * x2 + _polynomialParams[4] * xy + _polynomialParams[5] * y2;

        var calibratedY = _polynomialParams[6] + _polynomialParams[7] * x + _polynomialParams[8] * y
                          + _polynomialParams[9] * x2 + _polynomialParams[10] * xy + _polynomialParams[11] * y2;

        return point + ScreenPoint.FromPercentage((float)(calibratedX - x), (float)(calibratedY - y));
    }

    public void LogValidationSummary(string contextMessage)
    {
        // Not implemented for this calibrator
    }

    private ((int, int)? key, double distance) GetClosestGridKey(double x, double y)
    {
        var minDist = double.MaxValue;
        (int, int)? bestKey = null;

        foreach (var kvp in _gridData)
        {
            var gridX = kvp.Value.estimated.PercentageX; // Use the 'estimated' part of the stored point
            var gridY = kvp.Value.estimated.PercentageY;

            var dx = x - gridX;
            var dy = y - gridY;
            var dist = dx * dx + dy * dy;

            if (!(dist < minDist)) continue;
            minDist = dist;
            bestKey = kvp.Key;
        }

        // Fallback if _gridData is empty for some reason, though InitializeGrid prevents this
        if (bestKey == null && !_gridData.Any())
            for (var i = 0; i < GridCols; i++)
            for (var j = 0; j < GridRows; j++)
            {
                var gridX_init = (double)i / (GridCols - 1);
                var gridY_init = (double)j / (GridRows - 1);

                var dx = x - gridX_init;
                var dy = y - gridY_init;
                var dist = dx * dx + dy * dy;

                if (!(dist < minDist)) continue;
                minDist = dist;
                bestKey = (i, j);
            }


        return (bestKey, minDist);
    }


    private void FitPolynomialModel()
    {
        const double weightUpdated = 10.0;
        const double weightInitial = 1.0;

        var dataList = _gridData.Values.ToList();
        var n = dataList.Count;

        if (n < 6)
        {
            _polynomialParams = null;
            return;
        }


        var A = Matrix.Build.Dense(2 * n, 12);
        var b = Vector.Build.Dense(2 * n);

        for (var i = 0; i < n; i++)
        {
            var (estimated, actual, isUpdated) = dataList[i];

            var weight = isUpdated ? weightUpdated : weightInitial;
            var sqrtWeight = Math.Sqrt(weight);

            double x = estimated.PercentageX;
            double y = estimated.PercentageY;

            var x2 = x * x;
            var y2 = y * y;
            var xy = x * y;

            double xPrime = actual.PercentageX;
            double yPrime = actual.PercentageY;

            A[2 * i, 0] = 1 * sqrtWeight;
            A[2 * i, 1] = x * sqrtWeight;
            A[2 * i, 2] = y * sqrtWeight;
            A[2 * i, 3] = x2 * sqrtWeight;
            A[2 * i, 4] = xy * sqrtWeight;
            A[2 * i, 5] = y2 * sqrtWeight;
            A[2 * i, 6] = 0;
            A[2 * i, 7] = 0;
            A[2 * i, 8] = 0;
            A[2 * i, 9] = 0;
            A[2 * i, 10] = 0;
            A[2 * i, 11] = 0;
            b[2 * i] = xPrime * sqrtWeight;

            A[2 * i + 1, 0] = 0;
            A[2 * i + 1, 1] = 0;
            A[2 * i + 1, 2] = 0;
            A[2 * i + 1, 3] = 0;
            A[2 * i + 1, 4] = 0;
            A[2 * i + 1, 5] = 0;
            A[2 * i + 1, 6] = 1 * sqrtWeight;
            A[2 * i + 1, 7] = x * sqrtWeight;
            A[2 * i + 1, 8] = y * sqrtWeight;
            A[2 * i + 1, 9] = x2 * sqrtWeight;
            A[2 * i + 1, 10] = xy * sqrtWeight;
            A[2 * i + 1, 11] = y2 * sqrtWeight;
            b[2 * i + 1] = yPrime * sqrtWeight;
        }

        try
        {
            _polynomialParams = A.Svd().Solve(b);
            Log.ForContext("polynomialParams", _polynomialParams, true)
                .Information("Polynomial Params Updated");

            if (_polynomialParams == null || _polynomialParams.Exists(double.IsNaN)) _polynomialParams = null;
        }
        catch (NotFiniteNumberException) // Catch potential issues during SVD/Solve
        {
            _polynomialParams = null; // Indicate fitting failure
            // Consider logging the error here
        }
        catch (ArgumentException) // Can happen if matrix is singular or has issues
        {
            _polynomialParams = null;
            // Consider logging the error here
        }
    }

    private void InitializeGrid()
    {
        _gridData.Clear(); // Ensure grid is empty before initializing
        for (var i = 0; i < GridCols; i++)
        for (var j = 0; j < GridRows; j++)
        {
            var x = (float)i / (GridCols - 1);
            var y = (float)j / (GridRows - 1);

            var basePoint = ScreenPoint.FromPercentage(x, y);

            _gridData[(i, j)] = (basePoint, basePoint, false);
        }
    }
}