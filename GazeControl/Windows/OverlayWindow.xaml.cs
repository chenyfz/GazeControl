using System.Windows;
using System.Windows.Interop;
using GazeControl.Screen;
using GazeControl.SystemHelpers;

namespace GazeControl.Windows;

public partial class OverlayWindow : Window, IDisposable
{
    public OverlayWindow()
    {
        InitializeComponent();
    }

    public void Dispose()
    {
        GazeVisualizationControl.Dispose();
        CalibrationVisualizationControl.Dispose();
        ZoomCenterCropControl.Dispose();
        ZoomPadCropControl.Dispose();
        RadialMaskControl.Dispose();
        ScaledResidualVisualizationControl.Dispose();
        AppliedBiasVisualizationControl.Dispose();
    }

    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);
        InitializeOverlayWindow();
    }

    private void InitializeOverlayWindow()
    {
        var hwnd = new WindowInteropHelper(this).Handle;
        if (hwnd == IntPtr.Zero) return;

        TransparentWindowStyleHelper.ApplyOverlayWindowStyles(hwnd);

        var screenInfo = ScreenInfoManager.Instance.CurrentScreenInfo;
        Left = 0;
        Top = 0;
        Width = screenInfo.LogicalScreenWidth;
        Height = screenInfo.LogicalScreenHeight;
    }

    protected override void OnClosed(EventArgs e)
    {
        Dispose();
        base.OnClosed(e);
    }
}