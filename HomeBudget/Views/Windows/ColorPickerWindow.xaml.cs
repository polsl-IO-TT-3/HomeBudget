using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace HomeBudget.Components;

public partial class ColorPickerWindow : Window
{
    private double _hue, _saturation, _value;
    private bool _updatingHex;
    public string SelectedColor { get; private set; } = "#5145A6";

    internal ColorPickerWindow(string initial)
    {
        InitializeComponent();
        Hex.Text = initial;
    }

    private void HexChanged(object sender, TextChangedEventArgs e)
    {
        if (_updatingHex) return;
        var digits = Hex.Text.StartsWith('#') ? Hex.Text[1..] : Hex.Text;
        if (digits.Length != 6 || !uint.TryParse(digits, NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out var rgb))
        {
            Apply.IsEnabled = false;
            return;
        }

        double r = (rgb >> 16) / 255.0, g = ((rgb >> 8) & 255) / 255.0, b = (rgb & 255) / 255.0;
        _value = Math.Max(r, Math.Max(g, b));
        var range = _value - Math.Min(r, Math.Min(g, b));
        _saturation = _value == 0 ? 0 : range / _value;
        if (range > 0)
        {
            double sector = _value == r ? (g - b) / range : _value == g ? 2 + (b - r) / range : 4 + (r - g) / range;
            _hue = (sector * 60 + 360) % 360;
        }
        RenderColor(updateHex: false);
    }

    private static Color FromHsv(double hue, double saturation, double value)
    {
        double sector = hue / 60 % 6;
        double chroma = value * saturation;
        double x = chroma * (1 - Math.Abs(sector % 2 - 1));
        var (r, g, b) = (int)sector switch
        {
            0 => (chroma, x, 0d), 1 => (x, chroma, 0d), 2 => (0d, chroma, x),
            3 => (0d, x, chroma), 4 => (x, 0d, chroma), _ => (chroma, 0d, x)
        };
        byte Channel(double c) => (byte)Math.Round(255 * (c + value - chroma));
        return Color.FromRgb(Channel(r), Channel(g), Channel(b));
    }

    private void RenderColor(bool updateHex = true)
    {
        var color = FromHsv(_hue, _saturation, _value);
        SelectedColor = $"#{color.R:X2}{color.G:X2}{color.B:X2}";
        Sample.Background = new SolidColorBrush(color);
        Field.Background = HueMark.Fill = new SolidColorBrush(FromHsv(_hue, 1, 1));
        FieldMark.Fill = Sample.Background;
        PositionMarkers();
        Apply.IsEnabled = true;
        if (!updateHex) return;
        _updatingHex = true;
        Hex.Text = SelectedColor;
        _updatingHex = false;
    }

    private void PositionMarkers()
    {
        Canvas.SetLeft(FieldMark, _saturation * Field.ActualWidth - FieldMark.Width / 2);
        Canvas.SetTop(FieldMark, (1 - _value) * Field.ActualHeight - FieldMark.Height / 2);
        Canvas.SetLeft(HueMark, _hue / 360 * HueStrip.ActualWidth - HueMark.Width / 2);
    }

    private void LayoutChanged(object sender, SizeChangedEventArgs e) => PositionMarkers();

    private void Pick(FrameworkElement area, Point point)
    {
        if (area.ActualWidth <= 0 || area.ActualHeight <= 0) return;
        double x = Math.Clamp(point.X / area.ActualWidth, 0, 1);
        if (area == HueStrip) _hue = x * 360;
        else
        {
            _saturation = x;
            _value = 1 - Math.Clamp(point.Y / area.ActualHeight, 0, 1);
        }
        RenderColor();
    }

    private void PointerDown(object sender, MouseButtonEventArgs e)
    {
        var area = (FrameworkElement)sender;
        area.Focus();
        area.CaptureMouse();
        Pick(area, e.GetPosition(area));
    }

    private void PointerMove(object sender, MouseEventArgs e)
    {
        var area = (FrameworkElement)sender;
        if (area.IsMouseCaptured && e.LeftButton == MouseButtonState.Pressed)
            Pick(area, e.GetPosition(area));
    }

    private void PointerUp(object sender, MouseButtonEventArgs e) => ((FrameworkElement)sender).ReleaseMouseCapture();

    private void AdjustKey(object sender, KeyEventArgs e)
    {
        if (e.Key is not (Key.Left or Key.Right or Key.Up or Key.Down)) return;
        int direction = e.Key is Key.Right or Key.Up ? 1 : -1;
        if (sender == HueStrip) _hue = Math.Clamp(_hue + direction, 0, 360);
        else if (e.Key is Key.Left or Key.Right) _saturation = Math.Clamp(_saturation + direction * .01, 0, 1);
        else _value = Math.Clamp(_value + direction * .01, 0, 1);
        RenderColor();
        e.Handled = true;
    }

    private void Copy_Click(object sender, RoutedEventArgs e)
    {
        try { Clipboard.SetText(SelectedColor); }
        catch (System.Runtime.InteropServices.COMException) { Hex.Focus(); Hex.SelectAll(); }
    }

    internal static Brush Contrast(string hex)
    {
        var c = (Color)ColorConverter.ConvertFromString(hex);
        static double Linear(byte value)
        {
            double channel = value / 255.0;
            return channel <= .04045 ? channel / 12.92 : Math.Pow((channel + .055) / 1.055, 2.4);
        }
        double luminance = .2126 * Linear(c.R) + .7152 * Linear(c.G) + .0722 * Linear(c.B);
        return luminance > .179 ? Brushes.Black : Brushes.White;
    }

    private void Apply_Click(object sender, RoutedEventArgs e) => DialogResult = true;
}
