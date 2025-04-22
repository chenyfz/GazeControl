using GazeControl.EyeTrackingProvider;
using System.Collections.Generic;
using GazeControl.Utils;

namespace GazeControl.Controller
{
    public class GazeDataManager(int maxCount)
    {
        private readonly Queue<EyeTrackingData> _historyCalibratedGaze = new();
        private readonly Queue<EyeTrackingData> _historyUncalibratedGaze = new();
        private EyeTrackingData _averageCalibratedGaze;
        private EyeTrackingData _averageUncalibratedGaze;
        private bool _isHistoryUncalibratedAverageCalculated;
        private bool _isHistoryCalibratedAverageCalculated;

        public EyeTrackingData CalibratedGaze;
        public EyeTrackingData UncalibratedGaze;
        
        public void UpdateGazeData(EyeTrackingData calibratedData, EyeTrackingData uncalibratedData)
        {
            CalibratedGaze = calibratedData;
            UncalibratedGaze = uncalibratedData;
        }

        public void PushGazeDataToHistory(EyeTrackingData calibratedData, EyeTrackingData uncalibratedData)
        {
            EnqueueWithLimit(_historyCalibratedGaze, calibratedData);
            EnqueueWithLimit(_historyUncalibratedGaze, uncalibratedData);

            _isHistoryUncalibratedAverageCalculated = false;
            _isHistoryCalibratedAverageCalculated = false;
        }
        
        public EyeTrackingData GetAverageHistoryCalibratedGaze()
        {
            if (_isHistoryCalibratedAverageCalculated) return _averageCalibratedGaze;
            
            _averageCalibratedGaze = EyeTrackingDataUtils.Average(_historyCalibratedGaze);
            _isHistoryCalibratedAverageCalculated = true;
            return _averageCalibratedGaze;
        }

        public EyeTrackingData GetAverageHistoryUncalibratedGaze()
        {
            if (_isHistoryUncalibratedAverageCalculated) return _averageUncalibratedGaze;
            
            _averageUncalibratedGaze = EyeTrackingDataUtils.Average(_historyUncalibratedGaze);
            _isHistoryUncalibratedAverageCalculated = true;
            return _averageUncalibratedGaze;
        }
        
        private void EnqueueWithLimit(Queue<EyeTrackingData> queue, EyeTrackingData data)
        {
            if (queue.Count >= maxCount)
                queue.Dequeue();
            queue.Enqueue(data);
        }
    
        public void ClearHistory()
        {
            _historyCalibratedGaze.Clear();
            _historyUncalibratedGaze.Clear();
        }
    }
}