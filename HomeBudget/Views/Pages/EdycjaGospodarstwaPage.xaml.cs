using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using HomeBudget.Services;
using Microsoft.Win32;

namespace HomeBudget
{
    public partial class EdycjaGospodarstwaPage : Page
    {
        private readonly IBudgetApi _api = BudgetApiProvider.Current;
        private readonly Gospodarstwo _gospodarstwo;
        private readonly Action<bool>? _onFinished;
        private string _wybranaIkona;
        private string _wybranyKolor;
        private string? _logoObrazekBase64;

        public EdycjaGospodarstwaPage(Gospodarstwo gospodarstwo, Action<bool>? onFinished = null)
        {
            InitializeComponent();
            _gospodarstwo = gospodarstwo;
            _onFinished = onFinished;
            _wybranaIkona = gospodarstwo.LogoIkona;
            _wybranyKolor = gospodarstwo.LogoKolor;
            _logoObrazekBase64 = gospodarstwo.LogoObrazekBase64;

            NowaNazwaBox.Text = gospodarstwo.Nazwa;
            StareHasloPanel.Visibility = gospodarstwo.CzyChronione ? Visibility.Visible : Visibility.Collapsed;

            BuildLogoIconButtons();
            BuildLogoColorButtons();
            UpdateLogoPreview();

            Loaded += (s, e) =>
            {
                var okno = Window.GetWindow(this);
                if (okno != null) okno.Title = "Edycja gospodarstwa";
                NowaNazwaBox.SelectAll();
                NowaNazwaBox.Focus();
            };
        }

        private void BuildLogoIconButtons()
        {
            LogoIconsPanel.Children.Clear();
            foreach (string icon in Gospodarstwo.DostepneIkonyLogo)
            {
                bool isSelected = string.IsNullOrEmpty(_logoObrazekBase64) && icon == _wybranaIkona;
                var btn = new Button
                {
                    Content = string.IsNullOrEmpty(icon) ? "AB" : icon,
                    Width = 34,
                    Height = 32,
                    FontSize = string.IsNullOrEmpty(icon) ? 11 : 16,
                    FontWeight = FontWeights.SemiBold,
                    Margin = new Thickness(0, 0, 5, 5),
                    Cursor = Cursors.Hand,
                    Background = isSelected
                        ? new SolidColorBrush((Color)ColorConverter.ConvertFromString("#DBEAFE"))
                        : Brushes.White,
                    BorderBrush = isSelected
                        ? new SolidColorBrush((Color)ColorConverter.ConvertFromString("#1E293B"))
                        : new SolidColorBrush((Color)ColorConverter.ConvertFromString("#CBD5E1")),
                    BorderThickness = new Thickness(isSelected ? 1.8 : 1),
                    ToolTip = string.IsNullOrEmpty(icon) ? "Automatyczne inicjały z nazwy" : $"Ikona {icon}"
                };

                btn.Click += (s, e) =>
                {
                    _logoObrazekBase64 = null;
                    _wybranaIkona = icon;
                    BuildLogoIconButtons();
                    UpdateLogoPreview();
                };

                LogoIconsPanel.Children.Add(btn);
            }
        }

        private void BuildLogoColorButtons()
        {
            LogoColorsPanel.Children.Clear();
            bool isCustom = !Gospodarstwo.DostepneKoloryLogo.Any(
                c => string.Equals(c, _wybranyKolor, StringComparison.OrdinalIgnoreCase));

            foreach (string hex in Gospodarstwo.DostepneKoloryLogo)
            {
                bool isSelected = string.Equals(hex, _wybranyKolor, StringComparison.OrdinalIgnoreCase);
                var swatch = new Border
                {
                    Width = 26,
                    Height = 26,
                    CornerRadius = new CornerRadius(13),
                    Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString(hex)),
                    BorderBrush = isSelected
                        ? new SolidColorBrush((Color)ColorConverter.ConvertFromString("#0F172A"))
                        : new SolidColorBrush((Color)ColorConverter.ConvertFromString("#94A3B8")),
                    BorderThickness = new Thickness(isSelected ? 2.4 : 1),
                    Margin = new Thickness(0, 0, 7, 4),
                    Cursor = Cursors.Hand
                };

                swatch.MouseLeftButtonDown += (s, e) =>
                {
                    _wybranyKolor = hex;
                    BuildLogoColorButtons();
                    UpdateLogoPreview();
                };

                LogoColorsPanel.Children.Add(swatch);
            }

            Brush customBg = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#F8FAFC"));
            Brush plusFg = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#1E293B"));
            if (isCustom)
            {
                try
                {
                    Color col = (Color)ColorConverter.ConvertFromString(_wybranyKolor);
                    customBg = new SolidColorBrush(col);
                    double lum = 0.299 * col.R + 0.587 * col.G + 0.114 * col.B;
                    plusFg = lum < 145 ? Brushes.White : new SolidColorBrush((Color)ColorConverter.ConvertFromString("#0F172A"));
                }
                catch { }
            }

            var plusSwatch = new Border
            {
                Width = 26,
                Height = 26,
                CornerRadius = new CornerRadius(13),
                Background = customBg,
                BorderBrush = isCustom
                    ? new SolidColorBrush((Color)ColorConverter.ConvertFromString("#0F172A"))
                    : new SolidColorBrush((Color)ColorConverter.ConvertFromString("#64748B")),
                BorderThickness = new Thickness(isCustom ? 2.4 : 1.3),
                Margin = new Thickness(0, 0, 7, 4),
                Cursor = Cursors.Hand,
                ToolTip = "Wybierz własny kolor z Color Pickera",
                Child = new System.Windows.Shapes.Path
                {
                    Data = Geometry.Parse("M 4.5,0 L 4.5,9 M 0,4.5 L 9,4.5"),
                    Width = 9,
                    Height = 9,
                    Stroke = plusFg,
                    StrokeThickness = 1.9,
                    StrokeStartLineCap = PenLineCap.Round,
                    StrokeEndLineCap = PenLineCap.Round,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    VerticalAlignment = VerticalAlignment.Center
                }
            };

            plusSwatch.MouseLeftButtonDown += (s, e) =>
            {
                var picker = new ColorPickerWindow(_wybranyKolor)
                {
                    Owner = Window.GetWindow(this)
                };
                if (picker.ShowDialog() == true)
                {
                    _wybranyKolor = picker.SelectedHexColor;
                    BuildLogoColorButtons();
                    UpdateLogoPreview();
                }
            };

            LogoColorsPanel.Children.Add(plusSwatch);
        }

        private void NowaNazwaBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            UpdateLogoPreview();
        }

        private void WczytajLogo_Click(object sender, RoutedEventArgs e)
        {
            var dialog = new OpenFileDialog
            {
                Title = "Wybierz obrazek jako logo gospodarstwa",
                Filter = "Obrazy (*.png;*.jpg;*.jpeg;*.bmp;*.ico)|*.png;*.jpg;*.jpeg;*.bmp;*.ico"
            };

            if (dialog.ShowDialog() == true)
            {
                string? b64 = Gospodarstwo.WczytajObrazekJakoBase64(dialog.FileName);
                if (string.IsNullOrEmpty(b64))
                {
                    ErrorText.Text = "Nie udało się wczytać wybranego pliku graficznego.";
                    return;
                }

                ErrorText.Text = string.Empty;
                _logoObrazekBase64 = b64;
                BuildLogoIconButtons();
                UpdateLogoPreview();
            }
        }

        private void UsunObrazek_Click(object sender, RoutedEventArgs e)
        {
            _logoObrazekBase64 = null;
            BuildLogoIconButtons();
            UpdateLogoPreview();
        }

        private void UpdateLogoPreview()
        {
            if (LogoPreviewBorder == null) return;

            try
            {
                Color c = (Color)ColorConverter.ConvertFromString(_wybranyKolor);
                LogoPreviewBorder.Background = new SolidColorBrush(c);
                double lum = 0.299 * c.R + 0.587 * c.G + 0.114 * c.B;
                LogoPreviewText.Foreground = lum < 145
                    ? Brushes.White
                    : new SolidColorBrush((Color)ColorConverter.ConvertFromString("#1E293B"));
            }
            catch
            {
                LogoPreviewBorder.Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#EEF2FF"));
            }

            if (!string.IsNullOrEmpty(_logoObrazekBase64))
            {
                try
                {
                    byte[] bytes = Convert.FromBase64String(_logoObrazekBase64);
                    using var ms = new MemoryStream(bytes);
                    var bmp = new BitmapImage();
                    bmp.BeginInit();
                    bmp.CacheOption = BitmapCacheOption.OnLoad;
                    bmp.StreamSource = ms;
                    bmp.EndInit();
                    bmp.Freeze();

                    LogoPreviewImageBrush.ImageSource = bmp;
                    LogoPreviewImageEllipse.Visibility = Visibility.Visible;
                    UsunObrazekButton.Visibility = Visibility.Visible;
                    return;
                }
                catch { }
            }

            LogoPreviewImageEllipse.Visibility = Visibility.Collapsed;
            UsunObrazekButton.Visibility = Visibility.Collapsed;

            if (!string.IsNullOrWhiteSpace(_wybranaIkona))
            {
                LogoPreviewText.Text = _wybranaIkona;
            }
            else
            {
                string nazwa = NowaNazwaBox?.Text?.Trim() ?? string.Empty;
                if (string.IsNullOrEmpty(nazwa))
                {
                    LogoPreviewText.Text = "?";
                }
                else
                {
                    var parts = nazwa.Split(' ', StringSplitOptions.RemoveEmptyEntries);
                    LogoPreviewText.Text = parts.Length >= 2
                        ? $"{char.ToUpper(parts[0][0])}{char.ToUpper(parts[1][0])}"
                        : char.ToUpper(parts[0][0]).ToString();
                }
            }
        }

        private void Cofnij_Click(object sender, RoutedEventArgs e)
        {
            if (_onFinished != null)
            {
                _onFinished(false);
                return;
            }
            WrocDoListy();
        }

        private void Zapisz_Click(object sender, RoutedEventArgs e)
        {
            ErrorText.Text = string.Empty;

            string nowaNazwa = NowaNazwaBox.Text.Trim();
            if (string.IsNullOrEmpty(nowaNazwa))
            {
                ErrorText.Text = "Nazwa gospodarstwa nie może być pusta.";
                return;
            }

            if (_api.HouseholdNameExists(nowaNazwa, _gospodarstwo))
            {
                ErrorText.Text = "Gospodarstwo o takiej nazwie już istnieje.";
                return;
            }

            if (_gospodarstwo.CzyChronione && !_gospodarstwo.SprawdzHaslo(StareHasloBox.Password))
            {
                ErrorText.Text = "Nieprawidłowe obecne hasło.";
                StareHasloBox.Clear();
                StareHasloBox.Focus();
                return;
            }

            _api.UpdateHousehold(
                _gospodarstwo,
                nowaNazwa,
                _wybranaIkona,
                _wybranyKolor,
                _logoObrazekBase64,
                NoweHasloBox.Password);

            if (_onFinished != null)
            {
                _onFinished(true);
                return;
            }
            WrocDoListy();
        }

        private void WrocDoListy()
        {
            if (NavigationService != null)
            {
                NavigationService.Navigate(new ListaGospodarstwPage());
                while (NavigationService.CanGoBack)
                {
                    NavigationService.RemoveBackEntry();
                }
            }
        }
    }
}
