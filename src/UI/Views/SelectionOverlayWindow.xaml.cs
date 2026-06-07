using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using BabeMacro.Core.Models;

namespace BabeMacro.UI.Views;

public partial class SelectionOverlayWindow : Window
{
    private readonly WindowTarget _target;
    private readonly bool _rectangleMode;
    private Point _start;
    private bool _dragging;
    private double _dpiScaleX = 1.0;
    private double _dpiScaleY = 1.0;

    private SelectionOverlayWindow(WindowTarget target, bool rectangleMode, ClientRect? initialArea)
    {
        InitializeComponent();
        _target = target;
        _rectangleMode = rectangleMode;

        Left = target.ScreenBounds.X;
        Top = target.ScreenBounds.Y;
        Width = target.ScreenBounds.Width;
        Height = target.ScreenBounds.Height;
        SourceInitialized += (_, _) => ApplyPhysicalBounds();

        if (initialArea is { IsEmpty: false } area)
        {
            ShowRect(area);
            SelectedRect = area;
        }
    }

    public ClientPoint? SelectedPoint { get; private set; }
    public ClientRect? SelectedRect { get; private set; }

    public static SelectionOverlayWindow ForPoint(WindowTarget target) => new(target, false, null);

    public static SelectionOverlayWindow ForRectangle(WindowTarget target, ClientRect initialArea) => new(target, true, initialArea);

    private void Window_MouseDown(object sender, MouseButtonEventArgs e)
    {
        var position = e.GetPosition(this);
        if (!_rectangleMode)
        {
            SelectedPoint = ToClientPoint(position);
            DialogResult = true;
            Close();
            return;
        }

        _start = position;
        _dragging = true;
        CaptureMouse();
        ShowRect(new ClientRect((int)_start.X, (int)_start.Y, 1, 1));
    }

    private void Window_MouseMove(object sender, MouseEventArgs e)
    {
        if (!_rectangleMode || !_dragging)
        {
            return;
        }

        var current = e.GetPosition(this);
        var rect = ToClientRect(_start, current);
        SelectedRect = rect;
        ShowRect(rect);
    }

    private void Window_MouseUp(object sender, MouseButtonEventArgs e)
    {
        if (!_rectangleMode || !_dragging)
        {
            return;
        }

        _dragging = false;
        ReleaseMouseCapture();
        var current = e.GetPosition(this);
        SelectedRect = ToClientRect(_start, current);
        DialogResult = true;
        Close();
    }

    private void Window_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Escape)
        {
            DialogResult = false;
            Close();
            return;
        }

        if (e.Key == Key.Enter && _rectangleMode && SelectedRect is { IsEmpty: false })
        {
            DialogResult = true;
            Close();
        }
    }

    private ClientPoint ToClientPoint(Point point)
    {
        return new ClientPoint(
            Math.Clamp((int)Math.Round(point.X * _dpiScaleX), 0, Math.Max(0, _target.ClientSize.Width - 1)),
            Math.Clamp((int)Math.Round(point.Y * _dpiScaleY), 0, Math.Max(0, _target.ClientSize.Height - 1)));
    }

    private ClientRect ToClientRect(Point a, Point b)
    {
        var x = (int)Math.Round(Math.Min(a.X, b.X) * _dpiScaleX);
        var y = (int)Math.Round(Math.Min(a.Y, b.Y) * _dpiScaleY);
        var right = (int)Math.Round(Math.Max(a.X, b.X) * _dpiScaleX);
        var bottom = (int)Math.Round(Math.Max(a.Y, b.Y) * _dpiScaleY);
        return new ClientRect(x, y, Math.Max(1, right - x), Math.Max(1, bottom - y)).Clamp(_target.ClientSize);
    }

    private void ShowRect(ClientRect rect)
    {
        SelectionBorder.Visibility = Visibility.Visible;
        Canvas.SetLeft(SelectionBorder, rect.X / _dpiScaleX);
        Canvas.SetTop(SelectionBorder, rect.Y / _dpiScaleY);
        SelectionBorder.Width = rect.Width / _dpiScaleX;
        SelectionBorder.Height = rect.Height / _dpiScaleY;
    }

    private void ApplyPhysicalBounds()
    {
        var dpi = VisualTreeHelper.GetDpi(this);
        _dpiScaleX = dpi.DpiScaleX;
        _dpiScaleY = dpi.DpiScaleY;
        Width = _target.ScreenBounds.Width / _dpiScaleX;
        Height = _target.ScreenBounds.Height / _dpiScaleY;

        var handle = new WindowInteropHelper(this).Handle;
        Native.SetWindowPos(
            handle,
            -1,
            _target.ScreenBounds.X,
            _target.ScreenBounds.Y,
            _target.ScreenBounds.Width,
            _target.ScreenBounds.Height,
            0x0040);
    }

    private static class Native
    {
        [System.Runtime.InteropServices.DllImport("user32.dll", SetLastError = true)]
        internal static extern bool SetWindowPos(nint hWnd, nint hWndInsertAfter, int x, int y, int cx, int cy, uint uFlags);
    }
}
