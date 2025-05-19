using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using GazeControl.Screen;

namespace GazeControl.UserControls.Calibration;

public enum TestPointState
{
    Hidden,
    Idle,
    Activated,
    Fixation,
    Completed
}

public partial class TestPointControl : UserControl
{
    private TestPointState _currentStateField;

    public TestPointControl(ScreenPoint position)
    {
        InitializeComponent();
        Position = position;

        Width = 200;
        Height = 200;

        ApplyPosition();
        CurrentState = TestPointState.Idle;
        UpdateVisualState();
    }

    public ScreenPoint Position { get; }

    public TestPointState CurrentState
    {
        get => _currentStateField;
        set
        {
            if (_currentStateField == value) return;
            _currentStateField = value;

            // I really don't know why async...
            Application.Current.Dispatcher.InvokeAsync(UpdateVisualState);
        }
    }

    private void ApplyPosition()
    {
        Canvas.SetLeft(this, Position.LogicalX - Width / 2);
        Canvas.SetTop(this, Position.LogicalY - Height / 2);
    }

    private void UpdateVisualState()
    {
        Console.WriteLine("test");
        Visibility = CurrentState is TestPointState.Hidden or TestPointState.Completed
            ? Visibility.Collapsed
            : Visibility.Visible;

        if (VisualHost == null) return;

        switch (CurrentState)
        {
            case TestPointState.Hidden:
                break;
            case TestPointState.Idle:
                VisualHost.Background = Brushes.Gray;
                VisualHost.Width = 20;
                VisualHost.Height = 20;
                VisualHost.CornerRadius = new CornerRadius(10);
                break;
            case TestPointState.Activated:
                VisualHost.Background = Brushes.LightBlue;
                VisualHost.Width = 25;
                VisualHost.Height = 25;
                VisualHost.CornerRadius = new CornerRadius(12.5); // Circle
                break;
            case TestPointState.Fixation:
                VisualHost.Background = Brushes.DodgerBlue;
                VisualHost.Width = 20;
                VisualHost.Height = 20;
                VisualHost.CornerRadius = new CornerRadius(10); // Circle
                break;
            case TestPointState.Completed:
                break;
            default:
                throw new ArgumentOutOfRangeException();
        }
    }
}