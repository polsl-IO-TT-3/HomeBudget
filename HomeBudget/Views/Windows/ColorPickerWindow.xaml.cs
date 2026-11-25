using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace HomeBudget
{
    public partial class ColorPickerWindow : Window
    {
        private bool _isUpdating;
        private bool _isDraggingSv;
        private double _hue;        // 0..360
        private double _saturation; // 0..1
        private double _value;      // 0..1

        public string SelectedHexColor { get; private set; } = "#6366F1";

        public ColorPickerWindow(string? initialHex = null)
        {
            InitializeComponent();

            Color startColor = ParseHexOrDefault(initialHex, Color.FromRgb(99, 102, 241));
            RgbToHsv(startColor, out _hue, out _saturation, out _value);

            Loaded += (s, e) => SyncAllFromHsv();
        }

        private static Color ParseHexOrDefault(string? hex, Color fallback)
        {
            if (string.IsNullOrWhiteSpace(hex)) return fallback;
            try
            {
                return (Color)ColorConverter.ConvertFromString(hex.Trim());
            }
            catch
            {
                return fallback;
            }
        }

        private void SyncAllFromHsv(bool skipHexUpdate = false)
        {
            _isUpdating = true;
            try
            {
                HueSlider.Value = _hue;
                HueBaseRect.Fill = new SolidColorBrush(HsvToRgb(_hue, 1.0, 1.0));

                Color c = HsvToRgb(_hue, _saturation, _value);
                RSlider.Value = c.R;
                GSlider.Value = c.G;
                BSlider.Value = c.B;
                RValueText.Text = c.R.ToString();
                GValueText.Text = c.G.ToString();
                BValueText.Text = c.B.ToString();

                SelectedHexColor = $"#{c.R:X2}{c.G:X2}{c.B:X2}";
                SelectedColorPreview.Background = new SolidColorBrush(c);

                if (!skipHexUpdate)
                {
                    HexBox.Text = SelectedHexColor;
                }

                UpdateThumbPosition();
            }
            finally
            {
                _isUpdating = false;
            }
        }

        private void UpdateThumbPosition()
        {
            double w = SvCanvas.ActualWidth;
            double h = SvCanvas.ActualHeight;
            if (w <= 0 || h <= 0) return;

            double x = Math.Clamp(_saturation, 0, 1) * w - (SvThumb.Width / 2.0);
            double y = (1.0 - Math.Clamp(_value, 0, 1)) * h - (SvThumb.Height / 2.0);
            Canvas.SetLeft(SvThumb, x);
            Canvas.SetTop(SvThumb, y);
        }

        private void UpdateFromSvPoint(Point p)
        {
            double w = SvCanvas.ActualWidth;
            double h = SvCanvas.ActualHeight;
            if (w <= 0 || h <= 0) return;

            _saturation = Math.Clamp(p.X / w, 0.0, 1.0);
            _value = Math.Clamp(1.0 - (p.Y / h), 0.0, 1.0);
            SyncAllFromHsv();
        }

        private void SvCanvas_MouseDown(object sender, MouseButtonEventArgs e)
        {
            _isDraggingSv = true;
            SvCanvas.CaptureMouse();
            UpdateFromSvPoint(e.GetPosition(SvCanvas));
        }

        private void SvCanvas_MouseMove(object sender, MouseEventArgs e)
        {
            if (!_isDraggingSv || e.LeftButton != MouseButtonState.Pressed) return;
            UpdateFromSvPoint(e.GetPosition(SvCanvas));
        }

        private void SvCanvas_MouseUp(object sender, MouseButtonEventArgs e)
        {
            if (!_isDraggingSv) return;
            _isDraggingSv = false;
            SvCanvas.ReleaseMouseCapture();
        }

        private void HueSlider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
        {
            if (_isUpdating || !IsLoaded) return;
            _hue = HueSlider.Value;
            SyncAllFromHsv();
        }

        private void RgbSlider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
        {
            if (_isUpdating || !IsLoaded) return;
            Color c = Color.FromRgb((byte)RSlider.Value, (byte)GSlider.Value, (byte)BSlider.Value);
            RgbToHsv(c, out double h, out double s, out double v);
            if (s > 0.001) _hue = h;
            _saturation = s;
            _value = v;
            SyncAllFromHsv();
        }

        private void HexBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (_isUpdating || !IsLoaded) return;
            string text = HexBox.Text.Trim();
            if (!text.StartsWith("#")) text = "#" + text;
            if (text.Length != 7) return;

            try
            {
                Color c = (Color)ColorConverter.ConvertFromString(text);
                RgbToHsv(c, out double h, out double s, out double v);
                if (s > 0.001) _hue = h;
                _saturation = s;
                _value = v;
                SyncAllFromHsv(skipHexUpdate: true);
            }
            catch
            {
                // Ignoruj niepoprawny niepełny kod HEX podczas wpisywania
            }
        }

        private void Wybierz_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = true;
            Close();
        }

        private static void RgbToHsv(Color c, out double h, out double s, out double v)
        {
            double r = c.R / 255.0;
            double g = c.G / 255.0;
            double b = c.B / 255.0;

            double max = Math.Max(r, Math.Max(g, b));
            double min = Math.Min(r, Math.Min(g, b));
            double delta = max - min;

            h = 0;
            if (delta > 0.00001)
            {
                if (Math.Abs(max - r) < 0.00001)
                    h = 60.0 * (((g - b) / delta) % 6.0);
                else if (Math.Abs(max - g) < 0.00001)
                    h = 60.0 * (((b - r) / delta) + 2.0);
                else
                    h = 60.0 * (((r - g) / delta) + 4.0);

                if (h < 0) h += 360.0;
            }

            s = max <= 0.00001 ? 0 : delta / max;
            v = max;
        }

        private static Color HsvToRgb(double h, double s, double v)
        {
            h = ((h % 360.0) + 360.0) % 360.0;
            double c = v * s;
            double x = c * (1.0 - Math.Abs((h / 60.0) % 2.0 - 1.0));
            double m = v - c;

            double r1, g1, b1;
            if (h < 60) { r1 = c; g1 = x; b1 = 0; }
            else if (h < 120) { r1 = x; g1 = c; b1 = 0; }
            else if (h < 180) { r1 = 0; g1 = c; b1 = x; }
            else if (h < 240) { r1 = 0; g1 = x; b1 = c; }
            else if (h < 300) { r1 = x; g1 = 0; b1 = c; }
            else { r1 = c; g1 = 0; b1 = x; }

            byte r = (byte)Math.Clamp(Math.Round((r1 + m) * 255.0), 0, 255);
            byte g = (byte)Math.Clamp(Math.Round((g1 + m) * 255.0), 0, 255);
            byte b = (byte)Math.Clamp(Math.Round((b1 + m) * 255.0), 0, 255);
            return Color.FromRgb(r, g, b);
        }
    }
}
