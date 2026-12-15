using System;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using HomeBudget.Models;
using HomeBudget.Services;

namespace HomeBudget
{
    public partial class KategoriaWindow : Window
    {
        private readonly IBudgetApi _api = BudgetApiProvider.Current;
        private readonly Gospodarstwo _gospodarstwo;
        private readonly KategoriaBudzetu? _edytowanaKategoria;

        private string _wybranaIkona;
        private string _wybranyKolor;
        private bool _ikonaWybranaRecznie;

        public KategoriaBudzetu? ZapisanaKategoria { get; private set; }
        public bool CzyUsunieto { get; private set; }

        public KategoriaWindow(Gospodarstwo gospodarstwo, KategoriaBudzetu? edytowanaKategoria = null)
        {
            InitializeComponent();
            _gospodarstwo = gospodarstwo;
            _edytowanaKategoria = edytowanaKategoria;

            if (edytowanaKategoria != null)
            {
                Title = "Edycja wyglądu i ustawień kategorii";
                HeaderTitleText.Text = "Edytuj kategorię";
                SaveButton.Content = "Zapisz zmiany";
                DeleteButton.Visibility = Visibility.Visible;

                _wybranaIkona = edytowanaKategoria.Icon;
                _wybranyKolor = edytowanaKategoria.HeaderColor;
                _ikonaWybranaRecznie = true;

                ExpenseTypeRadio.IsChecked = edytowanaKategoria.Type == TypTransakcji.Wydatek;
                IncomeTypeRadio.IsChecked = edytowanaKategoria.Type == TypTransakcji.Przychod;
                UpdateLimitSectionVisibility();

                NameBox.Text = edytowanaKategoria.Name;
                LimitBox.Text = edytowanaKategoria.MonthlyLimit > 0
                    ? edytowanaKategoria.MonthlyLimit.ToString("0.##")
                    : "0";
                VisibleInSummaryCheckBox.IsChecked = edytowanaKategoria.IsVisibleInSummary;
                SeparateCardCheckBox.IsChecked = edytowanaKategoria.ShowAsSeparateCard;
            }
            else
            {
                _wybranaIkona = "🏷️";
                _wybranyKolor = IkonyKategorii.DostepneKolory[gospodarstwo.Kategorie.Count % IkonyKategorii.DostepneKolory.Count];
                ExpenseTypeRadio.IsChecked = true;
                IncomeTypeRadio.IsChecked = false;
                UpdateLimitSectionVisibility();
                LimitBox.Text = "0";
                VisibleInSummaryCheckBox.IsChecked = true;
                SeparateCardCheckBox.IsChecked = true;
            }

            BuildIconButtons();
            BuildColorButtons();
            UpdatePreview();

            Loaded += (s, e) =>
            {
                AdjustWindowWidthToLimit();
                NameBox.Focus();
                NameBox.SelectAll();
            };
        }

        private void LimitBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            AdjustWindowWidthToLimit();
        }

        private void AdjustWindowWidthToLimit()
        {
            if (LimitBox == null || !IsLoaded) return;

            var dpi = VisualTreeHelper.GetDpi(this);
            var formatted = new FormattedText(
                LimitBox.Text ?? string.Empty,
                CultureInfo.CurrentCulture,
                FlowDirection.LeftToRight,
                new Typeface(LimitBox.FontFamily, LimitBox.FontStyle, LimitBox.FontWeight, LimitBox.FontStretch),
                LimitBox.FontSize,
                Brushes.Black,
                dpi.PixelsPerDip);

            double desiredWindowWidth = Math.Max(MinWidth, formatted.Width + 96.0);
            var workArea = SystemParameters.WorkArea;
            desiredWindowWidth = Math.Min(desiredWindowWidth, Math.Max(MinWidth, workArea.Width - 40.0));

            if (Math.Abs(Width - desiredWindowWidth) > 2.0)
            {
                double delta = desiredWindowWidth - Width;
                Width = desiredWindowWidth;
                Left = Math.Clamp(Left - (delta / 2.0), workArea.Left + 12.0, Math.Max(workArea.Left + 12.0, workArea.Right - Width - 12.0));
            }
        }

        private void BuildIconButtons()
        {
            IconsWrapPanel.Children.Clear();
            foreach (string icon in IkonyKategorii.DostepneIkony)
            {
                bool isSelected = icon == _wybranaIkona;
                var btn = new Button
                {
                    Content = icon,
                    Width = 36,
                    Height = 34,
                    FontSize = 17,
                    Margin = new Thickness(0, 0, 5, 6),
                    Cursor = Cursors.Hand,
                    Background = isSelected
                        ? new SolidColorBrush((Color)ColorConverter.ConvertFromString("#DBEAFE"))
                        : Brushes.White,
                    BorderBrush = isSelected
                        ? new SolidColorBrush((Color)ColorConverter.ConvertFromString("#1E293B"))
                        : new SolidColorBrush((Color)ColorConverter.ConvertFromString("#CBD5E1")),
                    BorderThickness = new Thickness(isSelected ? 1.8 : 1)
                };

                btn.Click += (s, e) =>
                {
                    _wybranaIkona = icon;
                    _ikonaWybranaRecznie = true;
                    BuildIconButtons();
                    UpdatePreview();
                };

                IconsWrapPanel.Children.Add(btn);
            }
        }

        private void BuildColorButtons()
        {
            ColorsWrapPanel.Children.Clear();
            bool isCustomColorSelected = !IkonyKategorii.DostepneKolory.Any(
                c => string.Equals(c, _wybranyKolor, StringComparison.OrdinalIgnoreCase));

            foreach (string hex in IkonyKategorii.DostepneKolory)
            {
                bool isSelected = string.Equals(hex, _wybranyKolor, StringComparison.OrdinalIgnoreCase);
                var swatch = new Border
                {
                    Width = 28,
                    Height = 28,
                    CornerRadius = new CornerRadius(14),
                    Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString(hex)),
                    BorderBrush = isSelected
                        ? new SolidColorBrush((Color)ColorConverter.ConvertFromString("#0F172A"))
                        : new SolidColorBrush((Color)ColorConverter.ConvertFromString("#94A3B8")),
                    BorderThickness = new Thickness(isSelected ? 2.4 : 1),
                    Margin = new Thickness(0, 0, 8, 4),
                    Cursor = Cursors.Hand
                };

                swatch.MouseLeftButtonDown += (s, e) =>
                {
                    _wybranyKolor = hex;
                    BuildColorButtons();
                    UpdatePreview();
                };

                ColorsWrapPanel.Children.Add(swatch);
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
                Width = 28,
                Height = 28,
                CornerRadius = new CornerRadius(14),
                Background = customBg,
                BorderBrush = isCustomColorSelected
                    ? new SolidColorBrush((Color)ColorConverter.ConvertFromString("#0F172A"))
                    : new SolidColorBrush((Color)ColorConverter.ConvertFromString("#64748B")),
                BorderThickness = new Thickness(isCustomColorSelected ? 2.4 : 1.4),
                Margin = new Thickness(0, 0, 8, 4),
                Cursor = Cursors.Hand,
                ToolTip = "Wybierz własny kolor z Color Pickera",
                Child = new System.Windows.Shapes.Path
                {
                    Data = Geometry.Parse("M 5,0 L 5,10 M 0,5 L 10,5"),
                    Width = 10,
                    Height = 10,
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

            ColorsWrapPanel.Children.Add(customSwatch);
        }

        private void CategoryTypeRadio_Changed(object sender, RoutedEventArgs e)
        {
            UpdateLimitSectionVisibility();
        }

        private void UpdateLimitSectionVisibility()
        {
            if (LimitSection == null) return;
            LimitSection.Visibility = IncomeTypeRadio.IsChecked == true ? Visibility.Collapsed : Visibility.Visible;
        }

        private void NameBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (ErrorBanner != null) ErrorBanner.Visibility = Visibility.Collapsed;

            if (!_ikonaWybranaRecznie && _edytowanaKategoria == null)
            {
                string autoIcon = IkonyKategorii.DomyslnaIkonaDlaNazwy(NameBox.Text);
                if (autoIcon != _wybranaIkona)
                {
                    _wybranaIkona = autoIcon;
                    BuildIconButtons();
                }
            }

            UpdatePreview();
        }

        private void UpdatePreview()
        {
            if (PreviewTile == null || PreviewIconText == null || PreviewNameText == null) return;

            try
            {
                PreviewTile.Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString(_wybranyKolor));
            }
            catch
            {
                PreviewTile.Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#D8CEF0"));
            }

            PreviewIconText.Text = _wybranaIkona;
            string name = NameBox?.Text?.Trim() ?? string.Empty;
            PreviewNameText.Text = string.IsNullOrEmpty(name) ? "Podgląd" : name;
        }

        private void ShowError(string message)
        {
            ErrorText.Text = message;
            ErrorBanner.Visibility = Visibility.Visible;
        }

        private void Zapisz_Click(object sender, RoutedEventArgs e)
        {
            ErrorBanner.Visibility = Visibility.Collapsed;

            string name = NameBox.Text.Trim();
            if (string.IsNullOrEmpty(name))
            {
                ShowError("Wpisz nazwę kategorii.");
                NameBox.Focus();
                return;
            }

            bool duplicate = _gospodarstwo.Kategorie.Any(c =>
                c != _edytowanaKategoria &&
                string.Equals(c.Name.Trim(), name, StringComparison.OrdinalIgnoreCase));

            if (duplicate)
            {
                ShowError($"Kategoria „{name}” już istnieje w tym gospodarstwie.");
                return;
            }

            TypTransakcji selectedType = IncomeTypeRadio.IsChecked == true
                ? TypTransakcji.Przychod
                : TypTransakcji.Wydatek;

            decimal limit = 0;
            if (selectedType == TypTransakcji.Wydatek)
            {
                string rawLimit = LimitBox.Text.Trim().Replace(" ", "");
                if (!string.IsNullOrEmpty(rawLimit))
                {
                    if (!decimal.TryParse(rawLimit.Replace(',', '.'), NumberStyles.Any, CultureInfo.InvariantCulture, out limit) || limit < 0)
                    {
                        ShowError("Wprowadź poprawną kwotę limitu (0 lub wartość dodatnią).");
                        LimitBox.Focus();
                        return;
                    }
                }
            }

            ZapisanaKategoria = _api.SaveCategory(
                _gospodarstwo,
                _edytowanaKategoria,
                name,
                _wybranaIkona,
                _wybranyKolor,
                limit,
                VisibleInSummaryCheckBox.IsChecked == true,
                SeparateCardCheckBox.IsChecked == true,
                selectedType);

            DialogResult = true;
            Close();
        }

        private void Usun_Click(object sender, RoutedEventArgs e)
        {
            if (_edytowanaKategoria == null) return;

            if (_gospodarstwo.Kategorie.Count <= 1)
            {
                ShowError("Nie można usunąć ostatniej kategorii w gospodarstwie.");
                return;
            }

            int usedCount = _gospodarstwo.Transakcje.Count(t => t.CategoryId == _edytowanaKategoria.Id);
            string warning = usedCount > 0
                ? $"Kategoria „{_edytowanaKategoria.Name}” ma {usedCount} powiązanych transakcji (zachowają one nazwę kategorii). Czy na pewno usunąć tę kategorię?"
                : $"Czy na pewno chcesz usunąć kategorię „{_edytowanaKategoria.Name}”?";

            if (MessageBox.Show(this, warning, "Usuwanie kategorii", MessageBoxButton.YesNo, MessageBoxImage.Warning) != MessageBoxResult.Yes)
                return;

            _api.DeleteCategory(_gospodarstwo, _edytowanaKategoria);
            CzyUsunieto = true;
            DialogResult = true;
            Close();
        }
    }
}
