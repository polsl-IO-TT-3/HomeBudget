using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using HomeBudget.Services;

namespace HomeBudget
{
    public partial class ProfilWindow : Window
    {
        private readonly IBudgetApi _api = BudgetApiProvider.Current;
        private readonly Gospodarstwo _gospodarstwo;
        private readonly ProfilDomownika? _edytowanyProfil;

        private string _wybranyKolor;
        private string _wybranaIkona;

        public bool CzyUsunieto { get; private set; }
        public ProfilDomownika? ZapisanyProfil { get; private set; }

        public ProfilWindow(Gospodarstwo gospodarstwo, ProfilDomownika? edytowanyProfil = null)
        {
            InitializeComponent();
            _gospodarstwo = gospodarstwo;
            _edytowanyProfil = edytowanyProfil;

            if (edytowanyProfil != null)
            {
                Title = "Edycja członka gospodarstwa";
                HeaderTitleText.Text = "Edytuj członka gospodarstwa";
                NazwaBox.Text = edytowanyProfil.Nazwa;
                _wybranyKolor = edytowanyProfil.Kolor;
                _wybranaIkona = edytowanyProfil.Ikona;
                DeleteProfileButton.Visibility = Visibility.Visible;
            }
            else
            {
                int idx = gospodarstwo.Profile.Count % ProfilDomownika.DostepneKolory.Length;
                _wybranyKolor = ProfilDomownika.DostepneKolory[idx];
                _wybranaIkona = string.Empty;
            }

            BuildColorButtons();
            BuildIconButtons();
            UpdatePreview();

            Loaded += (s, e) =>
            {
                NazwaBox.Focus();
                NazwaBox.SelectAll();
            };
        }

        private void BuildColorButtons()
        {
            ColorsPanel.Children.Clear();
            bool isCustomColorSelected = !ProfilDomownika.DostepneKolory.Any(
                c => string.Equals(c, _wybranyKolor, StringComparison.OrdinalIgnoreCase));

            foreach (string hex in ProfilDomownika.DostepneKolory)
            {
                bool isSelected = string.Equals(hex, _wybranyKolor, StringComparison.OrdinalIgnoreCase);
                var border = new Border
                {
                    Width = 30,
                    Height = 30,
                    CornerRadius = new CornerRadius(15),
                    Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString(hex)),
                    BorderBrush = isSelected ? new SolidColorBrush((Color)ColorConverter.ConvertFromString("#0F172A")) : Brushes.Transparent,
                    BorderThickness = new Thickness(isSelected ? 2.5 : 0),
                    Margin = new Thickness(0, 0, 8, 6),
                    Cursor = Cursors.Hand
                };

                border.MouseLeftButtonDown += (s, e) =>
                {
                    _wybranyKolor = hex;
                    BuildColorButtons();
                    UpdatePreview();
                };

                ColorsPanel.Children.Add(border);
            }

            // Ostatnie okienko "+" otwierające Color Picker
            Brush customBg = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#F8FAFC"));
            Brush plusFg = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#1E293B"));
            if (isCustomColorSelected)
            {
                try
                {
                    Color customCol = (Color)ColorConverter.ConvertFromString(_wybranyKolor);
                    customBg = new SolidColorBrush(customCol);
                    double luminance = 0.299 * customCol.R + 0.587 * customCol.G + 0.114 * customCol.B;
                    plusFg = luminance < 140 ? Brushes.White : new SolidColorBrush((Color)ColorConverter.ConvertFromString("#0F172A"));
                }
                catch { }
            }

            var customSwatch = new Border
            {
                Width = 30,
                Height = 30,
                CornerRadius = new CornerRadius(15),
                Background = customBg,
                BorderBrush = isCustomColorSelected
                    ? new SolidColorBrush((Color)ColorConverter.ConvertFromString("#0F172A"))
                    : new SolidColorBrush((Color)ColorConverter.ConvertFromString("#64748B")),
                BorderThickness = new Thickness(isCustomColorSelected ? 2.5 : 1.4),
                Margin = new Thickness(0, 0, 8, 6),
                Cursor = Cursors.Hand,
                ToolTip = "Wybierz własny kolor z Color Pickera",
                Child = new System.Windows.Shapes.Path
                {
                    Data = Geometry.Parse("M 5.5,0 L 5.5,11 M 0,5.5 L 11,5.5"),
                    Width = 11,
                    Height = 11,
                    Stroke = plusFg,
                    StrokeThickness = 2,
                    StrokeStartLineCap = PenLineCap.Round,
                    StrokeEndLineCap = PenLineCap.Round,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    VerticalAlignment = VerticalAlignment.Center
                }
            };

            customSwatch.MouseLeftButtonDown += (s, e) =>
            {
                var picker = new ColorPickerWindow(_wybranyKolor)
                {
                    Owner = this
                };

                if (picker.ShowDialog() == true)
                {
                    _wybranyKolor = picker.SelectedHexColor;
                    BuildColorButtons();
                    UpdatePreview();
                }
            };

            ColorsPanel.Children.Add(customSwatch);
        }

        private void BuildIconButtons()
        {
            IconsPanel.Children.Clear();
            foreach (string icon in ProfilDomownika.DostepneIkony)
            {
                bool isSelected = icon == _wybranaIkona;
                string label = string.IsNullOrEmpty(icon) ? "AB" : icon;

                var btn = new Button
                {
                    Content = label,
                    Width = 36,
                    Height = 34,
                    FontSize = string.IsNullOrEmpty(icon) ? 11.5 : 16,
                    FontWeight = FontWeights.SemiBold,
                    Margin = new Thickness(0, 0, 6, 6),
                    Cursor = Cursors.Hand,
                    Background = isSelected
                        ? new SolidColorBrush((Color)ColorConverter.ConvertFromString("#EEF2FF"))
                        : Brushes.White,
                    BorderBrush = isSelected
                        ? new SolidColorBrush((Color)ColorConverter.ConvertFromString("#4F46E5"))
                        : new SolidColorBrush((Color)ColorConverter.ConvertFromString("#CBD5E1")),
                    BorderThickness = new Thickness(isSelected ? 1.8 : 1),
                    ToolTip = string.IsNullOrEmpty(icon) ? "Automatyczne inicjały z imienia" : $"Ikona {icon}"
                };

                btn.Click += (s, e) =>
                {
                    _wybranaIkona = icon;
                    BuildIconButtons();
                    UpdatePreview();
                };

                IconsPanel.Children.Add(btn);
            }
        }

        private void NazwaBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (ErrorText != null) ErrorText.Text = string.Empty;
            UpdatePreview();
        }

        private void UpdatePreview()
        {
            if (PreviewBorder == null || PreviewText == null) return;

            try
            {
                PreviewBorder.Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString(_wybranyKolor));
            }
            catch
            {
                PreviewBorder.Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#6366F1"));
            }

            if (!string.IsNullOrWhiteSpace(_wybranaIkona))
            {
                PreviewText.Text = _wybranaIkona;
            }
            else
            {
                string nazwa = NazwaBox?.Text?.Trim() ?? string.Empty;
                if (string.IsNullOrEmpty(nazwa))
                {
                    PreviewText.Text = "?";
                }
                else
                {
                    var parts = nazwa.Split(' ', StringSplitOptions.RemoveEmptyEntries);
                    PreviewText.Text = parts.Length >= 2
                        ? $"{char.ToUpper(parts[0][0])}{char.ToUpper(parts[1][0])}"
                        : char.ToUpper(parts[0][0]).ToString();
                }
            }
        }

        private void Zapisz_Click(object sender, RoutedEventArgs e)
        {
            ErrorText.Text = string.Empty;
            string nazwa = NazwaBox.Text.Trim();

            if (string.IsNullOrEmpty(nazwa))
            {
                ErrorText.Text = "Podaj imię lub nazwę członka gospodarstwa.";
                return;
            }

            bool duplicate = _gospodarstwo.Profile.Any(p =>
                p != _edytowanyProfil &&
                string.Equals(p.Nazwa.Trim(), nazwa, StringComparison.OrdinalIgnoreCase));

            if (duplicate)
            {
                ErrorText.Text = "Osoba o takiej nazwie jest już dodana do tego gospodarstwa.";
                return;
            }

            ZapisanyProfil = _api.SaveMember(_gospodarstwo, _edytowanyProfil, nazwa, _wybranyKolor, _wybranaIkona);
            DialogResult = true;
            Close();
        }

        private void Usun_Click(object sender, RoutedEventArgs e)
        {
            if (_edytowanyProfil == null) return;

            var confirm = MessageBox.Show(
                this,
                $"Czy na pewno chcesz usunąć „{_edytowanyProfil.Nazwa}” z listy członków gospodarstwa? Zapisane transakcje pozostaną w budżecie.",
                "Usuwanie członka gospodarstwa",
                MessageBoxButton.YesNo,
                MessageBoxImage.Warning);

            if (confirm != MessageBoxResult.Yes) return;

            _api.DeleteMember(_gospodarstwo, _edytowanyProfil);
            CzyUsunieto = true;
            DialogResult = true;
            Close();
        }
    }
}
