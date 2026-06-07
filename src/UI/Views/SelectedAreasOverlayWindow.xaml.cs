using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Effects;
using BabeMacro.Core.Models;

namespace BabeMacro.UI.Views;

public partial class SelectedAreasOverlayWindow : Window
{
    private static readonly Color[] Palette =
    [
        Color.FromRgb(0, 255, 80)
    ];

    private readonly WindowTarget _target;
    private readonly List<AreaVisual> _areas;
    private double _dpiScaleX = 1.0;
    private double _dpiScaleY = 1.0;

    public SelectedAreasOverlayWindow(WindowTarget target, IEnumerable<SelectedAreaOverlayItem> areas)
    {
        InitializeComponent();
        _target = target;
        _areas = areas
            .Where(area => !area.Area.IsEmpty)
            .Select((area, index) => new AreaVisual(area, area.Area.Clamp(target.ClientSize), Palette[index % Palette.Length]))
            .ToList();

        Left = target.ScreenBounds.X;
        Top = target.ScreenBounds.Y;
        Width = target.ScreenBounds.Width;
        Height = target.ScreenBounds.Height;
        SourceInitialized += (_, _) =>
        {
            ApplyPhysicalBounds();
            BuildAreaVisuals();
        };
    }

    public event EventHandler<IReadOnlyList<SelectedAreaOverlayResult>>? SaveRequested;

    private void BuildAreaVisuals()
    {
        OverlayCanvas.Children.Clear();

        foreach (var area in _areas)
        {
            var brush = new SolidColorBrush(area.Color);

            area.Box = new Grid
            {
                Background = Brushes.Transparent,
                Cursor = Cursors.SizeAll
            };

            area.Box.Children.Add(new Border
            {
                BorderBrush = brush,
                BorderThickness = new Thickness(1),
                Background = Brushes.Transparent,
                Effect = new DropShadowEffect
                {
                    Color = area.Color,
                    BlurRadius = 7,
                    ShadowDepth = 0,
                    Opacity = 0.95
                }
            });

            var dragThumb = new Thumb
            {
                Background = Brushes.Transparent,
                Cursor = Cursors.SizeAll,
                Template = CreateTransparentThumbTemplate()
            };
            dragThumb.DragDelta += (_, e) => MoveArea(area, e.HorizontalChange, e.VerticalChange);
            area.Box.Children.Add(dragThumb);

            var resizeThumb = new Thumb
            {
                Width = 12,
                Height = 12,
                HorizontalAlignment = HorizontalAlignment.Right,
                VerticalAlignment = VerticalAlignment.Bottom,
                Background = Brushes.Transparent,
                BorderBrush = brush,
                BorderThickness = new Thickness(1),
                Cursor = Cursors.SizeNWSE,
                Template = CreateTransparentThumbTemplate()
            };
            resizeThumb.DragDelta += (_, e) => ResizeArea(area, e.HorizontalChange, e.VerticalChange);
            area.Box.Children.Add(resizeThumb);

            area.Box.Children.Add(new Border
            {
                Width = 12,
                Height = 12,
                HorizontalAlignment = HorizontalAlignment.Right,
                VerticalAlignment = VerticalAlignment.Bottom,
                BorderBrush = brush,
                BorderThickness = new Thickness(1),
                Background = Brushes.Transparent,
                IsHitTestVisible = false,
                Effect = new DropShadowEffect
                {
                    Color = area.Color,
                    BlurRadius = 5,
                    ShadowDepth = 0,
                    Opacity = 0.9
                }
            });

            area.Label = new Border
            {
                Background = new SolidColorBrush(Color.FromArgb(230, 15, 21, 28)),
                BorderBrush = brush,
                BorderThickness = new Thickness(1),
                Padding = new Thickness(5, 2, 5, 2),
                Child = new TextBlock
                {
                    Text = area.Item.Label,
                    Foreground = new SolidColorBrush(Color.FromRgb(0xF3, 0xEE, 0xF8)),
                    FontSize = 12,
                    TextTrimming = TextTrimming.CharacterEllipsis,
                    MaxWidth = 180
                }
            };

            OverlayCanvas.Children.Add(area.Box);
            OverlayCanvas.Children.Add(area.Label);
            UpdateAreaVisual(area);
        }

        StatusText.Text = _areas.Count == 0
            ? "Gosterilecek secili alan yok"
            : "Alanlari surukle veya koseden boyutlandir";
    }

    private void MoveArea(AreaVisual area, double horizontalChange, double verticalChange)
    {
        var dx = (int)Math.Round(horizontalChange * _dpiScaleX);
        var dy = (int)Math.Round(verticalChange * _dpiScaleY);
        var maxX = Math.Max(0, _target.ClientSize.Width - area.Rect.Width);
        var maxY = Math.Max(0, _target.ClientSize.Height - area.Rect.Height);
        area.Rect = area.Rect with
        {
            X = Math.Clamp(area.Rect.X + dx, 0, maxX),
            Y = Math.Clamp(area.Rect.Y + dy, 0, maxY)
        };
        UpdateAreaVisual(area);
        StatusText.Text = $"{area.Item.Label}: {area.Rect.X},{area.Rect.Y} {area.Rect.Width}x{area.Rect.Height}";
    }

    private void ResizeArea(AreaVisual area, double horizontalChange, double verticalChange)
    {
        var dw = (int)Math.Round(horizontalChange * _dpiScaleX);
        var dh = (int)Math.Round(verticalChange * _dpiScaleY);
        area.Rect = area.Rect with
        {
            Width = Math.Clamp(area.Rect.Width + dw, 1, Math.Max(1, _target.ClientSize.Width - area.Rect.X)),
            Height = Math.Clamp(area.Rect.Height + dh, 1, Math.Max(1, _target.ClientSize.Height - area.Rect.Y))
        };
        UpdateAreaVisual(area);
        StatusText.Text = $"{area.Item.Label}: {area.Rect.X},{area.Rect.Y} {area.Rect.Width}x{area.Rect.Height}";
    }

    private void UpdateAreaVisual(AreaVisual area)
    {
        if (area.Box is null || area.Label is null)
        {
            return;
        }

        var left = area.Rect.X / _dpiScaleX;
        var top = area.Rect.Y / _dpiScaleY;
        var width = Math.Max(1, area.Rect.Width / _dpiScaleX);
        var height = Math.Max(1, area.Rect.Height / _dpiScaleY);

        Canvas.SetLeft(area.Box, left);
        Canvas.SetTop(area.Box, top);
        area.Box.Width = width;
        area.Box.Height = height;

        var windowWidth = ActualWidth > 0 ? ActualWidth : _target.ScreenBounds.Width / _dpiScaleX;
        var windowHeight = ActualHeight > 0 ? ActualHeight : _target.ScreenBounds.Height / _dpiScaleY;
        var labelLeft = Math.Min((area.Rect.Right + 6) / _dpiScaleX, Math.Max(0, windowWidth - 190));
        var labelTop = Math.Clamp(top, 0, Math.Max(0, windowHeight - 28));
        Canvas.SetLeft(area.Label, labelLeft);
        Canvas.SetTop(area.Label, labelTop);
    }

    private void Save_Click(object sender, RoutedEventArgs e)
    {
        SaveRequested?.Invoke(this, _areas
            .Select(area => new SelectedAreaOverlayResult(area.Item.Id, area.Rect.Clamp(_target.ClientSize)))
            .ToList());
        StatusText.Text = "Alanlar kaydedildi";
    }

    private void Close_Click(object sender, RoutedEventArgs e)
    {
        Close();
    }

    private void Window_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Escape)
        {
            Close();
        }
    }

    private static ControlTemplate CreateTransparentThumbTemplate()
    {
        var template = new ControlTemplate(typeof(Thumb));
        var border = new FrameworkElementFactory(typeof(Border));
        border.SetValue(Border.BackgroundProperty, Brushes.Transparent);
        border.SetValue(Border.BorderBrushProperty, Brushes.Transparent);
        border.SetValue(Border.BorderThicknessProperty, new Thickness(0));
        template.VisualTree = border;
        return template;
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

    private sealed class AreaVisual(SelectedAreaOverlayItem item, ClientRect rect, Color color)
    {
        public SelectedAreaOverlayItem Item { get; } = item;
        public ClientRect Rect { get; set; } = rect;
        public Color Color { get; } = color;
        public Grid? Box { get; set; }
        public Border? Label { get; set; }
    }

    private static class Native
    {
        [System.Runtime.InteropServices.DllImport("user32.dll", SetLastError = true)]
        internal static extern bool SetWindowPos(nint hWnd, nint hWndInsertAfter, int x, int y, int cx, int cy, uint uFlags);
    }
}

public sealed record SelectedAreaOverlayItem(string Id, string Label, ClientRect Area);

public sealed record SelectedAreaOverlayResult(string Id, ClientRect Area);
