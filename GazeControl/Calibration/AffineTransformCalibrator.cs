using GazeControl.EyeTrackingProvider;
using MathNet.Numerics.LinearAlgebra;
using MathNet.Numerics.LinearAlgebra.Double;
using System.Collections.Generic;
using GazeControl.Utils;

namespace GazeControl.Calibration
{
    public class AffineTransformCalibrator : ICalibrator
    {
        private const int MaxQueueSize = 20;
        private readonly Queue<(EyeTrackingData estimated, EyeTrackingData actual)> _dataQueue = new();

        private Vector<double>? _affineParams;

        public void AddCalibrationData(EyeTrackingData estimatedPoint, EyeTrackingData actualPoint)
        {
            _dataQueue.Enqueue((estimatedPoint, actualPoint));
            if (_dataQueue.Count > MaxQueueSize) _dataQueue.Dequeue();

            if (_dataQueue.Count >= 6)
            {
                FitAffineModel();
            }
        }

        public void Reset()
        {
            _dataQueue.Clear();
            _affineParams = null;
        }

        public EyeTrackingData GetCalibratedGaze(EyeTrackingData point)
        {
            if (_affineParams is not { Count: 6 })
                return point;

            var x = point.PercentageX;
            var y = point.PercentageY;

            var calibratedX = _affineParams[0] * x + _affineParams[1] * y + _affineParams[2];
            var calibratedY = _affineParams[3] * x + _affineParams[4] * y + _affineParams[5];

            return EyeTrackingDataUtils.ShiftByPercentage(point, (float) calibratedX - x, (float) calibratedY - y);
        }

        private void FitAffineModel()
        {
            var n = _dataQueue.Count;
            var A = Matrix.Build.Dense(2 * n, 6);
            var b = Vector.Build.Dense(2 * n);

            var dataList = _dataQueue.ToArray();
            for (int i = 0; i < n; i++)
            {
                var (estimated, actual) = dataList[i];
                double x = estimated.PercentageX;
                double y = estimated.PercentageY;

                double xPrime = actual.PercentageX;
                double yPrime = actual.PercentageY;

                A[2 * i, 0] = x;
                A[2 * i, 1] = y;
                A[2 * i, 2] = 1;
                A[2 * i, 3] = 0;
                A[2 * i, 4] = 0;
                A[2 * i, 5] = 0;

                A[2 * i + 1, 0] = 0;
                A[2 * i + 1, 1] = 0;
                A[2 * i + 1, 2] = 0;
                A[2 * i + 1, 3] = x;
                A[2 * i + 1, 4] = y;
                A[2 * i + 1, 5] = 1;

                b[2 * i] = xPrime;
                b[2 * i + 1] = yPrime;
            }

            _affineParams = A.Solve(b);
        }
    }
}
