using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Globalization;
using System.Runtime.CompilerServices;
using HomeBudget.Models;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using HomeBudget.Services;

namespace HomeBudget;

public partial class BudgetPreviewPage : UserControl, INotifyPropertyChanged
{
    private Point _dragOrigin;
    private Button? _dragHandle;

    private void HandleDown(object sender, MouseButtonEventArgs e)
    {
        _dragHandle = (Button)sender;
        _dragOrigin = e.GetPosition(this);
    }

    private void HandleMove(object sender, MouseEventArgs e)
    {
        if (sender is not Button { DataContext: KafelekKategorii card } button ||
            button != _dragHandle || e.LeftButton != MouseButtonState.Pressed) return;

        var delta = e.GetPosition(this) - _dragOrigin;
        if (Math.Abs(delta.X) < SystemParameters.MinimumHorizontalDragDistance &&
            Math.Abs(delta.Y) < SystemParameters.MinimumVerticalDragDistance) return;

        _dragHandle = null;
        DragDrop.DoDragDrop(button, new DataObject(typeof(KafelekKategorii), card), DragDropEffects.Move);
    }

    private void CategoryDragOver(object sender, DragEventArgs e)
    {
        e.Effects = e.Data.GetData(typeof(KafelekKategorii)) is KafelekKategorii source &&
            CategoryCards.Contains(source) && !ReferenceEquals(source, ((Grid)sender).DataContext)
            ? DragDropEffects.Move : DragDropEffects.None;
        e.Handled = true;
    }

    private void CategoryDrop(object sender, DragEventArgs e)
    {
        if (e.Data.GetData(typeof(KafelekKategorii)) is KafelekKategorii source &&
            ((Grid)sender).DataContext is KafelekKategorii target)
            MoveCategoryCard(source, target);
        e.Handled = true;
    }

    private void HandleKey(object sender, KeyEventArgs e)
    {
        if (((Button)sender).DataContext is not KafelekKategorii card || e.Key is not (Key.Left or Key.Right)) return;
        int target = CategoryCards.IndexOf(card) + (e.Key == Key.Left ? -1 : 1);
        if (target >= 0 && target < CategoryCards.Count)
            MoveCategoryCard(card, CategoryCards[target]);
        e.Handled = true;
    }

    private void PreviousMonth_Click(object sender, RoutedEventArgs e) => ChangeMonth(-1);

    private void NextMonth_Click(object sender, RoutedEventArgs e) => ChangeMonth(1);

    private static readonly CultureInfo PlCulture = new("pl-PL");
    private readonly DashboardSession _session;
    private readonly HashSet<string> _dismissedReminders = new();
    private readonly HashSet<string> _shownThisSession = new();

    internal BudgetPreviewPage(DashboardSession session)
    {
        _session = session;
        InitializeComponent();
        DataContext = this;
        _session.Changed += RefreshDashboard;
        _session.PaymentChanged += UpdateReminders;
        RefreshDashboard();
    }

    public void MoveCategoryCard(KafelekKategorii source, KafelekKategorii target)
    {
        int from = CategoryCards.IndexOf(source);
        int to = CategoryCards.IndexOf(target);
        if (from < 0 || to < 0 || from == to) return;

        var visible = CategoryCards.Select(card => card.CategoryId.ToString()).ToList();
        string moved = visible[from];
        visible.RemoveAt(from);
        visible.Insert(to, moved);
        var previousOrder = _session.Workspace.KolejnoscKafelkow;
        var visibleKeys = visible.ToHashSet();
        var remaining = new Queue<string>(visible);
        var newOrder = previousOrder.Where(key => Guid.TryParse(key, out _)).Distinct()
            .Select(key => visibleKeys.Contains(key) ? remaining.Dequeue() : key).ToList();
        newOrder.AddRange(remaining);

        _session.Workspace.KolejnoscKafelkow = newOrder;
        if (_session.Save() is null)
            CategoryCards.Move(from, to);
        else
            _session.Workspace.KolejnoscKafelkow = previousOrder;
    }

    public void ChangeMonth(int delta) => _session.ChangeMonth(delta);

    public ObservableCollection<WidokTransakcji> RecentTransactions { get; } = new();
    public ObservableCollection<WidokTransakcji> RecurringExpenses { get; } = new();
    public ObservableCollection<PodsumowanieKategorii> CategorySummaries { get; } = new();
    public ObservableCollection<KafelekKategorii> CategoryCards { get; } = new();
    public ObservableCollection<PrzypomnienieItem> Reminders { get; } = new();

    public string SelectedMonthTitle => _session.SelectedMonth.ToString("MMMM yyyy", PlCulture);
    public string PeriodRangeText
    {
        get
        {
            var start = new DateTime(_session.SelectedMonth.Year, _session.SelectedMonth.Month, 1);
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

    public bool HasCategoryCards => CategoryCards.Count > 0;

    public void MarkPaid(PrzypomnienieItem reminder)
    {
        if (reminder.Payment is not { } payment) return;
        var displayed = RecurringExpenses.FirstOrDefault(row => row.Id == payment.Id && row.Date == payment.Date);
        (displayed ?? payment).IsPaid = true;
    }

    public void DismissReminder(PrzypomnienieItem item)
    {
        _dismissedReminders.Add(item.ReminderKey);
        Reminders.Remove(item);
    }

    private void RefreshDashboard()
    {
        var monthTransactions = _session.MonthlyTransactions;

        OnPropertyChanged(nameof(SelectedMonthTitle));
        OnPropertyChanged(nameof(PeriodRangeText));

        RecentTransactions.Clear();
        RecurringExpenses.Clear();

        foreach (var t in monthTransactions)
        {

            RecentTransactions.Add(t);

            if (t.Type == TypTransakcji.Wydatek && t.IsRecurring)
                RecurringExpenses.Add(t);
        }

        decimal totalIncome = monthTransactions.Where(t => t.Type == TypTransakcji.Przychod).Sum(t => t.Amount);
        decimal totalExpenses = monthTransactions.Where(t => t.Type == TypTransakcji.Wydatek).Sum(t => t.Amount);
        decimal remaining = totalIncome - totalExpenses;
        decimal recurringTotal = RecurringExpenses.Sum(t => t.Amount);

        TotalIncomeText = $"{totalIncome:N2} zł";
        TotalExpensesText = $"{totalExpenses:N2} zł";
        RemainingBudgetText = $"{remaining:N2} zł";
        RecurringTotalText = $"{recurringTotal:N2} zł";
        SpentRatio = totalIncome > 0 ? (double)(totalExpenses / totalIncome) : (totalExpenses > 0 ? 1.0 : 0.0);

        var usedCategoryIds = monthTransactions.Select(transaction => transaction.CategoryId).ToHashSet();
        var monthCategories = _session.Workspace.Kategorie
            .Where(category => !category.IsArchived || usedCategoryIds.Contains(category.Id))
            .ToList();

        CategorySummaries.Clear();
        foreach (var cat in monthCategories.Where(c => c.IsVisibleInSummary))
        {
            decimal spent = monthTransactions
                .Where(t => t.Type == TypTransakcji.Wydatek && t.CategoryId == cat.Id)
                .Sum(t => t.Amount);

            if (spent == 0 && cat.MonthlyLimit == 0) continue;

            double share = totalExpenses > 0 ? (double)(spent / totalExpenses) * 100.0 : 0.0;
            CategorySummaries.Add(new PodsumowanieKategorii
            {
                CategoryName = cat.Name,
                PlannedLimit = cat.MonthlyLimit,
                ActualSpent = spent,
                SharePercent = share
            });
        }

        CategoryCards.Clear();
        var order = _session.Workspace.KolejnoscKafelkow;
        foreach (var cat in monthCategories.Where(c => c.ShowAsSeparateCard)
                     .OrderBy(c => { int index = order.IndexOf(c.Id.ToString()); return index < 0 ? int.MaxValue : index; }))
        {
            var catTx = monthTransactions.Where(t => t.CategoryId == cat.Id).ToList();
            decimal sum = catTx.Sum(t => t.Amount);

            CategoryCards.Add(new KafelekKategorii
            {
                CategoryId = cat.Id,
                HeaderTitle = cat.Name.ToUpper(PlCulture),
                HeaderColor = cat.HeaderColor,
                TotalAmountText = $"{sum:N2} zł",
                Transactions = new ObservableCollection<WidokTransakcji>(catTx)
            });
        }
        OnPropertyChanged(nameof(HasCategoryCards));

        UpdateReminders();
    }

    public string? RestoreReminders()
    {
        var workspace = _session.Workspace;
        var previous = workspace.PokazanePowiadomienia;
        workspace.PokazanePowiadomienia = new();
        var error = _session.Save();
        if (error is not null)
        {
            workspace.PokazanePowiadomienia = previous;
            return error;
        }

        _dismissedReminders.Clear();
        _shownThisSession.Clear();
        UpdateReminders();
        return null;
    }

    private void UpdateReminders()
    {
        var workspace = _session.Workspace;
        var seenBefore = workspace.PokazanePowiadomienia;
        var newKeys = new HashSet<string>();
        var next = new List<PrzypomnienieItem>();

        void Add(PrzypomnienieItem reminder, bool once)
        {
            string key = reminder.ReminderKey;
            if (!_dismissedReminders.Contains(key) &&
                (!once || !seenBefore.Contains(key) || _shownThisSession.Contains(key)))
            {
                next.Add(reminder);
                if (once && !seenBefore.Contains(key)) newKeys.Add(key);
            }
        }

        var expenses = _session.MonthlyTransactions.Where(t => t.Type == TypTransakcji.Wydatek)
            .GroupBy(t => t.CategoryId).ToDictionary(group => group.Key, group => group.Sum(t => t.Amount));
        decimal income = _session.MonthlyTransactions.Where(t => t.Type == TypTransakcji.Przychod).Sum(t => t.Amount);
        decimal totalSpent = expenses.Values.Sum();
        if (income > 0 && totalSpent >= income * (Math.Clamp(workspace.ProgOstrzezeniaBudzetu, 10, 100) / 100m))
        {
            bool reached = totalSpent >= income;
            string kind = reached ? "budget-reached" : "budget-warning";
            Add(new PrzypomnienieItem
            {
                ReminderKey = $"{kind}:{_session.SelectedMonth:yyyy-MM}",
                BackgroundColor = reached ? workspace.KolorPrzekroczeniaLimitu : workspace.KolorOstrzezeniaLimitu,
                Message = reached
                    ? $"Osiągnięto lub przekroczono budżet ogólny. Wydano {totalSpent:N2} z {income:N2} zł."
                    : $"Zbliżasz się do budżetu ogólnego. Wydano {totalSpent:N2} z {income:N2} zł."
            }, workspace.LimityTylkoRaz);
        }

        foreach (var category in workspace.Kategorie.Where(c => !c.IsArchived && c.MonthlyLimit > 0))
        {
            decimal spent = expenses.GetValueOrDefault(category.Id);
            if (spent < category.MonthlyLimit * (Math.Clamp(workspace.ProgOstrzezeniaLimitu, 1, 99) / 100m)) continue;
            bool reached = spent >= category.MonthlyLimit;
            string kind = reached ? "limit-reached" : "limit";
            Add(new PrzypomnienieItem
            {
                ReminderKey = $"{kind}:{category.Id}:{_session.SelectedMonth:yyyy-MM}",
                BackgroundColor = reached ? workspace.KolorPrzekroczeniaLimitu : workspace.KolorOstrzezeniaLimitu,
                Message = reached
                    ? $"„{category.Name}” — osiągnięto lub przekroczono limit. Wydano {spent:N2} z {category.MonthlyLimit:N2} zł."
                    : $"„{category.Name}” — zbliżasz się do limitu. Wydano {spent:N2} z {category.MonthlyLimit:N2} zł."
            }, workspace.LimityTylkoRaz);
        }

        var today = DateTime.Today;
        var horizon = today.AddDays(Math.Clamp(workspace.DniPrzedPlatnoscia, 0, 30));
        var earliest = today.AddDays(-30);
        var firstMonth = new DateTime(earliest.Year, earliest.Month, 1);
        var monthCount = (horizon.Year - firstMonth.Year) * 12 + horizon.Month - firstMonth.Month + 1;
        var monthsToCheck = Enumerable.Range(0, monthCount).Select(firstMonth.AddMonths);

        var upcoming = monthsToCheck
            .SelectMany(_session.GetTransactionsForMonth)
            .Where(t => t.Type == TypTransakcji.Wydatek
                        && t.IsRecurring
                        && !t.IsPaid
                        && t.Date.Date >= earliest
                        && t.Date.Date <= horizon)
            .OrderBy(t => t.Date)
            .ToList();

        foreach (var item in upcoming)
        {
            string key = $"{item.Id}_{item.Date:yyyy-MM-dd}";


            string whenText = item.Date.Date == today
                ? "dzisiaj"
                : $"dnia {item.Date:dd.MM.yyyy}";

            Add(new PrzypomnienieItem
            {
                Payment = item,
                BackgroundColor = item.Date.Date < today ? workspace.KolorPrzekroczeniaLimitu : workspace.KolorPrzypomnieniaPlatnosci,
                ReminderKey = key,
                Message = item.Date.Date < today
                    ? $"Zaległa opłata cykliczna „{item.Title}”, termin {item.Date:dd.MM.yyyy} ({item.Amount:N2} zł)."
                    : $"Opłata cykliczna „{item.Title}”, termin {whenText} ({item.Amount:N2} zł)."
            }, workspace.PlatnosciTylkoRaz);
        }

        if (newKeys.Count > 0)
        {
            workspace.PokazanePowiadomienia = seenBefore.Concat(newKeys).ToHashSet();
            if (_session.Save() is null) _shownThisSession.UnionWith(newKeys);
            else workspace.PokazanePowiadomienia = seenBefore;
        }

        Reminders.Clear();
        foreach (var reminder in next) Reminders.Add(reminder);
    }

    public event PropertyChangedEventHandler? PropertyChanged;
    private void OnPropertyChanged([CallerMemberName] string? prop = null) =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(prop));
}
