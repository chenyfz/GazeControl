using GazeControl.EyeTrackingProvider;
using GazeControl.Utils;
using MathNet.Numerics.LinearAlgebra;
using MathNet.Numerics.LinearAlgebra.Double;

namespace GazeControl.Calibration;

public class PolynomialMappingCalibrator : ICalibrator
{
    private const int GridCols = 4;
    private const int GridRows = 3;

    private readonly Dictionary<(int, int), (EyeTrackingData estimated, EyeTrackingData actual)> _gridData = new();
    private Vector<double>? _polynomialParams;

    public PolynomialMappingCalibrator()
    {
        InitializeGrid();
        FitPolynomialModel();
    }

    public void AddCalibrationData(EyeTrackingData estimatedPoint, EyeTrackingData actualPoint)
    {
        var (closestKey, _) = GetClosestGridKey(estimatedPoint.PercentageX, estimatedPoint.PercentageY);

        if (closestKey != null)
        {
            _gridData[closestKey.Value] = (estimatedPoint, actualPoint);
        }

        FitPolynomialModel();
    }

    public void Reset()
    {
        _gridData.Clear();
        _polynomialParams = null;
        InitializeGrid();
        FitPolynomialModel();
    }

    public EyeTrackingData GetCalibratedGaze(EyeTrackingData point)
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

        return EyeTrackingDataUtils.ShiftByPercentage(point,
            (float)(calibratedX - x), (float)(calibratedY - y));
    }

    private ((int, int)? key, double distance) GetClosestGridKey(double x, double y)
    {
        double minDist = double.MaxValue;
        (int, int)? bestKey = null;

        for (int i = 0; i < GridCols; i++)
        {
            for (int j = 0; j < GridRows; j++)
            {
                double gridX = (double)i / (GridCols - 1);
                double gridY = (double)j / (GridRows - 1);

                double dx = x - gridX;
                double dy = y - gridY;
                double dist = dx * dx + dy * dy;

                if (dist < minDist)
                {
                    minDist = dist;
                    bestKey = (i, j);
                }
            }
        }

        return (bestKey, minDist);
    }

    private void FitPolynomialModel()
    {
        var dataList = _gridData.Values.ToList();
        int n = dataList.Count;

        var A = Matrix.Build.Dense(2 * n, 12);
        var b = Vector.Build.Dense(2 * n);

        for (int i = 0; i < n; i++)
        {
            var (estimated, actual) = dataList[i];
            double x = estimated.PercentageX;
            double y = estimated.PercentageY;

            var x2 = x * x;
            var y2 = y * y;
            var xy = x * y;

            double xPrime = actual.PercentageX;
            double yPrime = actual.PercentageY;

            // Row for x'
            A[2 * i, 0] = 1;
            A[2 * i, 1] = x;
            A[2 * i, 2] = y;
            A[2 * i, 3] = x2;
            A[2 * i, 4] = xy;
            A[2 * i, 5] = y2;

            A[2 * i, 6] = 0;
            A[2 * i, 7] = 0;
            A[2 * i, 8] = 0;
            A[2 * i, 9] = 0;
            A[2 * i, 10] = 0;
            A[2 * i, 11] = 0;

            b[2 * i] = xPrime;

            // Row for y'
            A[2 * i + 1, 0] = 0;
            A[2 * i + 1, 1] = 0;
            A[2 * i + 1, 2] = 0;
            A[2 * i + 1, 3] = 0;
            A[2 * i + 1, 4] = 0;
            A[2 * i + 1, 5] = 0;

            A[2 * i + 1, 6] = 1;
            A[2 * i + 1, 7] = x;
            A[2 * i + 1, 8] = y;
            A[2 * i + 1, 9] = x2;
            A[2 * i + 1, 10] = xy;
            A[2 * i + 1, 11] = y2;

            b[2 * i + 1] = yPrime;
        }

        _polynomialParams = A.Solve(b);
    }

    private void InitializeGrid()
    {
        for (int i = 0; i < GridCols; i++)
        {
            for (int j = 0; j < GridRows; j++)
            {
                float x = (float)i / (GridCols - 1);
                float y = (float)j / (GridRows - 1);

                var basePoint = new EyeTrackingData
                {
                    PercentageX = x,
                    PercentageY = y
                };

                _gridData[(i, j)] = (basePoint, basePoint);
            }
        }
    }
}
