using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Globalization;
using System.Runtime.CompilerServices;
using HomeBudget.Models;

namespace HomeBudget.Services;

internal sealed class BudgetTransactions : INotifyPropertyChanged
{
    private static readonly string[] CardColors = { "#D8CEF0", "#8FD3C7", "#F49AB8", "#FDE68A", "#BFDBFE" };
    private readonly DashboardSession _session;

    public BudgetTransactions(DashboardSession session)
    {
        _session = session;
        _selectedRecurrenceOption = RecurrenceOptions.First(o => o.Value == CzestotliwoscCyklicznosci.CoMiesiac);

        foreach (var category in _session.Workspace.Kategorie.Where(category => !category.IsArchived))
            Categories.Add(category);

        SelectedCategory = Categories.FirstOrDefault();
        SelectedLimitCategory = Categories.FirstOrDefault();
        _session.Changed += RefreshTransactions;
        RefreshTransactions();
    }

    public ObservableCollection<KategoriaBudzetu> Categories { get; } = new();
    public ObservableCollection<WidokTransakcji> MonthlyTransactions { get; } = new();

    private void RefreshTransactions()
    {
        var totals = _session.MonthlyTransactions.Where(t => t.Type == TypTransakcji.Wydatek)
            .GroupBy(t => t.CategoryId).ToDictionary(g => g.Key, g => g.Sum(t => t.Amount));
        foreach (var category in Categories)
            category.UpdateSpending(totals.GetValueOrDefault(category.Id));
        MonthlyTransactions.Clear();
        foreach (var transaction in _session.MonthlyTransactions)
            MonthlyTransactions.Add(transaction);
    }

    private bool TrySave()
    {
        if (_session.Save() is not { } error)
            return true;

        FormErrorMessage = error;
        return false;
    }

    public List<OpcjaCyklicznosci> RecurrenceOptions { get; } = new()
    {
        new OpcjaCyklicznosci { Value = CzestotliwoscCyklicznosci.Codziennie, Label = "Codziennie" },
        new OpcjaCyklicznosci { Value = CzestotliwoscCyklicznosci.CoTydzien, Label = "Co tydzień" },
        new OpcjaCyklicznosci { Value = CzestotliwoscCyklicznosci.CoDwaTygodnie, Label = "Co 2 tygodnie" },
        new OpcjaCyklicznosci { Value = CzestotliwoscCyklicznosci.CoMiesiac, Label = "Co miesiąc" },
        new OpcjaCyklicznosci { Value = CzestotliwoscCyklicznosci.CoKwartal, Label = "Co kwartał (co 3 mies.)" },
        new OpcjaCyklicznosci { Value = CzestotliwoscCyklicznosci.CoRok, Label = "Co roku" }
    };

    private string _formErrorMessage = string.Empty;
    public string FormErrorMessage
    {
        get => _formErrorMessage;
        set
        {
            _formErrorMessage = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(HasFormError));
        }
    }
    public bool HasFormError => !string.IsNullOrWhiteSpace(FormErrorMessage);

    // Pola formularzy
    private WidokTransakcji? _selectedTransaction;
    public WidokTransakcji? SelectedTransaction
    {
        get => _selectedTransaction;
        set
        {
            _selectedTransaction = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(HasSelectedTransaction));
        }
    }

    public bool HasSelectedTransaction => SelectedTransaction is not null;

    private KategoriaBudzetu? _selectedCategory;
    public KategoriaBudzetu? SelectedCategory { get => _selectedCategory; set { _selectedCategory = value; OnPropertyChanged(); } }

    private string _newTitle = string.Empty;
    public string NewTitle
    {
        get => _newTitle;
        set { _newTitle = value; OnPropertyChanged(); ClearFormError(); }
    }

    private string _newAmountText = string.Empty;
    public string NewAmountText
    {
        get => _newAmountText;
        set { _newAmountText = value; OnPropertyChanged(); ClearFormError(); }
    }

    private DateTime _newDate = DateTime.Today;
    public DateTime NewDate
    {
        get => _newDate;
        set { _newDate = value; OnPropertyChanged(); ClearFormError(); }
    }

    private bool _isExpense = true;
    public bool IsExpense { get => _isExpense; set { _isExpense = value; OnPropertyChanged(); } }

    private bool _isRecurring;
    public bool IsRecurring { get => _isRecurring; set { _isRecurring = value; OnPropertyChanged(); } }

    private OpcjaCyklicznosci _selectedRecurrenceOption;
    public OpcjaCyklicznosci SelectedRecurrenceOption
    {
        get => _selectedRecurrenceOption;
        set { _selectedRecurrenceOption = value; OnPropertyChanged(); }
    }

    private KategoriaBudzetu? _selectedLimitCategory;
    public KategoriaBudzetu? SelectedLimitCategory
    {
        get => _selectedLimitCategory;
        set
        {
            _selectedLimitCategory = value;
            OnPropertyChanged();
            NewLimitAmountText = value != null && value.MonthlyLimit > 0 ? value.MonthlyLimit.ToString("0.##") : string.Empty;
            ClearFormError();
        }
    }

    private string _newLimitAmountText = string.Empty;
    public string NewLimitAmountText
    {
        get => _newLimitAmountText;
        set { _newLimitAmountText = value; OnPropertyChanged(); ClearFormError(); }
    }

    private string _newCategoryName = string.Empty;
    public string NewCategoryName
    {
        get => _newCategoryName;
        set { _newCategoryName = value; OnPropertyChanged(); ClearFormError(); }
    }

    private void ClearFormError()
    {
        if (!string.IsNullOrEmpty(FormErrorMessage))
            FormErrorMessage = string.Empty;
    }

    public string? SaveCategoryVisibility(IEnumerable<(KategoriaBudzetu Category, bool Summary, bool Card)> entries)
    {
        var changes = entries.Where(entry => Categories.Contains(entry.Category)).ToList();
        var previous = changes.Select(entry => (entry.Category, entry.Category.IsVisibleInSummary, entry.Category.ShowAsSeparateCard)).ToList();
        foreach (var (category, summary, card) in changes)
        {
            category.IsVisibleInSummary = summary;
            category.ShowAsSeparateCard = card;
        }

        if (TrySave())
        {
            _session.Refresh();
            return null;
        }

        foreach (var (category, summary, card) in previous)
        {
            category.IsVisibleInSummary = summary;
            category.ShowAsSeparateCard = card;
        }
        return FormErrorMessage;
    }

    public void SetCategoryVisibility(KategoriaBudzetu category, bool value, bool separateCard)
    {
        var previous = separateCard ? category.ShowAsSeparateCard : category.IsVisibleInSummary;
        if (separateCard)
            category.ShowAsSeparateCard = value;
        else
            category.IsVisibleInSummary = value;

        if (TrySave())
            _session.Refresh();
        else if (separateCard)
            category.ShowAsSeparateCard = previous;
        else
            category.IsVisibleInSummary = previous;
    }

    public void AddTransaction()
    {
        FormErrorMessage = string.Empty;

        var (tx, error) = ReadTransaction(SelectedCategory is { IsArchived: false } ? SelectedCategory : null, NewTitle, NewAmountText, NewDate,
            IsExpense ? TypTransakcji.Wydatek : TypTransakcji.Przychod,
            IsRecurring, SelectedRecurrenceOption?.Value);
        if (tx is null)
        {
            FormErrorMessage = error!;
            return;
        }

        _session.Workspace.Transakcje.Add(tx);
        if (!TrySave())
        {
            _session.Workspace.Transakcje.Remove(tx);
            return;
        }

        NewTitle = string.Empty;
        NewAmountText = string.Empty;
        NewDate = DateTime.Today;
        IsRecurring = false;
        SelectedRecurrenceOption = RecurrenceOptions.First(o => o.Value == CzestotliwoscCyklicznosci.CoMiesiac);

        _session.Refresh();
        _session.StatusMessage = $"Dodano transakcję: {tx.Title} ({tx.Amount:N2} zł) z datą {tx.Date:dd.MM.yyyy}.";
    }

    public IEnumerable<string> People => _session.Workspace.Domownicy;
    public DateTime EntryDate => _session.SelectedMonth.AddDays(Math.Min(DateTime.Today.Day, DateTime.DaysInMonth(_session.SelectedMonth.Year, _session.SelectedMonth.Month)) - 1);

    public string? EditTransaction(WidokTransakcji? selected, KategoriaBudzetu? category, string title,
        string amountText, DateTime? date, TypTransakcji type, bool isRecurring,
        CzestotliwoscCyklicznosci? interval, string? person = null)
    {
        if (category is { IsArchived: true } && category.Id != selected?.CategoryId)
            return "Wybierz aktywną kategorię transakcji.";

        if (selected is null)
        {
            var (entry, validationError) = ReadTransaction(category, title, amountText, date, type, isRecurring, interval);
            if (entry is null) return validationError;
            entry.Person = person ?? string.Empty;
            _session.Workspace.Transakcje.Add(entry);
            if (!TrySave())
            {
                _session.Workspace.Transakcje.Remove(entry);
                return FormErrorMessage;
            }
            _session.Refresh();
            _session.StatusMessage = $"Dodano transakcję „{entry.Title}”.";
            return null;
        }
        var original = selected.Source;
        var (updated, error) = original.IsRecurring
            ? ReadTransaction(category, title, amountText, selected.Date, type, isRecurring, original.RecurrenceInterval)
            : ReadTransaction(category, title, amountText, date, type, isRecurring, interval);
        if (updated is null)
            return error;

        var transactions = _session.Workspace.Transakcje;
        updated.Person = person ?? selected.Person;
        int index = transactions.IndexOf(original);
        if (index < 0)
            return "Nie znaleziono transakcji do edycji.";

        var selectedId = original.Id;
        if (original.IsRecurring && !updated.IsRecurring)
        {
            if (!SaveSingleOccurrence(selected, updated))
                return FormErrorMessage;

            selectedId = updated.Id;
        }
        else if (original.IsRecurring)
        {
            var previous = original.ZmianyMiesieczne;
            var changes = previous is null
                ? new Dictionary<string, DaneMiesieczneTransakcji>()
                : new Dictionary<string, DaneMiesieczneTransakcji>(previous);
            changes[Transakcja.KluczMiesiaca(selected.Date)] = new DaneMiesieczneTransakcji(
                updated.CategoryId, updated.CategoryName, updated.Title, updated.Amount, updated.Type, updated.Person);
            original.ZmianyMiesieczne = changes;
            if (!TrySave())
            {
                original.ZmianyMiesieczne = previous;
                return FormErrorMessage;
            }
        }
        else
        {
            updated.Id = original.Id;
            updated.PaidDates = original.PaidDates;
            transactions[index] = updated;
            if (!TrySave())
            {
                transactions[index] = original;
                return FormErrorMessage;
            }
        }

        FormErrorMessage = string.Empty;
        _session.Refresh();
        var selectedDate = original.IsRecurring ? selected.Date : updated.Date;
        SelectedTransaction = MonthlyTransactions.FirstOrDefault(row => row.Id == selectedId && row.Date == selectedDate);
        _session.StatusMessage = $"Zapisano zmiany transakcji „{updated.Title}”.";
        return null;
    }

    private bool SaveSingleOccurrence(WidokTransakcji selected, Transakcja updated)
    {
        var series = selected.Source;
        var dateKey = Transakcja.KluczDnia(selected.Date);
        var previousDates = series.WydzieloneDaty;
        var dates = previousDates is null ? new HashSet<string>() : new HashSet<string>(previousDates);
        if (!dates.Add(dateKey))
        {
            FormErrorMessage = "To wystąpienie zostało już wydzielone z serii.";
            return false;
        }

        series.WydzieloneDaty = dates;
        if (selected.IsPaid)
            updated.PaidDates.Add(dateKey);

        var transactions = _session.Workspace.Transakcje;
        transactions.Add(updated);
        if (TrySave())
            return true;

        transactions.Remove(updated);
        series.WydzieloneDaty = previousDates;
        return false;
    }

    private static (Transakcja? Transaction, string? Error) ReadTransaction(KategoriaBudzetu? category,
        string title, string amountText, DateTime? date, TypTransakcji type, bool isRecurring,
        CzestotliwoscCyklicznosci? interval, string? person = null)
    {
        if (category is null)
            return (null, "Wybierz kategorię transakcji.");

        if (string.IsNullOrWhiteSpace(title))
            return (null, "Pole „Opis / tytuł” nie może być puste.");

        if (!decimal.TryParse(amountText.Replace(',', '.'), NumberStyles.Any, CultureInfo.InvariantCulture,
                              out decimal amount) || amount <= 0)
            return (null, "Wprowadź poprawną kwotę większą od zera (np. 125,50).");

        if (date is null)
            return (null, "Wybierz poprawną datę transakcji.");

        return (new Transakcja
        {
            CategoryId = category.Id,
            CategoryName = category.Name,
            Title = title.Trim(),
            Amount = amount,
            Date = date.Value.Date,
            Type = type,
            IsRecurring = isRecurring,
            RecurrenceInterval = interval ?? CzestotliwoscCyklicznosci.CoMiesiac
        }, null);
    }

    public void DeleteSelectedTransaction(bool includeFutureMonths)
    {
        if (SelectedTransaction is not { } selected)
            return;

        if (selected.IsRecurring)
        {
            if (!RemoveRecurringMonths(selected, includeFutureMonths))
                return;
        }
        else
        {
            var transactions = _session.Workspace.Transakcje;
            int index = transactions.IndexOf(selected.Source);
            if (index < 0)
                return;

            transactions.RemoveAt(index);
            if (!TrySave())
            {
                transactions.Insert(index, selected.Source);
                return;
            }
        }

        FormErrorMessage = string.Empty;
        _session.Refresh();
        SelectedTransaction = null;
        _session.StatusMessage = selected.IsRecurring
            ? includeFutureMonths
                ? $"Usunięto „{selected.Title}” z tego i kolejnych miesięcy."
                : $"Usunięto „{selected.Title}” z wybranego miesiąca."
            : $"Usunięto transakcję „{selected.Title}”.";
    }

    private bool RemoveRecurringMonths(WidokTransakcji selected, bool includeFutureMonths)
    {
        var transaction = selected.Source;
        var previousCutoff = transaction.UsunietaOdMiesiaca;
        var previousMonths = transaction.UsunieteMiesiace;

        if (includeFutureMonths)
        {
            transaction.UsunietaOdMiesiaca = new DateTime(selected.Date.Year, selected.Date.Month, 1);
        }
        else
        {
            var months = previousMonths is null ? new HashSet<string>() : new HashSet<string>(previousMonths);
            months.Add(Transakcja.KluczMiesiaca(selected.Date));
            transaction.UsunieteMiesiace = months;
        }

        if (TrySave())
            return true;

        transaction.UsunietaOdMiesiaca = previousCutoff;
        transaction.UsunieteMiesiace = previousMonths;
        return false;
    }

    public void SetCategoryLimit()
    {
        FormErrorMessage = string.Empty;

        if (SelectedLimitCategory == null)
        {
            FormErrorMessage = "Wybierz kategorię, dla której chcesz ustawić limit.";
            return;
        }

        if (string.IsNullOrWhiteSpace(NewLimitAmountText) ||
            !decimal.TryParse(NewLimitAmountText.Replace(',', '.'), NumberStyles.Any, CultureInfo.InvariantCulture, out decimal limit) ||
            limit < 0)
        {
            FormErrorMessage = "Wprowadź poprawną kwotę limitu (0 lub wartość dodatnią).";
            return;
        }

        var previousLimit = SelectedLimitCategory.MonthlyLimit;
        SelectedLimitCategory.MonthlyLimit = limit;
        if (!TrySave())
        {
            SelectedLimitCategory.MonthlyLimit = previousLimit;
            return;
        }
        _session.Refresh();
        _session.StatusMessage = $"Ustawiono limit {limit:N2} zł dla kategorii „{SelectedLimitCategory.Name}”.";
    }

    public string? SaveCategory(KategoriaBudzetu? original, KategoriaBudzetu draft)
    {
        draft.Name = draft.Name.Trim();
        if (draft.Name.Length == 0) return "Wpisz nazwę kategorii.";
        if (Categories.Any(c => c != original && string.Equals(c.Name, draft.Name, StringComparison.OrdinalIgnoreCase)))
            return "Kategoria o tej nazwie już istnieje.";

        var all = _session.Workspace.Kategorie;
        if (original is null)
            all.Add(draft);
        else
        {
            draft.Id = original.Id;
            all[all.IndexOf(original)] = draft;
        }
        if (!TrySave())
        {
            if (original is null) all.Remove(draft);
            else all[all.IndexOf(draft)] = original;
            return FormErrorMessage;
        }
        if (original is null) Categories.Add(draft);
        else Categories[Categories.IndexOf(original)] = draft;
        SelectedCategory = SelectedLimitCategory = draft;
        _session.Refresh();
        _session.StatusMessage = $"Zapisano kategorię „{draft.Name}”.";
        return null;
    }

    public void AddCategory()
    {
        FormErrorMessage = string.Empty;

        string name = NewCategoryName.Trim();
        if (string.IsNullOrEmpty(name))
        {
            FormErrorMessage = "Wpisz nazwę nowej kategorii.";
            return;
        }

        if (Categories.Any(c => string.Equals(c.Name, name, StringComparison.OrdinalIgnoreCase)))
        {
            FormErrorMessage = $"Kategoria „{name}” już istnieje na liście.";
            return;
        }

        var kat = new KategoriaBudzetu
        {
            Name = name,
            HeaderColor = CardColors[Categories.Count % CardColors.Length]
        };

        _session.Workspace.Kategorie.Add(kat);
        if (!TrySave())
        {
            _session.Workspace.Kategorie.Remove(kat);
            return;
        }

        Categories.Add(kat);
        SelectedCategory = kat;
        SelectedLimitCategory = kat;
        NewCategoryName = string.Empty;

        _session.Refresh();
        _session.StatusMessage = $"Utworzono nową kategorię: „{name}”.";
    }

    public IEnumerable<KategoriaBudzetu> GetCategoriesForEdit(Guid currentCategoryId) =>
        _session.Workspace.Kategorie.Where(category => !category.IsArchived || category.Id == currentCategoryId);

    public void RemoveCategory(KategoriaBudzetu category)
    {
        if (!Categories.Contains(category))
            return;

        bool resetTransactionCategory = SelectedCategory == category;
        bool resetLimitCategory = SelectedLimitCategory == category;
        category.IsArchived = true;
        if (!TrySave())
        {
            category.IsArchived = false;
            return;
        }

        Categories.Remove(category);
        if (resetTransactionCategory)
            SelectedCategory = Categories.FirstOrDefault();
        if (resetLimitCategory)
            SelectedLimitCategory = Categories.FirstOrDefault();

        FormErrorMessage = string.Empty;
        _session.Refresh();
        _session.StatusMessage = $"Usunięto kategorię „{category.Name}” z listy wyboru.";
    }

    public event PropertyChangedEventHandler? PropertyChanged;
    private void OnPropertyChanged([CallerMemberName] string? prop = null) =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(prop));
}
