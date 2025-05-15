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
        if (data.Count == 0) return ScreenPoint.Zero();

        var curr = data[^1];
        var velDeg = data.Count >= 2
            ? (curr - data[^2]).LogicalLength()
              * _cfg.PxToDeg * _cfg.SamplingHz
            : 0;

        UpdateVelocityHistory(velDeg);
        var thr = ComputeAdaptiveThreshold();

        /* ----------  state machine ---------- */
        var isSacc = velDeg > thr;

        if (isSacc) EnterSaccade();
        else UpdateCoolDown();

        if (_state == EyeState.Sacc)
            return curr; // zero-latency shortcut

        /* ----------  fixation path ---------- */
        PushFixationSample(curr);
        return TriangularSmooth(_fixBuf);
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
            // if history too short, fall back to BaseVel
            if (_velHist.Count < 10) return _cfg.BaseVelDeg;
            velHistSnapshot = _velHist.ToArray(); // Create snapshot inside lock
        }

        var mad = MedianAbsoluteDeviation(velHistSnapshot); // Pass the snapshot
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
        var list = buf.ToList();
        var n = list.Count;
        if (n == 0) return ScreenPoint.Zero();

        double sumX = 0, sumY = 0, tot = 0;
        for (int i = 0, w = n; i < n; i++, w--)
        {
            tot += w;
            sumX += list[i].PercentageX * w;
            sumY += list[i].PercentageY * w;
        }

        return ScreenPoint.FromPercentage(
            (float)(sumX / tot), (float)(sumY / tot));
    }

    private static double MedianAbsoluteDeviation(IEnumerable<double> seq)
    {
        var arr = seq.ToArray();
        if (arr.Length == 0) return 0;
        Array.Sort(arr);
        var med = arr[arr.Length / 2];
        var dev = arr.Select(v => Math.Abs(v - med)).ToArray();
        Array.Sort(dev);
        return dev[dev.Length / 2] * 1.4826;
    }

    public record Config(
        int Window = 15, // smoother window length (frames)
        double BaseVelDeg = 45, // static part of velocity threshold (deg/s)
        double PxToDeg = 0.03, // device-specific px→deg factor
        double SamplingHz = 60, // eye-tracker sampling rate
        int CoolDownFrames = 2, // frames kept in saccade state
        double MadFactor = 6); // adaptive k: threshold = max(Base, k*MAD)

    private enum EyeState
    {
        Fix,
        Sacc
    }
}