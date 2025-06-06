using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using GazeControl.UserControls.Tasks;

namespace GazeControl.Windows.Tasks;

// Event arguments for when a target point is clicked
public class PointTargetClickedEventArgs : EventArgs
{
    public PointTargetClickedEventArgs(int overallIndex, int sequenceOrder, PointTaskUnit target, Point position,
        DateTime timestamp)
    {
        ClickedPointOverallIndex = overallIndex;
        ClickedPointSequenceOrder = sequenceOrder;
        TargetPointControl = target;
        Position = position;
        Timestamp = timestamp;
    }

    public int ClickedPointOverallIndex { get; } // Index in the _allPoints list (0-9), based on creation order
    public int ClickedPointSequenceOrder { get; } // Order in the _displayOrder (0-9)
    public PointTaskUnit TargetPointControl { get; }
    public Point Position { get; } // Center position of the clicked point on canvas
    public DateTime Timestamp { get; }
}

public partial class PointingTaskWindow : Window
{
    private const int PointsPerPentagon = 5;
    private const int NumberOfPentagons = 2;
    private const double CircleRadiusPercentage = 0.5;
    private const double PointUnitDesignSize = 50;

    private readonly List<PointTaskUnit> _allPoints = [];
    private readonly List<Point> _allPointsPositions = [];
    private int _currentSequenceIndex = -1;
    private List<int> _displayOrder = [];

    public PointingTaskWindow(ExperimentCondition condition)
    {
        InitializeComponent();
        SetupTaskPoints();
        ShowNextPoint();
    }

    public event EventHandler<PointTargetClickedEventArgs>? PointTargetClicked;

    private void SetupTaskPoints()
    {
        PointsCanvas.Children.Clear();
        _allPoints.Clear();
        _allPointsPositions.Clear();

        var screenWidth = SystemParameters.PrimaryScreenWidth;
        var screenHeight = SystemParameters.PrimaryScreenHeight;
        var centerX = screenWidth / 2.0;
        var centerY = screenHeight / 2.0;
        var smallerScreenDimension = Math.Min(screenWidth, screenHeight);
        var radius = smallerScreenDimension * CircleRadiusPercentage;
        var anglePerPointInPentagon = 360.0 / PointsPerPentagon;
        var rotationOffsetForSecondPentagon = 360.0 / (PointsPerPentagon * NumberOfPentagons);

        var pointCreationIndex = 0;
        for (var pentagonIndex = 0; pentagonIndex < NumberOfPentagons; pentagonIndex++)
        {
            var pentagonStartingAngleOffset = pentagonIndex == 0 ? 0.0 : rotationOffsetForSecondPentagon;
            for (var pointInPentagonIndex = 0; pointInPentagonIndex < PointsPerPentagon; pointInPentagonIndex++)
            {
                var angleWithinPentagon = pointInPentagonIndex * anglePerPointInPentagon;
                var finalAngleDegrees = pentagonStartingAngleOffset + angleWithinPentagon;
                var finalAngleRadians = finalAngleDegrees * Math.PI / 180.0;
                var pointCenterX = centerX + radius * Math.Cos(finalAngleRadians);
                var pointCenterY = centerY + radius * Math.Sin(finalAngleRadians);

                var pointUnit = new PointTaskUnit();
                var unitWidth = pointUnit.Width;
                var unitHeight = pointUnit.Height;
                if (double.IsNaN(unitWidth) || unitWidth <= 0) unitWidth = PointUnitDesignSize;
                if (double.IsNaN(unitHeight) || unitHeight <= 0) unitHeight = PointUnitDesignSize;

                pointUnit.Visibility = Visibility.Collapsed;
                pointUnit.MouseLeftButtonDown += PointUnit_MouseLeftButtonDown;
                pointUnit.Tag = pointCreationIndex++; // Store its creation index for later identification

                PointsCanvas.Children.Add(pointUnit);
                Canvas.SetLeft(pointUnit, pointCenterX - unitWidth / 2.0);
                Canvas.SetTop(pointUnit, pointCenterY - unitHeight / 2.0);

                _allPoints.Add(pointUnit);
                _allPointsPositions.Add(new Point(pointCenterX, pointCenterY));
            }
        }

        _displayOrder = [0, 2, 4, 1, 3, 5, 7, 9, 6, 8];
    }

    private void ShowNextPoint()
    {
        _currentSequenceIndex++;
        if (_currentSequenceIndex < _displayOrder.Count)
        {
            var pointIndexToShow = _displayOrder[_currentSequenceIndex];
            if (pointIndexToShow >= 0 && pointIndexToShow < _allPoints.Count)
                _allPoints[pointIndexToShow].Visibility = Visibility.Visible;
        }
        else
        {
            // TODO: Handle task completion (e.g., show a message, close window, trigger an event)
            CloseButton.Content = "Done";
        }
    }

    private void PointUnit_MouseLeftButtonDown(object? sender, MouseButtonEventArgs e)
    {
        if (sender is not PointTaskUnit clickedPoint || clickedPoint.Visibility != Visibility.Visible) return;

        // Ensure the clicked point is the one currently expected in the sequence.
        var clickedPointOverallIndex = (int)clickedPoint.Tag;
        if (_currentSequenceIndex < 0 || _currentSequenceIndex >= _displayOrder.Count ||
            _displayOrder[_currentSequenceIndex] != clickedPointOverallIndex)
            return; // Clicked out of order.

        clickedPoint.Visibility = Visibility.Collapsed;
        // Consider clickedPoint.IsEnabled = false; if points are not hidden but should not be re-clickable.

        var clickTimestamp = DateTime.UtcNow;
        var position = _allPointsPositions[clickedPointOverallIndex];

        PointTargetClicked?.Invoke(this, new PointTargetClickedEventArgs(
            clickedPointOverallIndex,
            _currentSequenceIndex,
            clickedPoint,
            position,
            clickTimestamp
        ));

        // TODO: Implement data collection logic

        ShowNextPoint();
    }

    private void OnCloseButtonClick(object sender, RoutedEventArgs e)
    {
        Close();
    }
}