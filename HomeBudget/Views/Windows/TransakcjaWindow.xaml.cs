using System;
using System.Collections.Generic;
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
    public partial class TransakcjaWindow : Window
    {
        private readonly IBudgetApi _api = BudgetApiProvider.Current;
        private readonly Gospodarstwo _gospodarstwo;
        private readonly Transakcja? _edytowanaTransakcja;
        private readonly DateTime? _occurrenceDate;
        private readonly TypTransakcji _typTransakcji;
        private KategoriaBudzetu? _wybranaKategoria;

        private readonly List<OpcjaCyklicznosci> _recurrenceOptions = new()
        {
            new OpcjaCyklicznosci { Value = CzestotliwoscCyklicznosci.Codziennie, Label = "Codziennie" },
            new OpcjaCyklicznosci { Value = CzestotliwoscCyklicznosci.CoTydzien, Label = "Co tydzień" },
            new OpcjaCyklicznosci { Value = CzestotliwoscCyklicznosci.CoDwaTygodnie, Label = "Co 2 tygodnie" },
            new OpcjaCyklicznosci { Value = CzestotliwoscCyklicznosci.CoMiesiac, Label = "Co miesiąc" },
            new OpcjaCyklicznosci { Value = CzestotliwoscCyklicznosci.CoKwartal, Label = "Co kwartał (co 3 mies.)" },
            new OpcjaCyklicznosci { Value = CzestotliwoscCyklicznosci.CoRok, Label = "Co roku" }
        };

        private readonly List<OpcjaFiltruProfilu> _profileOptions = new();

        public Transakcja? ZapisanaTransakcja { get; private set; }
        public string? KomunikatPoZapisie { get; private set; }

        public TransakcjaWindow(
            Gospodarstwo gospodarstwo,
            Transakcja? edytowanaTransakcja = null,
            DateTime? occurrenceDate = null,
            TypTransakcji? domyslnyTyp = null)
        {
            InitializeComponent();
            _gospodarstwo = gospodarstwo;
            _edytowanaTransakcja = edytowanaTransakcja;
            _occurrenceDate = occurrenceDate?.Date;

            RecurrenceComboBox.ItemsSource = _recurrenceOptions;

            _profileOptions.Add(new OpcjaFiltruProfilu
            {
                ProfileId = null,
                Label = "👥 Wspólne (całe gospodarstwo)"
            });
            foreach (var p in gospodarstwo.Profile)
            {
                _profileOptions.Add(new OpcjaFiltruProfilu
                {
                    ProfileId = p.Id,
                    Label = p.DisplayBadge
                });
            }
            ProfileComboBox.ItemsSource = _profileOptions;

            if (edytowanaTransakcja != null)
            {
                _typTransakcji = edytowanaTransakcja.Type;
                bool isIncome = _typTransakcji == TypTransakcji.Przychod;

                Title = isIncome ? "Edycja przychodu" : "Edycja wydatku";
                HeaderTitleText.Text = isIncome
                    ? (edytowanaTransakcja.IsRecurring ? "💰 Edytuj przychód cykliczny" : "💰 Edytuj przychód")
                    : (edytowanaTransakcja.IsRecurring ? "💸 Edytuj wydatek cykliczny" : "💸 Edytuj wydatek");
                HeaderSubtitleText.Text = isIncome
                    ? "Zmień kwotę, kategorię, osobę lub szczegóły przychodu"
                    : "Zmień kwotę, kategorię, osobę lub szczegóły wydatku";
                SaveButton.Content = "Zapisz zmiany";
                RecurringCheckBox.Content = isIncome
                    ? "Przychód cykliczny (powtarzaj automatycznie)"
                    : "Wydatek cykliczny (powtarzaj automatycznie)";

                var dostepneKategorie = _api.GetCategoriesByType(_gospodarstwo, _typTransakcji);
                _wybranaKategoria = dostepneKategorie.FirstOrDefault(k => k.Id == edytowanaTransakcja.CategoryId)
                                    ?? dostepneKategorie.FirstOrDefault();

                TitleBox.Text = edytowanaTransakcja.Title;
                AmountBox.Text = edytowanaTransakcja.Amount.ToString("0.##");

                DateTime displayDate = _occurrenceDate ?? edytowanaTransakcja.Date.Date;
                TxDatePicker.SelectedDate = displayDate;

                RecurringCheckBox.IsChecked = edytowanaTransakcja.IsRecurring;
                RecurrencePanel.Visibility = edytowanaTransakcja.IsRecurring ? Visibility.Visible : Visibility.Collapsed;
                RecurrenceComboBox.SelectedItem = _recurrenceOptions.FirstOrDefault(o => o.Value == edytowanaTransakcja.RecurrenceInterval)
                                                  ?? _recurrenceOptions.First(o => o.Value == CzestotliwoscCyklicznosci.CoMiesiac);

                ProfileComboBox.SelectedItem = _profileOptions.FirstOrDefault(o => o.ProfileId == edytowanaTransakcja.ProfileId)
                                               ?? _profileOptions[0];

                if (edytowanaTransakcja.IsRecurring)
                {
                    RecurringEditScopePanel.Visibility = Visibility.Visible;
                    ScopeSingleRadio.Content = $"Tylko ta jedna transakcja w wybranym miesiącu ({displayDate:dd.MM.yyyy})";
                    ScopeForwardRadio.Content = $"Od {displayDate:dd.MM.yyyy} do przodu (przeszłe miesiące bez zmian)";
                    ScopeSingleRadio.IsChecked = true;
                    UpdateScopeControlsVisibility();
                }
            }
            else
            {
                _typTransakcji = domyslnyTyp ?? TypTransakcji.Wydatek;
                bool isIncome = _typTransakcji == TypTransakcji.Przychod;

                Title = isIncome ? "Dodaj przychód" : "Dodaj wydatek";
                HeaderTitleText.Text = isIncome ? "💰 Dodaj przychód" : "💸 Dodaj wydatek";
                HeaderSubtitleText.Text = isIncome
                    ? "Uzupełnij dane nowego przychodu (jednorazowego lub cyklicznego)"
                    : "Uzupełnij dane nowego wydatku (jednorazowego lub cyklicznego)";
                SaveButton.Content = isIncome ? "Dodaj przychód" : "Dodaj wydatek";
                RecurringCheckBox.Content = isIncome
                    ? "Przychód cykliczny (powtarzaj automatycznie)"
                    : "Wydatek cykliczny (powtarzaj automatycznie)";

                var dostepneKategorie = _api.GetCategoriesByType(_gospodarstwo, _typTransakcji);
                _wybranaKategoria = dostepneKategorie.FirstOrDefault();

                TxDatePicker.SelectedDate = DateTime.Today;
                RecurrenceComboBox.SelectedItem = _recurrenceOptions.First(o => o.Value == CzestotliwoscCyklicznosci.CoMiesiac);
                ProfileComboBox.SelectedItem = _profileOptions[0];
            }

            BuildCategoryTiles();

            Loaded += (s, e) =>
            {
                AdjustWindowWidthToAmount();
                TitleBox.Focus();
                TitleBox.SelectAll();
            };
        }

        private void AmountBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            AdjustWindowWidthToAmount();
        }

        private void AdjustWindowWidthToAmount()
        {
            if (AmountBox == null || !IsLoaded) return;

            var dpi = VisualTreeHelper.GetDpi(this);
            var formatted = new FormattedText(
                AmountBox.Text ?? string.Empty,
                CultureInfo.CurrentCulture,
                FlowDirection.LeftToRight,
                new Typeface(AmountBox.FontFamily, AmountBox.FontStyle, AmountBox.FontWeight, AmountBox.FontStretch),
                AmountBox.FontSize,
                Brushes.Black,
                dpi.PixelsPerDip);

            // AmountBox zajmuje połowę szerokości formularza (Grid 2 kolumny + odstęp 14 + marginesy 48)
            double neededBoxWidth = formatted.Width + 32.0;
            double desiredWindowWidth = Math.Max(MinWidth, (neededBoxWidth * 2.0) + 74.0);
            var workArea = SystemParameters.WorkArea;
            desiredWindowWidth = Math.Min(desiredWindowWidth, Math.Max(MinWidth, workArea.Width - 40.0));

            if (Math.Abs(Width - desiredWindowWidth) > 2.0)
            {
                double delta = desiredWindowWidth - Width;
                Width = desiredWindowWidth;
                Left = Math.Clamp(Left - (delta / 2.0), workArea.Left + 12.0, Math.Max(workArea.Left + 12.0, workArea.Right - Width - 12.0));
            }
        }

        private void ScopeRadio_Changed(object sender, RoutedEventArgs e)
        {
            UpdateScopeControlsVisibility();
        }

        private void UpdateScopeControlsVisibility()
        {
            if (RecurrenceControlsSection == null || _edytowanaTransakcja == null || !_edytowanaTransakcja.IsRecurring)
                return;

            bool singleOnly = ScopeSingleRadio.IsChecked == true;
            RecurrenceControlsSection.Visibility = singleOnly ? Visibility.Collapsed : Visibility.Visible;
            DateFieldLabel.Text = singleOnly ? "Data tej transakcji:" : "Data obowiązywania od:";
        }

        private void BuildCategoryTiles()
        {
            CategoriesWrapPanel.Children.Clear();
            var matchingCategories = _api.GetCategoriesByType(_gospodarstwo, _typTransakcji);

            Brush surfaceBrush = TryFindResource("SurfaceBrush") as Brush ?? Brushes.White;
            Brush selectedBgBrush = TryFindResource("TabSelectedBrush") as Brush ?? new SolidColorBrush((Color)ColorConverter.ConvertFromString("#EFF6FF"));
            Brush selectedBorderBrush = TryFindResource("AccentBrush") as Brush ?? new SolidColorBrush((Color)ColorConverter.ConvertFromString("#1E293B"));
            Brush normalBorderBrush = TryFindResource("BorderBrush") as Brush ?? new SolidColorBrush((Color)ColorConverter.ConvertFromString("#CBD5E1"));
            Brush textBrush = TryFindResource("TextPrimaryBrush") as Brush ?? new SolidColorBrush((Color)ColorConverter.ConvertFromString("#1E293B"));
            Brush mutedBrush = TryFindResource("TextMutedBrush") as Brush ?? new SolidColorBrush((Color)ColorConverter.ConvertFromString("#64748B"));

            if (matchingCategories.Count == 0)
            {
                CategoriesWrapPanel.Children.Add(new TextBlock
                {
                    Text = _typTransakcji == TypTransakcji.Przychod
                        ? "Brak kategorii przychodów — utwórz ją najpierw w zakładce Kategorie."
                        : "Brak kategorii wydatków — utwórz ją najpierw w zakładce Kategorie.",
                    FontSize = 12,
                    Foreground = mutedBrush,
                    Margin = new Thickness(4, 6, 4, 10)
                });
                return;
            }

            foreach (var kat in matchingCategories)
            {
                bool isSelected = _wybranaKategoria != null && kat.Id == _wybranaKategoria.Id;

                var tile = new Border
                {
                    Background = isSelected ? selectedBgBrush : surfaceBrush,
                    BorderBrush = isSelected ? selectedBorderBrush : normalBorderBrush,
                    BorderThickness = new Thickness(isSelected ? 1.8 : 1),
                    CornerRadius = new CornerRadius(6),
                    Padding = new Thickness(10, 6, 10, 6),
                    Margin = new Thickness(0, 0, 6, 6),
                    Cursor = Cursors.Hand
                };

                var sp = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
                sp.Children.Add(new TextBlock
                {
                    Text = kat.Icon,
                    FontSize = 15,
                    VerticalAlignment = VerticalAlignment.Center,
                    Margin = new Thickness(0, 0, 6, 0)
                });
                sp.Children.Add(new TextBlock
                {
                    Text = kat.Name,
                    FontSize = 12.5,
                    FontWeight = isSelected ? FontWeights.Bold : FontWeights.Normal,
                    Foreground = textBrush,
                    VerticalAlignment = VerticalAlignment.Center
                });

                tile.Child = sp;
                tile.MouseLeftButtonDown += (s, e) =>
                {
                    _wybranaKategoria = kat;
                    HideError();
                    BuildCategoryTiles();
                };

                CategoriesWrapPanel.Children.Add(tile);
            }
        }

        private void RecurringCheckBox_Changed(object sender, RoutedEventArgs e)
        {
            if (RecurrencePanel == null) return;
            RecurrencePanel.Visibility = RecurringCheckBox.IsChecked == true ? Visibility.Visible : Visibility.Collapsed;
        }

        private void ShowError(string message)
        {
            ErrorText.Text = message;
            ErrorBanner.Visibility = Visibility.Visible;
        }

        private void HideError()
        {
            if (ErrorBanner != null)
                ErrorBanner.Visibility = Visibility.Collapsed;
        }

        private void Zapisz_Click(object sender, RoutedEventArgs e)
        {
            HideError();

            if (_wybranaKategoria == null)
            {
                ShowError("Wybierz kategorię klikając jeden z kafelków powyżej.");
                return;
            }

            string title = TitleBox.Text.Trim();
            if (string.IsNullOrWhiteSpace(title))
            {
                ShowError("Pole „Opis / tytuł” nie może być puste.");
                TitleBox.Focus();
                return;
            }

            string rawAmount = AmountBox.Text.Trim().Replace(" ", "");
            if (string.IsNullOrWhiteSpace(rawAmount) ||
                !decimal.TryParse(rawAmount.Replace(',', '.'), NumberStyles.Any, CultureInfo.InvariantCulture, out decimal amount) ||
                amount <= 0)
            {
                ShowError("Wprowadź poprawną kwotę większą od zera (np. 125,50).");
                AmountBox.Focus();
                return;
            }

            DateTime selectedDate = (TxDatePicker.SelectedDate ?? DateTime.Today).Date;
            TypTransakcji typ = _typTransakcji;
            bool isRecurring = RecurringCheckBox.IsChecked == true;
            var interval = (RecurrenceComboBox.SelectedItem as OpcjaCyklicznosci)?.Value ?? CzestotliwoscCyklicznosci.CoMiesiac;

            var selectedProfileOpt = ProfileComboBox.SelectedItem as OpcjaFiltruProfilu;
            Guid? profileId = selectedProfileOpt?.ProfileId;
            string profileName = string.Empty;
            if (profileId.HasValue)
            {
                var foundProfile = _gospodarstwo.Profile.FirstOrDefault(p => p.Id == profileId.Value);
                profileName = foundProfile?.Nazwa ?? string.Empty;
            }

            var draft = new TransactionDraft
            {
                CategoryId = _wybranaKategoria.Id,
                CategoryName = _wybranaKategoria.Name,
                ProfileId = profileId,
                ProfileName = profileName,
                Title = title,
                Amount = amount,
                Date = selectedDate,
                Type = typ,
                IsRecurring = isRecurring,
                RecurrenceInterval = interval
            };

            if (_edytowanaTransakcja != null)
            {
                var scope = ScopeSingleRadio.IsChecked == true
                    ? RecurringEditScope.SingleOccurrence
                    : RecurringEditScope.FromOccurrenceForward;

                var (saved, msg) = _api.UpdateTransaction(_gospodarstwo, _edytowanaTransakcja, draft, _occurrenceDate, scope);
                ZapisanaTransakcja = saved;
                KomunikatPoZapisie = msg;
            }
            else
            {
                ZapisanaTransakcja = _api.AddTransaction(_gospodarstwo, draft);
                string typNazwa = typ == TypTransakcji.Przychod ? "przychód" : "wydatek";
                KomunikatPoZapisie = $"Dodano {typNazwa}: „{title}” ({amount:N2} zł).";
            }

            DialogResult = true;
            Close();
        }
    }
}
