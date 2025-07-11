using System.Linq;
using GazeControl.Screen;
using GazeControl.UserControls.Visualization;
using GazeControl.Windows;
using MathNet.Numerics.LinearAlgebra;
using MathNet.Numerics.LinearAlgebra.Double;
using Serilog;

namespace GazeControl.Calibration;

/// <summary>
///     An online calibrator based on Recursive Least Squares (RLS).
///     This implementation is a C# port of the original Python version by craig-m-k.
///     For theoretical background and original implementation, see: https://github.com/craig-m-k/Recursive-least-squares
///     It uses a quadratic polynomial (1, x, y, x^2, xy, y^2) as features and maintains separate RLS parameters
///     for X and Y coordinates to learn a mapping from the estimated gaze point to the actual target's offset.
///     Parameters are updated in real-time via <see cref="AddCalibrationData" />, allowing for incremental calibration.
///     The mathematical implementation strictly follows the RLS update rules:
///     z   = λ⁻¹ * P * x
///     α   = (1 + xᵀ * z)⁻¹
///     w   = w + (t - α * xᵀ * (w + t * z)) * z
///     P   = P - α * z * zᵀ
///     Where:
///     - λ is the forgetting factor (1 means no forgetting).
///     - P is the inverse of the covariance matrix (denoted as 'A' in the original Python code).
///     - w is the weight vector.
///     - x is the feature vector for a new observation.
///     - t is the target label for the new observation.
/// </summary>
public class RLSCalibrator : ICalibrator
{
    private const int FeatureCount = 6; // 1, x, y, x^2, xy, y^2

    // Tracks if at least one valid data point has been added to avoid offsets from initial weights.
    private bool _hasData;

    public RLSCalibrator(double lambda = 0.98, double delta = 1.0)
    {
        RlsX = new RecursiveLeastSquares(FeatureCount, lambda, delta);
        RlsY = new RecursiveLeastSquares(FeatureCount, lambda, delta);
        _hasData = false;
    }

    public RecursiveLeastSquares RlsX { get; }
    public RecursiveLeastSquares RlsY { get; }

    public void AddCalibrationData(ScreenPoint estimatedPoint, ScreenPoint actualPoint)
    {
        var feature = BuildFeatureVector(estimatedPoint);

        // Learn the offset instead of absolute coordinates.
        var offsetX = actualPoint.PercentageX - estimatedPoint.PercentageX;
        var offsetY = actualPoint.PercentageY - estimatedPoint.PercentageY;

        RlsX.Update(feature, offsetX);
        RlsY.Update(feature, offsetY);

        _hasData = true;

        LogValidationSummary("[RLSCalibrator] Post-update validation analysis (approximated)");

        var controllerName = DeviceManager.Instance.CurrentController?.ControllerName ?? "Unknown";
        Log.ForContext("estimatedPoint", estimatedPoint, true)
            .ForContext("actualPoint", actualPoint, true)
            .ForContext("offsetX", offsetX, true)
            .ForContext("offsetY", offsetY, true)
            .ForContext("wX", RlsX.WeightVector, true)
            .ForContext("wY", RlsY.WeightVector, true)
            .ForContext("Controller", controllerName)
            .Information("[RLSCalibrator] Calibration data added");

        CalibrationVisualizationEvent.InvokeUpdateVisualization();
    }

    public void Reset()
    {
        RlsX.Reset();
        RlsY.Reset();
        _hasData = false;
        Log.Information("[RLSCalibrator] Calibration Reset");
        LogValidationSummary("[RLSCalibrator] Post-reset validation (approximated)");
    }

    public ScreenPoint GetCalibratedGaze(ScreenPoint point)
    {
        if (!_hasData)
            return point;

        var feature = BuildFeatureVector(point);
        var offsetX = RlsX.Predict(feature);
        var offsetY = RlsY.Predict(feature);

        return point + ScreenPoint.FromPercentage((float)offsetX, (float)offsetY);
    }

    public void LogValidationSummary(string contextMessage)
    {
        if (ValidationDataManager.ValidationSummaries is not { Count: > 0 } summaries) return;

        var validationDetails = new List<object>();
        var validationErrors = new List<double>();

        var screenInfo = ScreenInfoManager.Instance.CurrentScreenInfo;

        foreach (var summary in summaries)
        {
            var target = summary.Target;
            var avgUnfiltered = summary.AverageUnfilteredGaze;

            var recalibratedCentroid = GetCalibratedGaze(avgUnfiltered);

            var errorPx = Math.Sqrt((recalibratedCentroid - target).PhysicalLengthSquare());
            var errorDeg = errorPx * screenInfo.DegreePerPhysicalPx;
            validationErrors.Add(errorDeg);

            validationDetails.Add(new
            {
                Target = target,
                OriginalUnfilteredGaze = avgUnfiltered,
                NewCalibratedCentroid = recalibratedCentroid,
                NewError = errorDeg,
                OriginalSampleCount = summary.SampleCount
            });
        }

        if (!validationErrors.Any()) return;

        var avgValidationError = validationErrors.Average();
        var validationLog = new
        {
            AverageValidationError = avgValidationError,
            PointDetails = validationDetails
        };

        Log.ForContext("ValidationAnalysis", validationLog, true)
            .Information("{ContextMessage}. Average validation error: {Error:F2} degrees. 20-point calibration transformation details logged.", contextMessage, avgValidationError);
    }

    private static Vector<double> BuildFeatureVector(ScreenPoint pt)
    {
        var x = pt.PercentageX;
        var y = pt.PercentageY;
        var feature = Vector.Build.Dense(FeatureCount);
        feature[0] = 1.0;
        feature[1] = x;
        feature[2] = y;
        feature[3] = x * x;
        feature[4] = x * y;
        feature[5] = y * y;
        return feature;
    }

    #region --- Internal RLS Implementation ---

    public sealed class RecursiveLeastSquares
    {
        private readonly double _delta;
        private readonly double _lambda;
        private readonly double _lambdaInv;
        private readonly int _n;

        // The inverse of the covariance matrix (P matrix).
        private Matrix<double> _P;

        public RecursiveLeastSquares(int numFeatures, double lambda, double delta)
        {
            if (numFeatures <= 0)
                throw new ArgumentException("Number of features must be positive.", nameof(numFeatures));
            if (lambda <= 0 || lambda > 1) throw new ArgumentException("Lambda should be in (0, 1].", nameof(lambda));
            if (delta <= 0) throw new ArgumentException("Delta should be positive.", nameof(delta));

            _n = numFeatures;
            _lambda = lambda;
            _lambdaInv = 1.0 / _lambda;
            _delta = delta;

            _P = Matrix.Build.DenseIdentity(_n) * _delta;
            WeightVector = Vector.Build.Dense(_n); // Default to all zeros
            ObservationCount = 0;
        }

        public Vector<double> WeightVector { get; private set; }

        public int ObservationCount { get; private set; }

        public void Reset()
        {
            _P.Clear();
            _P = Matrix.Build.DenseIdentity(_n) * _delta; // Re-initialize with the initial delta.
            WeightVector.Clear();
            ObservationCount = 0;
        }

        public void Update(Vector<double> x, double target)
        {
            if (x.Count != _n) throw new ArgumentException("Feature vector dimension mismatch.", nameof(x));

            // The following steps strictly adhere to the original Python implementation.

            // z = λ⁻¹ * P * x
            var z = _P * x * _lambdaInv;

            // α = (1 + xᵀ * z)⁻¹
            var denominator = 1.0 + x.DotProduct(z);
            if (Math.Abs(denominator) < 1e-12) return; // Avoid division by zero
            var alpha = 1.0 / denominator;

            // w = w + (t - α * xᵀ * (w + t * z)) * z
            var innerProduct = x.DotProduct(WeightVector + target * z);
            WeightVector += (target - alpha * innerProduct) * z;

            // P = P - α * z * zᵀ
            var outer = z.ToColumnMatrix() * z.ToRowMatrix();
            _P -= alpha * outer;

            ObservationCount += 1;
        }

        public double Predict(Vector<double> x)
        {
            if (x.Count != _n) throw new ArgumentException("Feature vector dimension mismatch.", nameof(x));
            return WeightVector.DotProduct(x);
        }
    }

    #endregion
}