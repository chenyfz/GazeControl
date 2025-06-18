using GazeControl.Screen;
using Serilog;

namespace GazeControl.EyeTrackingProvider;

public class ScaledResidualEyeTrackingProvider : IEyeTrackingProvider, IDisposable
{
    private readonly List<(ScreenPoint position, ScreenPoint residual)> _residualField;

    private IEyeTrackingProvider _sourceProvider;

    public ScaledResidualEyeTrackingProvider(IEyeTrackingProvider sourceProvider,
        IEnumerable<(ScreenPoint target, ScreenPoint measured)> assessmentPairs,
        double targetErrorDeg = 1.0,
        string? controller = null)
    {
        _sourceProvider = sourceProvider;

        _residualField = [];
        foreach (var (target, measured) in assessmentPairs)
        {
            var residual = measured - target;
            _residualField.Add((target, residual));
        }

        var screenInfo = ScreenInfoManager.Instance.CurrentScreenInfo;
        if (_residualField.Count == 0 || screenInfo.DegreePerPhysicalPx <= 0)
        {
            ScaleFactor = 1.0;
        }
        else
        {
            double sumErr = 0;
            foreach (var (_, residual) in _residualField)
            {
                var errPx = Math.Sqrt(residual.PhysicalLengthSquare());
                sumErr += errPx * screenInfo.DegreePerPhysicalPx;
            }

            var meanErr = sumErr / _residualField.Count;
            PreMeanErrorDeg = meanErr;
            ScaleFactor = meanErr is 0 ? 1.0 : targetErrorDeg / meanErr;
        }

        var expectedPost = PreMeanErrorDeg * ScaleFactor;

        Log.Information("{Summary}", new
        {
            Type = "ScaledResidualInit",
            Controller = controller,
            PreMeanErrDeg = PreMeanErrorDeg,
            TargetDeg = targetErrorDeg,
            ScaleFactor,
            ExpectedPostMeanDeg = expectedPost
        });

        var fieldLog = _residualField.Select(p => new
        {
            Target = p.position,
            Residual = p.residual,
            Correction = new
            {
                LogicalDX = p.residual.LogicalX * (1 - ScaleFactor),
                LogicalDY = p.residual.LogicalY * (1 - ScaleFactor)
            }
        }).ToList();

        Log.Information("{@ResField}", new
        {
            Type = "ScaledResidualField",
            Controller = controller,
            ScaleFactor,
            Field = fieldLog
        });

        _sourceProvider.EyeTrackingUpdate += OnSourceUpdate;
    }

    public double ScaleFactor { get; }

    public double PreMeanErrorDeg { get; }

    public void Dispose()
    {
        _sourceProvider.EyeTrackingUpdate -= OnSourceUpdate;
        _sourceProvider.Dispose();
    }

    public event Action<ScreenPoint>? EyeTrackingUpdate;

    public void Start()
    {
        _sourceProvider.Start();
    }

    public void Stop()
    {
        _sourceProvider.Stop();
    }

    private void OnSourceUpdate(ScreenPoint rawPoint)
    {
        var residual = EstimateResidual(rawPoint);
        var correctedPoint = rawPoint - residual * (float)(1 - ScaleFactor);
        EyeTrackingUpdate?.Invoke(correctedPoint);
    }

    // ----- helpers -----

    private ScreenPoint EstimateResidual(ScreenPoint point)
    {
        // Inverse distance weighting (power = 2) using up to 4 nearest samples.
        const int kNeighbours = 4;
        const double epsilon = 1e-6;

        var neighbours = _residualField
            .OrderBy(p => (p.position - point).LogicalLengthSquare())
            .Take(kNeighbours)
            .ToList();

        if (neighbours.Count == 0) return ScreenPoint.Zero();

        double sumW = 0;
        double dx = 0, dy = 0;
        foreach (var (pos, res) in neighbours)
        {
            var distSq = (pos - point).LogicalLengthSquare();
            var w = 1.0 / (distSq + epsilon);
            sumW += w;
            dx += res.PercentageX * w;
            dy += res.PercentageY * w;
        }

        return sumW <= 0 ? ScreenPoint.Zero() : ScreenPoint.FromPercentage((float)(dx / sumW), (float)(dy / sumW));
    }

    public ScreenPoint ApplyCorrection(ScreenPoint point)
    {
        var residual = EstimateResidual(point);
        return point - residual * (float)(1 - ScaleFactor);
    }

    public ScreenPoint GetResidual(ScreenPoint point)
    {
        return EstimateResidual(point);
    }

    public void ReplaceSourceProvider(IEyeTrackingProvider newProvider)
    {
        _sourceProvider.EyeTrackingUpdate -= OnSourceUpdate;
        _sourceProvider.Stop();
        _sourceProvider.Dispose();

        _sourceProvider = newProvider;
        _sourceProvider.EyeTrackingUpdate += OnSourceUpdate;
        _sourceProvider.Start();

        Log.Information("ScaledResidualEyeTrackingProvider source provider replaced: {ProviderType}",
            newProvider.GetType().Name);
    }
}