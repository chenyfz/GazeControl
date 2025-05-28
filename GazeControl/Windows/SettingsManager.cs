using System.Globalization;
using GazeControl.Utils;

namespace GazeControl.Windows;

public class SettingsManager(MainWindow mainWindow)
{
    public void LoadSettingsToUi()
    {
        // Radio button states for Controller
        switch (App.AppSettings.Controller)
        {
            case "Zoom Pursuit":
                mainWindow.ControllerZoomPursuitRadio.IsChecked = true;
                break;
            case "Zoom Center":
                mainWindow.ControllerZoomCenterRadio.IsChecked = true;
                break;
            case "Zoom Pad":
                mainWindow.ControllerZoomPadRadio.IsChecked = true;
                break;
            default:
                mainWindow.ControllerZoomPursuitRadio.IsChecked = true; // Default
                break;
        }

        // Zoom Pursuit Parameters
        mainWindow.ZoomPursuitInitialZoomFactorInput.Text =
            App.AppSettings.ZoomPursuitParameters.InitialZoomFactor.ToString(CultureInfo.InvariantCulture);
        mainWindow.ZoomPursuitZoomFactorStepsInput.Text =
            App.AppSettings.ZoomPursuitParameters.ZoomFactorSteps.ToString(CultureInfo.InvariantCulture);
        mainWindow.ZoomPursuitEnableCalibrationCheckbox.IsChecked =
            App.AppSettings.ZoomPursuitParameters.EnableCalibration;

        // Zoom Center Parameters
        mainWindow.ZoomCenterZoomFactorInput.Text =
            App.AppSettings.ZoomCenterParameters.ZoomFactor.ToString(CultureInfo.InvariantCulture);
        mainWindow.ZoomCenterCropSizeInput.Text = App.AppSettings.ZoomCenterParameters.CropSize.ToString();
        mainWindow.ZoomCenterBorderThicknessInput.Text =
            App.AppSettings.ZoomCenterParameters.BorderThickness.ToString();

        // Zoom Pad Parameters
        mainWindow.ZoomPadZoomFactorInput.Text =
            App.AppSettings.ZoomPadParameters.ZoomFactor.ToString(CultureInfo.InvariantCulture);
        mainWindow.ZoomPadCropSizeInput.Text = App.AppSettings.ZoomPadParameters.CropSize.ToString();
        mainWindow.ZoomPadBorderThicknessInput.Text = App.AppSettings.ZoomPadParameters.BorderThickness.ToString();
        mainWindow.ZoomPadMovementPerUpdateInput.Text =
            App.AppSettings.ZoomPadParameters.MovementByLogicalPxPerUpdate.ToString();
        mainWindow.ZoomPadArrowThresholdInput.Text =
            App.AppSettings.ZoomPadParameters.ArrowControlDistanceThreshold.ToString();

        // Screen Settings
        mainWindow.ScreenWidthInput.Text = App.AppSettings.Screen.WidthCm.ToString(CultureInfo.InvariantCulture);
        mainWindow.ScreenHeightInput.Text = App.AppSettings.Screen.HeightCm.ToString(CultureInfo.InvariantCulture);
        mainWindow.ScreenViewDistanceInput.Text =
            App.AppSettings.Screen.ViewDistanceCm.ToString(CultureInfo.InvariantCulture);

        // Filter Settings
        mainWindow.FilterBaseSaccadeVelocityInput.Text =
            App.AppSettings.Filter.BaseSaccadeVelocityDegPerSecond.ToString(CultureInfo.InvariantCulture);
        mainWindow.FilterWindowSizeInput.Text = App.AppSettings.Filter.WindowSize.ToString();
        mainWindow.FilterMadFactorInput.Text = App.AppSettings.Filter.MadFactor.ToString(CultureInfo.InvariantCulture);
        mainWindow.FilterCoolDownFrameInput.Text = App.AppSettings.Filter.CoolDownFrame.ToString();

        // Eye Tracker Radio button states
        switch (App.AppSettings.EyeTracker.Name)
        {
            case "Tobii Eye Tracker 5":
                mainWindow.EyeTrackerTobiiRadio.IsChecked = true;
                break;
            case "iMotions":
                mainWindow.EyeTrackerIMotionsRadio.IsChecked = true;
                break;
            default:
                mainWindow.EyeTrackerTobiiRadio.IsChecked = true;
                break;
        }

        mainWindow.EyeTrackerSamplingHzInput.Text = App.AppSettings.EyeTracker.SamplingHz.ToString();
    }

    public void ApplyUiSettingsToAppSettings()
    {
        var appSettings = App.AppSettings;

        // Zoom Pursuit Parameters
        var zpParams = appSettings.ZoomPursuitParameters;
        zpParams.InitialZoomFactor = InputUtils.GetFloatFromInput(mainWindow.ZoomPursuitInitialZoomFactorInput,
            zpParams.InitialZoomFactor, true);
        zpParams.ZoomFactorSteps = InputUtils.GetFloatFromInput(mainWindow.ZoomPursuitZoomFactorStepsInput,
            zpParams.ZoomFactorSteps, true);
        zpParams.EnableCalibration = mainWindow.ZoomPursuitEnableCalibrationCheckbox.IsChecked ?? true;
        appSettings.ZoomPursuitParameters = zpParams;

        // Zoom Center Parameters
        var zcParams = appSettings.ZoomCenterParameters;
        zcParams.ZoomFactor =
            InputUtils.GetFloatFromInput(mainWindow.ZoomCenterZoomFactorInput, zcParams.ZoomFactor, true);
        zcParams.CropSize =
            InputUtils.GetIntFromInput(mainWindow.ZoomCenterCropSizeInput, zcParams.CropSize, positiveOnly: true);
        zcParams.BorderThickness =
            InputUtils.GetIntFromInput(mainWindow.ZoomCenterBorderThicknessInput, zcParams.BorderThickness, true);
        appSettings.ZoomCenterParameters = zcParams;

        // Zoom Pad Parameters
        var zpdParams = appSettings.ZoomPadParameters;
        zpdParams.ZoomFactor =
            InputUtils.GetFloatFromInput(mainWindow.ZoomPadZoomFactorInput, zpdParams.ZoomFactor, true);
        zpdParams.CropSize =
            InputUtils.GetIntFromInput(mainWindow.ZoomPadCropSizeInput, zpdParams.CropSize, positiveOnly: true);
        zpdParams.BorderThickness =
            InputUtils.GetIntFromInput(mainWindow.ZoomPadBorderThicknessInput, zpdParams.BorderThickness, true);
        zpdParams.MovementByLogicalPxPerUpdate = InputUtils.GetIntFromInput(mainWindow.ZoomPadMovementPerUpdateInput,
            zpdParams.MovementByLogicalPxPerUpdate, positiveOnly: true);
        zpdParams.ArrowControlDistanceThreshold = InputUtils.GetIntFromInput(mainWindow.ZoomPadArrowThresholdInput,
            zpdParams.ArrowControlDistanceThreshold, positiveOnly: true);
        appSettings.ZoomPadParameters = zpdParams;

        // Screen Settings
        var screenParams = appSettings.Screen;
        screenParams.WidthCm = InputUtils.GetDoubleFromInput(mainWindow.ScreenWidthInput, screenParams.WidthCm, true);
        screenParams.HeightCm =
            InputUtils.GetDoubleFromInput(mainWindow.ScreenHeightInput, screenParams.HeightCm, true);
        screenParams.ViewDistanceCm =
            InputUtils.GetDoubleFromInput(mainWindow.ScreenViewDistanceInput, screenParams.ViewDistanceCm, true);
        appSettings.Screen = screenParams;

        // Filter Settings
        var filterParams = appSettings.Filter;
        filterParams.BaseSaccadeVelocityDegPerSecond = InputUtils.GetDoubleFromInput(
            mainWindow.FilterBaseSaccadeVelocityInput, filterParams.BaseSaccadeVelocityDegPerSecond, true);
        filterParams.WindowSize = InputUtils.GetIntFromInput(mainWindow.FilterWindowSizeInput, filterParams.WindowSize,
            positiveOnly: true);
        filterParams.MadFactor =
            InputUtils.GetDoubleFromInput(mainWindow.FilterMadFactorInput, filterParams.MadFactor, true);
        filterParams.CoolDownFrame = InputUtils.GetIntFromInput(mainWindow.FilterCoolDownFrameInput,
            filterParams.CoolDownFrame, positiveOnly: true);
        appSettings.Filter = filterParams;

        // Eye Tracker Settings
        var eyeTrackerParams = appSettings.EyeTracker;
        eyeTrackerParams.SamplingHz = InputUtils.GetIntFromInput(mainWindow.EyeTrackerSamplingHzInput,
            eyeTrackerParams.SamplingHz, positiveOnly: true);
        // Eye tracker name is handled by OnEyeTrackerRadioButtonChecked in MainWindow
        // Controller type is handled by OnControllerRadioButtonChecked in MainWindow
        appSettings.EyeTracker = eyeTrackerParams;

        App.NotifySettingsUpdated();
    }
}