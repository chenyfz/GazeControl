using System.Text.Json;
using GazeControl.EyeTrackingProvider;
using GazeControl.Utils;

namespace GazeControl.Services;
public class PercentagePoint
{
    public PercentagePoint(float x, float y)
    {
        X = x;
        Y = y;
    }

    public float X { get; set; }
    public float Y { get; set; }
}

public class CalibrationPointMap
{
    public CalibrationPointMap(PercentagePoint original, PercentagePoint calibrated)
    {
        Original = original;
        Calibrated = calibrated;
    }

    public PercentagePoint Original { get; set; }
    public PercentagePoint Calibrated { get; set; }
}

public class CalibrationInfoReq
{
    public List<PercentagePoint> Points { get; set; }
}

public class CalibrationInfoResp
{
    public CalibrationInfoResp(List<CalibrationPointMap> calibrationMap)
    {
        CalibrationMap = calibrationMap;
    }

    public List<CalibrationPointMap> CalibrationMap { get; set; }
}

public abstract class CalibrationService
{
    public static CalibrationInfoResp MapCalibrationPoints(CalibrationInfoReq req)
    {
        Console.WriteLine("Got Request");
    
        List<CalibrationPointMap> calibrationMap = [];
        calibrationMap.AddRange(from point in req.Points
            let calibratedPoint = EyeTrackingDataManager.Instance.Calibrator.GetCalibratedGaze(
                EyeTrackingDataUtils.GenerateByPercentage(point.X,
                    point.Y))
            select new CalibrationPointMap(point,
                new PercentagePoint(calibratedPoint.PercentageX,
                    calibratedPoint.PercentageY)));

        return new CalibrationInfoResp(calibrationMap);
    }
}