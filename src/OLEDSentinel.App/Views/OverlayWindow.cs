using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using OledSentinel.App.Interop;
using OledSentinel.App.Rendering;
using OledSentinel.Core.Displays;

namespace OledSentinel.App.Views;

/// <summary>
/// An opaque black window locked to one monitor's full physical bounds. It never takes focus, so the
/// application the user was working in stays active underneath.
/// </summary>
internal sealed class OverlayWindow : Window
{
    private readonly PixelRect _bounds;
    private nint _handle;

    public OverlayWindow(DisplayInfo display)
    {
        _bounds = display.Bounds;
        Title = "OLED Sentinel overlay";
        WindowStyle = WindowStyle.None;
        ResizeMode = ResizeMode.NoResize;
        WindowStartupLocation = WindowStartupLocation.Manual;
        ShowInTaskbar = false;
        ShowActivated = false;
        Focusable = false;
        Topmost = true;
        Background = Brushes.Black;
        Cursor = Cursors.None;
        Content = Surface;
    }

    public AnimationSurface Surface { get; } = new();

    /// <summary>A click or key reached the overlay directly. Backup for the session-wide input poll.</summary>
    public event Action? InputReceived;

    public void ShowOnDisplay()
    {
        // Position the hidden window first so it is created at the target monitor's DPI and never flashes elsewhere.
        _handle = new WindowInteropHelper(this).EnsureHandle();
        Place();
        Show();
        Place();
    }

    /// <summary>Reasserts bounds and z-order, for example if another topmost window appeared.</summary>
    public void Place() =>
        NativeMethods.SetWindowPos(_handle, NativeMethods.HWND_TOPMOST,
            _bounds.Left, _bounds.Top, _bounds.Width, _bounds.Height, NativeMethods.SWP_NOACTIVATE);

    /// <summary>
    /// Presents the current picture again. WPF paints an unchanging window once, and Windows sometimes
    /// loses that one frame: the overlay is then on top, but the desktop still shows through.
    /// </summary>
    public void Repaint() => NativeMethods.RedrawWindow(_handle, 0, 0, NativeMethods.RDW_INVALIDATE);

    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);
        // PresentationSource.FromVisual is still null here when the handle is created before Show.
        HwndSource source = HwndSource.FromHwnd(new WindowInteropHelper(this).Handle)!;
        nint style = NativeMethods.GetWindowLongPtr(source.Handle, NativeMethods.GWL_EXSTYLE);
        NativeMethods.SetWindowLongPtr(source.Handle, NativeMethods.GWL_EXSTYLE,
            style | NativeMethods.WS_EX_NOACTIVATE | NativeMethods.WS_EX_TOOLWINDOW);
        int square = NativeMethods.DWMWCP_DONOTROUND;
        int noBorder = NativeMethods.DWMWA_COLOR_NONE;
        // Windows 11 only; older versions return an error that can be ignored.
        _ = NativeMethods.DwmSetWindowAttribute(source.Handle, NativeMethods.DWMWA_WINDOW_CORNER_PREFERENCE, ref square, sizeof(int));
        _ = NativeMethods.DwmSetWindowAttribute(source.Handle, NativeMethods.DWMWA_BORDER_COLOR, ref noBorder, sizeof(int));
        source.AddHook(WindowProc);
    }

    protected override void OnPreviewMouseDown(MouseButtonEventArgs e)
    {
        e.Handled = true;
        InputReceived?.Invoke();
    }

    protected override void OnPreviewKeyDown(KeyEventArgs e)
    {
        e.Handled = true;
        InputReceived?.Invoke();
    }

    private nint WindowProc(nint hwnd, int message, nint wParam, nint lParam, ref bool handled)
    {
        switch (message)
        {
            case NativeMethods.WM_WINDOWPOSCHANGING:
                // Moving between monitors of different DPI makes WPF rescale the window; the monitor bounds always win.
                NativeMethods.WINDOWPOS position = Marshal.PtrToStructure<NativeMethods.WINDOWPOS>(lParam);
                (position.X, position.Y, position.Width, position.Height) = (_bounds.Left, _bounds.Top, _bounds.Width, _bounds.Height);
                position.Flags &= ~(NativeMethods.SWP_NOMOVE | NativeMethods.SWP_NOSIZE);
                Marshal.StructureToPtr(position, lParam, false);
                break;
            case NativeMethods.WM_SETCURSOR:
                // Hidden only while over this window, without touching the system-wide cursor count.
                NativeMethods.SetCursor(0);
                handled = true;
                return 1;
            case NativeMethods.WM_MOUSEACTIVATE:
                handled = true;
                return NativeMethods.MA_NOACTIVATE;
        }

        return 0;
    }
}
