using GazeControl.Screen;

namespace GazeControl.Filter;

/// <summary>
///     Real-time gaze filter that
///     1) detects saccades with an adaptive I-VT rule;
///     2) bypasses them for zero-latency output; and
///     3) triangular-smoothes only fixation samples.
///     Design follows recommendations in Stuart et al. 2019:
///     • threshold adapts to noise (MAD);
///     • smoothing happens *after* event classification;
///     • saccade points never enter the smoothing buffer.
/// </summary>
public class WaAndSaccadeDetectFilter : IFilter
{
    private readonly Config _cfg;
    private readonly object _filterLock = new();

    private readonly Queue<ScreenPoint> _fixBuf; // holds only fixation samples
    private readonly Queue<double> _velHist;
    private int _cool;
    private EyeState _state = EyeState.Fix;

    public WaAndSaccadeDetectFilter(Config? cfg = null)
    {
        _cfg = cfg ?? new Config();
        _fixBuf = new Queue<ScreenPoint>(_cfg.Window + 2);
        _velHist = new Queue<double>(256);
    }

    /// <summary>
    ///     Filter entry-point called once per frame.
    /// </summary>
    public ScreenPoint Filter(List<ScreenPoint> data)
    {
        lock (_filterLock)
        {
            if (data.Count == 0) return ScreenPoint.Zero();

            var curr = data[^1];
            var velDeg = 0.0;

            if (data.Count >= 2)
            {
                var prev = data[^2];
                velDeg = (curr - prev).LogicalLength() * _cfg.DegreePerPhysicalPx * _cfg.SamplingHz;
            }

            UpdateVelocityHistory(velDeg);
            var thr = ComputeAdaptiveThreshold();

            /* ----------  state machine ---------- */
            var isSacc = velDeg > thr;

            if (isSacc) EnterSaccade();
            else UpdateCoolDown();

            if (_state == EyeState.Sacc)
                return curr;

            /* ----------  fixation path ---------- */
            PushFixationSample(curr);
            return TriangularSmooth(_fixBuf);
        }
    }

    private void UpdateVelocityHistory(double vel)
    {
        lock (_velHist)
        {
            _velHist.Enqueue(vel);
            if (_velHist.Count > 256) _velHist.Dequeue();
        }
    }

    private double ComputeAdaptiveThreshold()
    {
        double[] velHistSnapshot;
        lock (_velHist)
        {
            if (_velHist.Count < 10) return _cfg.BaseVelDeg;
            velHistSnapshot = _velHist.ToArray();
        }

        var mad = MedianAbsoluteDeviation(velHistSnapshot);
        return Math.Max(_cfg.BaseVelDeg, _cfg.MadFactor * mad);
    }

    private void EnterSaccade()
    {
        _state = EyeState.Sacc;
        _cool = _cfg.CoolDownFrames;
        _fixBuf.Clear();
    }

    private void UpdateCoolDown()
    {
        if (_state == EyeState.Sacc && --_cool <= 0)
            _state = EyeState.Fix;
    }

    private void PushFixationSample(ScreenPoint p)
    {
        _fixBuf.Enqueue(p);
        while (_fixBuf.Count > _cfg.Window) _fixBuf.Dequeue();
    }

    private static ScreenPoint TriangularSmooth(IEnumerable<ScreenPoint> buf)
    {
        var list = buf.Where(p => p != null).ToList();
        var n = list.Count;
        if (n == 0) return ScreenPoint.Zero();

        double sumX = 0, sumY = 0, tot = 0;
        for (int i = 0, w = n; i < n; i++, w--)
        {
            tot += w;
            sumX += list[i].PercentageX * w;
            sumY += list[i].PercentageY * w;
        }

        if (tot == 0) return ScreenPoint.Zero();

        return ScreenPoint.FromPercentage(
            (float)(sumX / tot), (float)(sumY / tot));
    }

    private static double MedianAbsoluteDeviation(IEnumerable<double> seq)
    {
        var arr = seq.ToArray();
        if (arr.Length is 0 or 1) return 0;

        Array.Sort(arr);
        var med = arr[arr.Length / 2];
        var dev = arr.Select(v => Math.Abs(v - med)).ToArray();
        Array.Sort(dev);

        return dev[dev.Length / 2] * 1.4826;
    }

    public record Config(
        int Window = 36, // smoother window length (frames)
        double BaseVelDeg = 45, // static part of velocity threshold (deg/s)
        double DegreePerPhysicalPx = 0.06, // device-specific px→deg factor
        double SamplingHz = 60, // eye-tracker sampling rate
        int CoolDownFrames = 2, // frames kept in saccade state
        double MadFactor = 6); // adaptive k: threshold = max(Base, k*MAD)

    private enum EyeState
    {
        Fix,
        Sacc
    }
}