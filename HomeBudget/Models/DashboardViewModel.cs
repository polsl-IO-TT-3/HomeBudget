using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Input;
using HomeBudget.Services;
using Microsoft.Win32;

namespace HomeBudget.Models
{
    public class RelayCommand : ICommand
    {
        private readonly Action<object?> _execute;
        private readonly Func<object?, bool>? _canExecute;

        public RelayCommand(Action<object?> execute, Func<object?, bool>? canExecute = null)
        {
            _execute = execute;
            _canExecute = canExecute;
        }

        public bool CanExecute(object? parameter) => _canExecute?.Invoke(parameter) ?? true;
        public void Execute(object? parameter) => _execute(parameter);
        public event EventHandler? CanExecuteChanged
        {
            add => CommandManager.RequerySuggested += value;
            remove => CommandManager.RequerySuggested -= value;
        }
    }

    public sealed class MonthOption
    {
        public int Number { get; init; }
        public string Name { get; init; } = string.Empty;
    }

    public class DashboardViewModel : INotifyPropertyChanged
    {
        private static readonly CultureInfo PlCulture = new("pl-PL");

        private readonly IBudgetApi _api;
        private readonly Action _navigateLogout;
        private readonly HashSet<string> _dismissedReminders = new();
        private DateTime _selectedMonth;

        public IBudgetApi Api => _api;
        public Gospodarstwo LoggedInWorkspace { get; }
        public ObservableCollection<ProfilDomownika> Members => LoggedInWorkspace.Profile;

        public ObservableCollection<KategoriaBudzetu> Categories { get; } = new();
        public ObservableCollection<WidokTransakcji> MonthlyTransactions { get; } = new();
        public ObservableCollection<WidokTransakcji> RecentTransactions { get; } = new();
        public ObservableCollection<WidokTransakcji> RecurringExpenses { get; } = new();
        public ObservableCollection<PodsumowanieKategorii> CategorySummaries { get; } = new();
        public ObservableCollection<PodsumowanieKategorii> IncomeCategorySummaries { get; } = new();
        public ObservableCollection<KafelekKategorii> CategoryCards { get; } = new();
        public ObservableCollection<KafelekKategoriiWidok> CategoryTiles { get; } = new();
        public ObservableCollection<PrzypomnienieItem> Reminders { get; } = new();
        public ObservableCollection<int> ChartAvailableYears { get; } = new();
        public IReadOnlyList<MonthOption> ChartMonthOptions { get; } = new List<MonthOption>
        {
            new() { Number = 1, Name = "Styczeń" },
            new() { Number = 2, Name = "Luty" },
            new() { Number = 3, Name = "Marzec" },
            new() { Number = 4, Name = "Kwiecień" },
            new() { Number = 5, Name = "Maj" },
            new() { Number = 6, Name = "Czerwiec" },
            new() { Number = 7, Name = "Lipiec" },
            new() { Number = 8, Name = "Sierpień" },
            new() { Number = 9, Name = "Wrzesień" },
            new() { Number = 10, Name = "Październik" },
            new() { Number = 11, Name = "Listopad" },
            new() { Number = 12, Name = "Grudzień" }
        };

        public ICommand PreviousMonthCommand { get; }
        public ICommand NextMonthCommand { get; }
        public ICommand PreviousChartPeriodCommand { get; }
        public ICommand NextChartPeriodCommand { get; }
        public ICommand SelectYearlyChartCommand { get; }
        public ICommand SelectMonthlyChartCommand { get; }
        public ICommand ExportBackupCommand { get; }
        public ICommand ImportBackupCommand { get; }
        public ICommand LogoutCommand { get; }
        public ICommand DeleteTransactionCommand { get; }
        public ICommand DismissReminderCommand { get; }
        public ICommand MarkReminderPaidCommand { get; }
        public ICommand SaveSelectedCategoryLimitCommand { get; }
        public ICommand ClearSelectedCategoryLimitCommand { get; }
        public ICommand ChangeDatabasePathCommand { get; }
        public ICommand ResetDatabasePathCommand { get; }
        public ICommand OpenDatabaseFolderCommand { get; }
        public ICommand ResetDismissedRemindersCommand { get; }
        public ICommand ResetAlertColorsCommand { get; }
        public ICommand ToggleThemeCommand { get; }
        public ICommand SelectLightThemeCommand { get; }
        public ICommand SelectDarkThemeCommand { get; }

        public bool IsLightThemeMode => ThemeManager.CurrentMode == TrybMotywu.Jasny;
        public bool IsDarkThemeMode => ThemeManager.CurrentMode == TrybMotywu.Ciemny;
        public string QuickThemeButtonLabel => ThemeManager.GetQuickToggleLabel();

        public event EventHandler? SettingsReloaded;
        public event EventHandler? AmountsChanged;

        public string LongestAmountDisplayText { get; private set; } = "0,00 zł";

        // Ustawienia bazy danych i powiadomień (delegowane do IBudgetApi)
        public string DatabasePath => _api.DatabasePath;
        public string CurrentHouseholdFilePath => _api.GetHouseholdFilePath(LoggedInWorkspace);

        public int BudgetWarningThresholdPercent
        {
            get => LoggedInWorkspace.Ustawienia.ProgOstrzezeniaBudzetuProcent;
            set
            {
                int clamped = Math.Clamp(value, 10, 100);
                if (LoggedInWorkspace.Ustawienia.ProgOstrzezeniaBudzetuProcent == clamped) return;
                _api.UpdateNotificationSettings(LoggedInWorkspace, u => u.ProgOstrzezeniaBudzetuProcent = clamped);
                OnPropertyChanged();
                UpdateReminders();
                StatusMessage = $"Ustawiono próg ostrzeżenia budżetu ogólnego na {clamped}%.";
            }
        }

        public int CategoryWarningThresholdPercent
        {
            get => LoggedInWorkspace.Ustawienia.ProgOstrzezeniaKategoriiProcent;
            set
            {
                int clamped = Math.Clamp(value, 10, 100);
                if (LoggedInWorkspace.Ustawienia.ProgOstrzezeniaKategoriiProcent == clamped) return;
                _api.UpdateNotificationSettings(LoggedInWorkspace, u => u.ProgOstrzezeniaKategoriiProcent = clamped);
                OnPropertyChanged();
                UpdateReminders();
                StatusMessage = $"Ustawiono próg ostrzeżenia limitów kategorii na {clamped}%.";
            }
        }

        public int ReminderDaysAhead
        {
            get => LoggedInWorkspace.Ustawienia.DniPrzedTerminem;
            set
            {
                int clamped = Math.Clamp(value, 0, 30);
                if (LoggedInWorkspace.Ustawienia.DniPrzedTerminem == clamped) return;
                _api.UpdateNotificationSettings(LoggedInWorkspace, u => u.DniPrzedTerminem = clamped);
                OnPropertyChanged();
                UpdateReminders();
                StatusMessage = $"Przypomnienia o opłatach cyklicznych będą pojawiać się {clamped} dni przed terminem.";
            }
        }

        public bool IsEveryStartupMode
        {
            get => LoggedInWorkspace.Ustawienia.Tryb == TrybPowiadomien.PrzyKazdymUruchomieniu;
            set
            {
                if (!value) return;
                _api.UpdateNotificationSettings(LoggedInWorkspace, u => u.Tryb = TrybPowiadomien.PrzyKazdymUruchomieniu);
                OnPropertyChanged();
                OnPropertyChanged(nameof(IsOncePerDueDateMode));
                UpdateReminders();
                StatusMessage = "Tryb powiadomień: przy każdym uruchomieniu programu.";
            }
        }

        public bool IsOncePerDueDateMode
        {
            get => LoggedInWorkspace.Ustawienia.Tryb == TrybPowiadomien.RazDlaTerminu;
            set
            {
                if (!value) return;
                _api.UpdateNotificationSettings(LoggedInWorkspace, u => u.Tryb = TrybPowiadomien.RazDlaTerminu);
                OnPropertyChanged();
                OnPropertyChanged(nameof(IsEveryStartupMode));
                UpdateReminders();
                StatusMessage = "Tryb powiadomień: raz dla danego terminu (zamknięcie ✕ zapamiętuje decyzję).";
            }
        }

        public string CriticalAccentHex
        {
            get => LoggedInWorkspace.Ustawienia.KolorAlertuKrytycznego;
            set
            {
                if (string.IsNullOrWhiteSpace(value)) return;
                _api.UpdateNotificationSettings(LoggedInWorkspace, u => u.KolorAlertuKrytycznego = value);
                OnPropertyChanged();
                OnPropertyChanged(nameof(CriticalBgHex));
                OnPropertyChanged(nameof(CriticalTextHex));
                UpdateReminders();
            }
        }

        public string CriticalBgHex => _api.GetAlertPalette(CriticalAccentHex, isCritical: true).BackgroundHex;
        public string CriticalTextHex => _api.GetAlertPalette(CriticalAccentHex, isCritical: true).TextHex;

        public string WarningAccentHex
        {
            get => LoggedInWorkspace.Ustawienia.KolorOstrzezenia;
            set
            {
                if (string.IsNullOrWhiteSpace(value)) return;
                _api.UpdateNotificationSettings(LoggedInWorkspace, u => u.KolorOstrzezenia = value);
                OnPropertyChanged();
                OnPropertyChanged(nameof(WarningBgHex));
                OnPropertyChanged(nameof(WarningTextHex));
                UpdateReminders();
            }
        }

        public string WarningBgHex => _api.GetAlertPalette(WarningAccentHex, isCritical: false).BackgroundHex;
        public string WarningTextHex => _api.GetAlertPalette(WarningAccentHex, isCritical: false).TextHex;

        private string _statusMessage = "Gotowy";
        public string StatusMessage
        {
            get => _statusMessage;
            set { _statusMessage = value; OnPropertyChanged(); }
        }

        // Nagłówek miesiąca i KPI
        public string SelectedMonthTitle => _selectedMonth.ToString("MMMM yyyy", PlCulture);
        public string PeriodRangeText
        {
            get
            {
                var start = new DateTime(_selectedMonth.Year, _selectedMonth.Month, 1);
                var end = start.AddMonths(1).AddDays(-1);
                return $"{start:dd.MM.yyyy} – {end:dd.MM.yyyy}";
            }
        }

        private string _totalIncomeText = "0,00 zł";
        public string TotalIncomeText { get => _totalIncomeText; set { _totalIncomeText = value; OnPropertyChanged(); } }

        private string _totalExpensesText = "0,00 zł";
        public string TotalExpensesText { get => _totalExpensesText; set { _totalExpensesText = value; OnPropertyChanged(); } }

        private string _remainingBudgetText = "0,00 zł";
        public string RemainingBudgetText { get => _remainingBudgetText; set { _remainingBudgetText = value; OnPropertyChanged(); } }

        private string _recurringTotalText = "0,00 zł";
        public string RecurringTotalText { get => _recurringTotalText; set { _recurringTotalText = value; OnPropertyChanged(); } }

        private double _spentRatio;
        public double SpentRatio { get => _spentRatio; set { _spentRatio = value; OnPropertyChanged(); } }

        // Zakładka „Wykresy” (zakres roczny / miesięczny)
        private bool _isChartYearlyMode = true;
        public bool IsChartYearlyMode
        {
            get => _isChartYearlyMode;
            set
            {
                if (_isChartYearlyMode == value) return;
                _isChartYearlyMode = value;
                OnPropertyChanged();
                OnPropertyChanged(nameof(IsChartMonthlyMode));
                RefreshChartData();
            }
        }

        public bool IsChartMonthlyMode
        {
            get => !_isChartYearlyMode;
            set => IsChartYearlyMode = !value;
        }

        private int _chartSelectedYear;
        public int ChartSelectedYear
        {
            get => _chartSelectedYear;
            set
            {
                int clamped = Math.Clamp(value, 2000, 2100);
                if (_chartSelectedYear == clamped) return;
                _chartSelectedYear = clamped;
                EnsureChartYearInOptions(clamped);
                OnPropertyChanged();
                RefreshChartData();
            }
        }

        private int _chartSelectedMonth;
        public int ChartSelectedMonth
        {
            get => _chartSelectedMonth;
            set
            {
                int clamped = Math.Clamp(value, 1, 12);
                if (_chartSelectedMonth == clamped) return;
                _chartSelectedMonth = clamped;
                OnPropertyChanged();
                RefreshChartData();
            }
        }

        private string _chartPeriodTitle = string.Empty;
        public string ChartPeriodTitle { get => _chartPeriodTitle; private set { _chartPeriodTitle = value; OnPropertyChanged(); } }

        private string _chartPeriodSubtitle = string.Empty;
        public string ChartPeriodSubtitle { get => _chartPeriodSubtitle; private set { _chartPeriodSubtitle = value; OnPropertyChanged(); } }

        private string _chartSectionTitle = "PORÓWNANIE PRZYCHODÓW I WYDATKÓW";
        public string ChartSectionTitle { get => _chartSectionTitle; private set { _chartSectionTitle = value; OnPropertyChanged(); } }

        private string _chartTotalIncomeText = "0,00 zł";
        public string ChartTotalIncomeText { get => _chartTotalIncomeText; private set { _chartTotalIncomeText = value; OnPropertyChanged(); } }

        private string _chartTotalExpensesText = "0,00 zł";
        public string ChartTotalExpensesText { get => _chartTotalExpensesText; private set { _chartTotalExpensesText = value; OnPropertyChanged(); } }

        private string _chartBalanceText = "0,00 zł";
        public string ChartBalanceText { get => _chartBalanceText; private set { _chartBalanceText = value; OnPropertyChanged(); } }

        private string _chartBalanceBrush = "#15803D";
        public string ChartBalanceBrush { get => _chartBalanceBrush; private set { _chartBalanceBrush = value; OnPropertyChanged(); } }

        private IReadOnlyList<BarChartEntry> _chartEntries = Array.Empty<BarChartEntry>();
        public IReadOnlyList<BarChartEntry> ChartEntries { get => _chartEntries; private set { _chartEntries = value; OnPropertyChanged(); } }

        private IReadOnlyList<BarChartEntry> _chartSummaryEntries = Array.Empty<BarChartEntry>();
        public IReadOnlyList<BarChartEntry> ChartSummaryEntries { get => _chartSummaryEntries; private set { _chartSummaryEntries = value; OnPropertyChanged(); } }

        public bool HasCategoryCards => CategoryCards.Count > 0;
        public bool HasReminders => Reminders.Count > 0;

        private WidokTransakcji? _selectedTransaction;
        public WidokTransakcji? SelectedTransaction
        {
            get => _selectedTransaction;
            set
            {
                _selectedTransaction = value;
                OnPropertyChanged();
                OnPropertyChanged(nameof(HasSelectedTransaction));
                CommandManager.InvalidateRequerySuggested();
            }
        }

        public bool HasSelectedTransaction => SelectedTransaction != null;

        // Wybrana kategoria w zakładce „Kategorie” do edycji limitu bezpośrednio w zakładce
        private KategoriaBudzetu? _selectedCategoryForLimit;
        public KategoriaBudzetu? SelectedCategoryForLimit
        {
            get => _selectedCategoryForLimit;
            set
            {
                _selectedCategoryForLimit = value;
                OnPropertyChanged();
                OnPropertyChanged(nameof(HasSelectedCategoryForLimit));
                OnPropertyChanged(nameof(IsSelectedCategoryExpense));
                OnPropertyChanged(nameof(SelectedCategoryAmountLabel));
                OnPropertyChanged(nameof(SelectedCategorySpentText));
                SelectedCategoryLimitInput = value != null && value.MonthlyLimit > 0
                    ? value.MonthlyLimit.ToString("0.##")
                    : "0";
                LimitErrorMessage = string.Empty;
                UpdateCategoryTileSelectionStates();
            }
        }

        public bool HasSelectedCategoryForLimit => SelectedCategoryForLimit != null;
        public bool IsSelectedCategoryExpense => SelectedCategoryForLimit != null && SelectedCategoryForLimit.Type == TypTransakcji.Wydatek;
        public string SelectedCategoryAmountLabel => SelectedCategoryForLimit?.Type == TypTransakcji.Przychod
            ? "Przychód w tym miesiącu: "
            : "Wydano w tym miesiącu: ";

        private string _selectedCategoryLimitInput = string.Empty;
        public string SelectedCategoryLimitInput
        {
            get => _selectedCategoryLimitInput;
            set
            {
                _selectedCategoryLimitInput = value;
                OnPropertyChanged();
                if (!string.IsNullOrEmpty(LimitErrorMessage))
                    LimitErrorMessage = string.Empty;
            }
        }

        private string _limitErrorMessage = string.Empty;
        public string LimitErrorMessage
        {
            get => _limitErrorMessage;
            set
            {
                _limitErrorMessage = value;
                OnPropertyChanged();
                OnPropertyChanged(nameof(HasLimitError));
            }
        }
        public bool HasLimitError => !string.IsNullOrWhiteSpace(LimitErrorMessage);

        public string SelectedCategorySpentText
        {
            get
            {
                if (SelectedCategoryForLimit == null) return "0,00 zł";
                var expectedType = SelectedCategoryForLimit.Type;
                decimal sum = MonthlyTransactions
                    .Where(t => t.Type == expectedType && t.CategoryId == SelectedCategoryForLimit.Id)
                    .Sum(t => t.Amount);
                return $"{sum:N2} zł";
            }
        }

        public DashboardViewModel(Gospodarstwo gospodarstwo, Action navigateLogout, IBudgetApi? api = null)
        {
            _api = api ?? BudgetApiProvider.Current;
            LoggedInWorkspace = gospodarstwo;
            _navigateLogout = navigateLogout;
            _selectedMonth = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);
            _chartSelectedYear = _selectedMonth.Year;
            _chartSelectedMonth = _selectedMonth.Month;

            _api.EnsureDefaultCategories(LoggedInWorkspace);

            PreviousMonthCommand = new RelayCommand(_ => ChangeMonth(-1));
            NextMonthCommand = new RelayCommand(_ => ChangeMonth(1));
            PreviousChartPeriodCommand = new RelayCommand(_ => ChangeChartPeriod(-1));
            NextChartPeriodCommand = new RelayCommand(_ => ChangeChartPeriod(1));
            SelectYearlyChartCommand = new RelayCommand(_ => IsChartYearlyMode = true);
            SelectMonthlyChartCommand = new RelayCommand(_ => IsChartYearlyMode = false);
            ExportBackupCommand = new RelayCommand(_ => ExportJson());
            ImportBackupCommand = new RelayCommand(_ => ImportJson());
            LogoutCommand = new RelayCommand(_ => _navigateLogout());
            DeleteTransactionCommand = new RelayCommand(_ => DeleteSelectedTransaction(), _ => SelectedTransaction != null);
            SaveSelectedCategoryLimitCommand = new RelayCommand(_ => SaveSelectedCategoryLimit(), _ => SelectedCategoryForLimit != null);
            ClearSelectedCategoryLimitCommand = new RelayCommand(_ => ClearSelectedCategoryLimit(), _ => SelectedCategoryForLimit != null);
            ChangeDatabasePathCommand = new RelayCommand(_ => ChangeDatabasePath());
            ResetDatabasePathCommand = new RelayCommand(_ => ResetDatabasePath());
            OpenDatabaseFolderCommand = new RelayCommand(_ => OpenDatabaseFolder());
            ResetDismissedRemindersCommand = new RelayCommand(_ => ResetDismissedReminders());
            ResetAlertColorsCommand = new RelayCommand(_ => ResetAlertColors());
            ToggleThemeCommand = new RelayCommand(_ =>
            {
                ThemeManager.ToggleTheme();
                StatusMessage = $"Zmieniono motyw: {ThemeManager.GetQuickToggleLabel()}.";
            });
            SelectLightThemeCommand = new RelayCommand(_ =>
            {
                ThemeManager.SetMode(TrybMotywu.Jasny);
                StatusMessage = "Motyw: Jasny (tryb dzienny).";
            });
            SelectDarkThemeCommand = new RelayCommand(_ =>
            {
                ThemeManager.SetMode(TrybMotywu.Ciemny);
                StatusMessage = "Motyw: Ciemny (tryb nocny).";
            });

            ThemeManager.ThemeChanged += (_, _) => OnThemeChanged();
            DismissReminderCommand = new RelayCommand(param =>
            {
                if (param is PrzypomnienieItem item)
                {
                    _dismissedReminders.Add(item.ReminderKey);
                    _api.DismissReminder(LoggedInWorkspace, item.ReminderKey);
                    Reminders.Remove(item);
                    OnPropertyChanged(nameof(HasReminders));
                }
            });
            MarkReminderPaidCommand = new RelayCommand(param =>
            {
                if (param is PrzypomnienieItem item && item.SourceTransaction != null && !string.IsNullOrEmpty(item.OccurrenceKey))
                {
                    _api.SetOccurrencePaid(LoggedInWorkspace, item.SourceTransaction, item.OccurrenceKey, true);
                    RefreshDashboard();
                    StatusMessage = $"Oznaczono opłatę cykliczną „{item.SourceTransaction.Title}” jako opłaconą.";
                }
            });

            RefreshDashboard();
            SelectedCategoryForLimit = Categories.FirstOrDefault();
        }

        private void ChangeMonth(int delta)
        {
            _selectedMonth = _selectedMonth.AddMonths(delta);
            OnPropertyChanged(nameof(SelectedMonthTitle));
            OnPropertyChanged(nameof(PeriodRangeText));
            RefreshDashboard();
        }

        private void ChangeChartPeriod(int delta)
        {
            if (IsChartYearlyMode)
            {
                ChartSelectedYear += delta;
            }
            else
            {
                var next = new DateTime(_chartSelectedYear, _chartSelectedMonth, 1).AddMonths(delta);
                _chartSelectedYear = Math.Clamp(next.Year, 2000, 2100);
                _chartSelectedMonth = next.Month;
                EnsureChartYearInOptions(_chartSelectedYear);
                OnPropertyChanged(nameof(ChartSelectedYear));
                OnPropertyChanged(nameof(ChartSelectedMonth));
                RefreshChartData();
            }
        }

        private void EnsureChartYearInOptions(int year)
        {
            if (ChartAvailableYears.Contains(year)) return;

            int insertIdx = 0;
            while (insertIdx < ChartAvailableYears.Count && ChartAvailableYears[insertIdx] < year)
                insertIdx++;
            ChartAvailableYears.Insert(insertIdx, year);
        }

        private void SyncChartAvailableYears()
        {
            var years = _api.GetAvailableYears(LoggedInWorkspace).ToList();
            if (!years.Contains(_chartSelectedYear))
            {
                years.Add(_chartSelectedYear);
                years.Sort();
            }

            if (ChartAvailableYears.Count != years.Count || !ChartAvailableYears.SequenceEqual(years))
            {
                ChartAvailableYears.Clear();
                foreach (int y in years)
                    ChartAvailableYears.Add(y);
                OnPropertyChanged(nameof(ChartSelectedYear));
            }
        }

        public void RefreshChartData()
        {
            SyncChartAvailableYears();

            ChartComparisonSnapshot snapshot = IsChartYearlyMode
                ? _api.GetYearlyIncomeExpenseChart(LoggedInWorkspace, _chartSelectedYear)
                : _api.GetMonthlyIncomeExpenseChart(LoggedInWorkspace, new DateTime(_chartSelectedYear, _chartSelectedMonth, 1));

            ChartPeriodTitle = snapshot.PeriodTitle;
            ChartPeriodSubtitle = snapshot.PeriodSubtitle;
            ChartSectionTitle = IsChartYearlyMode
                ? $"PRZYCHODY VS. WYDATKI — MIESIĄC PO MIESIĄCU ({_chartSelectedYear})"
                : $"PRZYCHODY VS. WYDATKI — DZIEŃ PO DNIU ({snapshot.PeriodTitle.ToUpper(PlCulture)})";

            ChartTotalIncomeText = $"{snapshot.TotalIncome:N2} zł";
            ChartTotalExpensesText = $"{snapshot.TotalExpenses:N2} zł";
            ChartBalanceText = snapshot.Balance >= 0
                ? $"+{snapshot.Balance:N2} zł"
                : $"{snapshot.Balance:N2} zł";
            ChartBalanceBrush = snapshot.Balance >= 0
                ? (ThemeManager.IsDarkTheme ? "#34D399" : "#15803D")
                : (ThemeManager.IsDarkTheme ? "#F87171" : "#DC2626");

            ChartEntries = snapshot.Entries;
            ChartSummaryEntries = new List<BarChartEntry>
            {
                new BarChartEntry
                {
                    Label = snapshot.PeriodTitle,
                    TooltipTitle = $"Podsumowanie — {snapshot.PeriodTitle}",
                    Income = snapshot.TotalIncome,
                    Expenses = snapshot.TotalExpenses
                }
            };

            UpdateLongestAmountDisplayText();
        }

        private void UpdateLongestAmountDisplayText()
        {
            string longest = "0,00 zł";

            void Consider(string? candidate)
            {
                if (!string.IsNullOrEmpty(candidate) && candidate.Length > longest.Length)
                    longest = candidate;
            }

            Consider(TotalIncomeText);
            Consider(TotalExpensesText);
            Consider(RemainingBudgetText);
            Consider(RecurringTotalText);
            Consider(ChartTotalIncomeText);
            Consider(ChartTotalExpensesText);
            Consider(ChartBalanceText);

            foreach (var tx in MonthlyTransactions)
                Consider(tx.SignedAmountText);

            foreach (var s in CategorySummaries)
            {
                Consider(s.PlannedLimitText);
                Consider(s.ActualSpentText);
            }

            foreach (var s in IncomeCategorySummaries)
                Consider(s.ActualSpentText);

            foreach (var c in CategoryCards)
                Consider(c.TotalAmountText);

            LongestAmountDisplayText = longest;
            AmountsChanged?.Invoke(this, EventArgs.Empty);
        }

        private void OnRecurringPaidChanged()
        {
            UpdateReminders();
            StatusMessage = "Zaktualizowano status opłaty stałej.";
        }

        public void MoveCategoryCard(Guid sourceCategoryId, Guid targetCategoryId)
        {
            var moved = _api.ReorderCategoryCard(LoggedInWorkspace, sourceCategoryId, targetCategoryId);
            if (moved == null) return;

            RefreshDashboard();
            StatusMessage = $"Przeniesiono kafelek kategorii „{moved.Name}” na nową pozycję (kolejność w tabeli limitów pozostała bez zmian).";
        }

        public void SaveCategoryVisibilityChanges()
        {
            _api.SaveCategoriesVisibility(LoggedInWorkspace);
            RefreshDashboard();
            StatusMessage = "Zaktualizowano widoczność kategorii na Panelu podglądu.";
        }

        public void NotifyHouseholdUpdated()
        {
            OnPropertyChanged(nameof(CurrentHouseholdFilePath));
            StatusMessage = $"Zaktualizowano dane gospodarstwa „{LoggedInWorkspace.Nazwa}”.";
        }

        private void UpdateCategoryTileSelectionStates()
        {
            Guid? selectedId = SelectedCategoryForLimit?.Id;
            foreach (var tile in CategoryTiles)
            {
                tile.IsSelected = selectedId.HasValue && tile.Category.Id == selectedId.Value;
            }
        }

        private void SaveSelectedCategoryLimit()
        {
            LimitErrorMessage = string.Empty;
            if (SelectedCategoryForLimit == null) return;

            string raw = (SelectedCategoryLimitInput ?? string.Empty).Trim().Replace(" ", "");
            if (string.IsNullOrEmpty(raw) ||
                !decimal.TryParse(raw.Replace(',', '.'), NumberStyles.Any, CultureInfo.InvariantCulture, out decimal limit) ||
                limit < 0)
            {
                LimitErrorMessage = "Wprowadź poprawną kwotę limitu (0 lub wartość dodatnią, np. 1200).";
                return;
            }

            _api.SetCategoryLimit(LoggedInWorkspace, SelectedCategoryForLimit, limit);
            RefreshDashboard();
            StatusMessage = limit > 0
                ? $"Zapisano limit {limit:N2} zł dla kategorii {SelectedCategoryForLimit.DisplayName}."
                : $"Usunięto limit dla kategorii {SelectedCategoryForLimit.DisplayName}.";
        }

        private void ClearSelectedCategoryLimit()
        {
            if (SelectedCategoryForLimit == null) return;
            _api.SetCategoryLimit(LoggedInWorkspace, SelectedCategoryForLimit, 0);
            SelectedCategoryLimitInput = "0";
            LimitErrorMessage = string.Empty;
            RefreshDashboard();
            StatusMessage = $"Wyzerowano limit dla kategorii {SelectedCategoryForLimit.DisplayName}.";
        }

        public void RefreshDashboard()
        {
            Categories.Clear();
            foreach (var kat in _api.GetCategories(LoggedInWorkspace))
                Categories.Add(kat);

            var snapshot = _api.GetMonthlyBudget(LoggedInWorkspace, _selectedMonth, OnRecurringPaidChanged);

            MonthlyTransactions.Clear();
            SelectedTransaction = null;
            foreach (var t in snapshot.MonthlyTransactions)
                MonthlyTransactions.Add(t);

            RecentTransactions.Clear();
            foreach (var t in snapshot.RecentTransactions)
                RecentTransactions.Add(t);

            RecurringExpenses.Clear();
            foreach (var t in snapshot.RecurringExpenses)
                RecurringExpenses.Add(t);

            TotalIncomeText = $"{snapshot.TotalIncome:N2} zł";
            TotalExpensesText = $"{snapshot.TotalExpenses:N2} zł";
            RemainingBudgetText = $"{snapshot.RemainingBudget:N2} zł";
            RecurringTotalText = $"{snapshot.RecurringTotal:N2} zł";
            SpentRatio = snapshot.SpentRatio;

            CategorySummaries.Clear();
            foreach (var s in snapshot.CategorySummaries)
                CategorySummaries.Add(s);

            IncomeCategorySummaries.Clear();
            foreach (var s in snapshot.IncomeCategorySummaries)
                IncomeCategorySummaries.Add(s);

            CategoryCards.Clear();
            foreach (var c in snapshot.CategoryCards)
                CategoryCards.Add(c);
            OnPropertyChanged(nameof(HasCategoryCards));

            Guid? selectedCatId = SelectedCategoryForLimit?.Id;
            CategoryTiles.Clear();
            foreach (var tile in snapshot.CategoryTiles)
            {
                tile.IsSelected = selectedCatId.HasValue && tile.Category.Id == selectedCatId.Value;
                CategoryTiles.Add(tile);
            }

            if (SelectedCategoryForLimit != null && !Categories.Contains(SelectedCategoryForLimit))
            {
                SelectedCategoryForLimit = Categories.FirstOrDefault();
            }
            else
            {
                OnPropertyChanged(nameof(IsSelectedCategoryExpense));
                OnPropertyChanged(nameof(SelectedCategoryAmountLabel));
                OnPropertyChanged(nameof(SelectedCategorySpentText));
            }

            UpdateReminders();
            RefreshChartData();
        }

        private void UpdateReminders()
        {
            Reminders.Clear();
            var items = _api.GetReminders(LoggedInWorkspace, _selectedMonth, _dismissedReminders, SelectedMonthTitle);
            foreach (var item in items)
                Reminders.Add(item);

            OnPropertyChanged(nameof(HasReminders));
        }

        private void ChangeDatabasePath()
        {
            var dialog = new OpenFolderDialog
            {
                Title = "Wybierz folder zapisu plików JSON gospodarstw",
                InitialDirectory = Directory.Exists(_api.DatabasePath)
                    ? _api.DatabasePath
                    : Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData)
            };

            if (dialog.ShowDialog() == true && !string.IsNullOrWhiteSpace(dialog.FolderName))
            {
                _api.ChangeDatabasePath(dialog.FolderName);
                OnPropertyChanged(nameof(DatabasePath));
                OnPropertyChanged(nameof(CurrentHouseholdFilePath));
                StatusMessage = $"Zmieniono folder zapisu gospodarstw na: {_api.DatabasePath}";
            }
        }

        private void ResetDatabasePath()
        {
            _api.ResetDatabasePath();
            OnPropertyChanged(nameof(DatabasePath));
            OnPropertyChanged(nameof(CurrentHouseholdFilePath));
            StatusMessage = $"Przywrócono domyślny folder zapisu gospodarstw: {_api.DatabasePath}";
        }

        private void OpenDatabaseFolder()
        {
            try
            {
                string dir = _api.DatabasePath;
                if (!string.IsNullOrEmpty(dir))
                {
                    Directory.CreateDirectory(dir);
                    Process.Start(new ProcessStartInfo("explorer.exe", dir) { UseShellExecute = true });
                }
            }
            catch
            {
                StatusMessage = "Nie udało się otworzyć folderu z plikami gospodarstw.";
            }
        }

        private void ResetDismissedReminders()
        {
            _dismissedReminders.Clear();
            _api.ResetDismissedReminders(LoggedInWorkspace);
            UpdateReminders();
            StatusMessage = "Przywrócono wszystkie wcześniej zamknięte powiadomienia.";
        }

        private void ResetAlertColors()
        {
            CriticalAccentHex = "#DC2626";
            WarningAccentHex = "#F59E0B";
            StatusMessage = "Przywrócono domyślne kolory powiadomień.";
        }

        public void DeleteSelectedTransaction()
        {
            if (SelectedTransaction == null) return;

            string title = SelectedTransaction.Title;
            _api.DeleteTransaction(LoggedInWorkspace, SelectedTransaction.Source);
            SelectedTransaction = null;

            RefreshDashboard();
            StatusMessage = $"Usunięto transakcję: {title}.";
        }

        private void NotifyAllSettingsChanged()
        {
            OnPropertyChanged(nameof(BudgetWarningThresholdPercent));
            OnPropertyChanged(nameof(CategoryWarningThresholdPercent));
            OnPropertyChanged(nameof(ReminderDaysAhead));
            OnPropertyChanged(nameof(IsEveryStartupMode));
            OnPropertyChanged(nameof(IsOncePerDueDateMode));
            OnPropertyChanged(nameof(CriticalAccentHex));
            OnPropertyChanged(nameof(CriticalBgHex));
            OnPropertyChanged(nameof(CriticalTextHex));
            OnPropertyChanged(nameof(WarningAccentHex));
            OnPropertyChanged(nameof(WarningBgHex));
            OnPropertyChanged(nameof(WarningTextHex));
            SettingsReloaded?.Invoke(this, EventArgs.Empty);
        }

        private void ImportJson()
        {
            var dialog = new OpenFileDialog
            {
                Title = "Wybierz plik JSON z danymi do załadowania",
                Filter = "Plik JSON (*.json)|*.json"
            };

            if (dialog.ShowDialog() != true) return;

            var preview = _api.InspectJsonImport(dialog.FileName);
            if (preview.Kind == ImportFileKind.Invalid)
            {
                MessageBox.Show(
                    preview.ErrorMessage ?? "Nieprawidłowy plik JSON.",
                    "Import danych",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
                return;
            }

            if (preview.Kind == ImportFileKind.FullDatabase && preview.DatabaseHouseholds != null)
            {
                var confirm = MessageBox.Show(
                    $"Wybrany plik „{preview.FileName}” zawiera pełną bazę danych ({preview.DatabaseHouseholds.Count} gospodarstw).\nCzy zastąpić aktualną bazę i wrócić do listy gospodarstw?",
                    "Ładowanie bazy danych",
                    MessageBoxButton.YesNo,
                    MessageBoxImage.Question);

                if (confirm != MessageBoxResult.Yes) return;

                _api.ApplyFullDatabaseImport(preview.DatabaseHouseholds);
                _navigateLogout();
                return;
            }

            if (preview.Kind == ImportFileKind.SingleHousehold && preview.SingleHousehold != null)
            {
                var imported = preview.SingleHousehold;
                var result = MessageBox.Show(
                    $"Czy załadować dane z pliku „{preview.FileName}” do gospodarstwa „{LoggedInWorkspace.Nazwa}”?\n\n" +
                    $"W pliku: {imported.Kategorie.Count} kategorii, {imported.Transakcje.Count} transakcji, {imported.Profile.Count} członków.\n" +
                    "Obecne dane w tym gospodarstwie zostaną zastąpione.",
                    "Załaduj dane z pliku",
                    MessageBoxButton.YesNo,
                    MessageBoxImage.Question);

                if (result != MessageBoxResult.Yes) return;

                _dismissedReminders.Clear();
                _api.ApplySingleHouseholdImport(LoggedInWorkspace, imported);
                RefreshDashboard();
                SelectedCategoryForLimit = Categories.FirstOrDefault();
                NotifyAllSettingsChanged();

                StatusMessage = $"Załadowano dane z pliku {preview.FileName}.";
            }
        }

        private void ExportJson()
        {
            var dialog = new SaveFileDialog
            {
                FileName = $"Budzet_{LoggedInWorkspace.Nazwa}_{_selectedMonth:yyyy_MM}.json",
                Filter = "Plik JSON (*.json)|*.json"
            };

            if (dialog.ShowDialog() == true)
            {
                string json = _api.ExportHouseholdToJson(LoggedInWorkspace);
                File.WriteAllText(dialog.FileName, json);
                StatusMessage = $"Wyeksportowano dane do pliku {Path.GetFileName(dialog.FileName)}.";
            }
        }

        private void OnThemeChanged()
        {
            OnPropertyChanged(nameof(IsLightThemeMode));
            OnPropertyChanged(nameof(IsDarkThemeMode));
            OnPropertyChanged(nameof(QuickThemeButtonLabel));
            OnPropertyChanged(nameof(CriticalBgHex));
            OnPropertyChanged(nameof(CriticalTextHex));
            OnPropertyChanged(nameof(WarningBgHex));
            OnPropertyChanged(nameof(WarningTextHex));
            RefreshChartData();
            UpdateReminders();
        }

        public event PropertyChangedEventHandler? PropertyChanged;
        protected void OnPropertyChanged([CallerMemberName] string? prop = null) =>
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(prop));
    }
}
