using System.ComponentModel;
using HomeBudget.Models;

namespace HomeBudget.Services;

internal sealed class DashboardSession : INotifyPropertyChanged
{
    private readonly BazaDanych _baza;
    private string _statusMessage = "Gotowy";

    public Gospodarstwo Workspace { get; }
    public string SelectedMonthTitle => SelectedMonth.ToString("MMMM yyyy", System.Globalization.CultureInfo.GetCultureInfo("pl-PL"));

    public string PeriodRangeText => $"{SelectedMonth:dd.MM.yyyy} – {SelectedMonth.AddMonths(1).AddDays(-1):dd.MM.yyyy}";

    public DateTime SelectedMonth { get; private set; } = new(DateTime.Today.Year, DateTime.Today.Month, 1);

    public IReadOnlyList<WidokTransakcji> MonthlyTransactions { get; private set; } = [];

    public event Action? Changed;
    public event Action? PaymentChanged;
    public event PropertyChangedEventHandler? PropertyChanged;

    public DashboardSession(Gospodarstwo workspace, BazaDanych baza)
    {
        Workspace = workspace;
        _baza = baza;
        EnsureDefaultCategories();
        Refresh();
    }

    public string StatusMessage
    {
        get => _statusMessage;
        set
        {
            _statusMessage = value;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(StatusMessage)));
        }
    }

    public void ChangeMonth(int delta)
    {
        SelectedMonth = SelectedMonth.AddMonths(delta);
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(SelectedMonthTitle)));
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(PeriodRangeText)));
        Refresh();
    }

    public void Refresh()
    {
        MonthlyTransactions = GetTransactionsForMonth(SelectedMonth);
        Changed?.Invoke();
    }

    public string? Save()
    {
        try
        {
            _baza.Zapisz(Workspace);
            return null;
        }
        catch (Exception ex)
        {
            StatusMessage = ex.Message;
            return ex.Message;
        }
    }

    public string? AddPerson(string input, string avatarColor, string icon = "")
    {
        var name = input.Trim();
        if (name.Length == 0) return "Podaj imię domownika.";
        if (Workspace.Domownicy.Contains(name, StringComparer.OrdinalIgnoreCase))
            return "Domownik o takim imieniu już istnieje.";
        Workspace.KoloryAwatarow[name] = avatarColor;
        Workspace.IkonyAwatarow[name] = icon;
        Workspace.Domownicy.Add(name);
        var error = Save();
        if (error is not null)
        {
            Workspace.Domownicy.Remove(name);
            Workspace.KoloryAwatarow.Remove(name);
            Workspace.IkonyAwatarow.Remove(name);
        }
        return error;
    }

    public string? EditPerson(string original, string input, string avatarColor, string icon = "")
    {
        int index = Workspace.Domownicy.IndexOf(original);
        if (index < 0) return "Profil został już usunięty.";
        string name = input.Trim();
        if (name.Length == 0) return "Podaj imię domownika.";
        if (Workspace.Domownicy.Where((_, position) => position != index).Contains(name, StringComparer.OrdinalIgnoreCase))
            return "Domownik o takim imieniu już istnieje.";

        var previousColors = Workspace.KoloryAwatarow;
        var colors = new Dictionary<string, string>(previousColors);
        colors.Remove(original);
        colors[name] = avatarColor;
        Workspace.KoloryAwatarow = colors;
        var previousIcons = Workspace.IkonyAwatarow;
        var icons = new Dictionary<string, string>(previousIcons);
        icons.Remove(original);
        icons[name] = icon;
        Workspace.IkonyAwatarow = icons;
        Workspace.Domownicy[index] = name;

        var transactions = Workspace.Transakcje.Where(transaction => transaction.Person == original).ToList();
        var overrides = Workspace.Transakcje
            .SelectMany(transaction => transaction.ZmianyMiesieczne is { } changes
                ? changes.Where(entry => entry.Value.Person == original)
                    .Select(entry => (Changes: changes, Key: entry.Key, Details: entry.Value))
                : [])
            .ToList();

        foreach (var transaction in transactions) transaction.Person = name;
        foreach (var entry in overrides) entry.Changes[entry.Key] = entry.Details with { Person = name };

        var error = Save();
        if (error is null)
        {
            Refresh();
            return null;
        }

        Workspace.KoloryAwatarow = previousColors;
        Workspace.IkonyAwatarow = previousIcons;
        Workspace.Domownicy[index] = original;
        foreach (var transaction in transactions) transaction.Person = original;
        foreach (var entry in overrides) entry.Changes[entry.Key] = entry.Details;
        return error;
    }

    public string? RemovePerson(string name)
    {
        int index = Workspace.Domownicy.IndexOf(name);
        if (index < 0) return "Profil został już usunięty.";
        Workspace.Domownicy.RemoveAt(index);
        Workspace.KoloryAwatarow.Remove(name, out var color);
        Workspace.IkonyAwatarow.Remove(name, out var icon);
        var error = Save();
        if (error is not null)
        {
            Workspace.Domownicy.Insert(index, name);
            if (color is not null) Workspace.KoloryAwatarow[name] = color;
            if (icon is not null) Workspace.IkonyAwatarow[name] = icon;
        }
        return error;
    }

    public string DatabasePath => _baza.Sciezka;

    public void Export(string path) => _baza.Eksportuj(Workspace, path);

    private bool OnRecurringPaidChanged()
    {
        if (Save() is not null)
            return false;

        PaymentChanged?.Invoke();
        StatusMessage = "Zaktualizowano status opłaty stałej.";
        return true;
    }

    public List<WidokTransakcji> GetTransactionsForMonth(DateTime targetMonthFirstDay)
    {
        var monthEnd = targetMonthFirstDay.AddMonths(1).AddDays(-1);
        var result = new List<WidokTransakcji>();

        foreach (var t in Workspace.Transakcje)
        {
            foreach (var date in Cyklicznosc.GetOccurrencesInMonth(t, targetMonthFirstDay, monthEnd))
            {
                result.Add(new WidokTransakcji(t, date, OnRecurringPaidChanged));
            }
        }

        return result.OrderByDescending(x => x.Date).ToList();
    }

    private void EnsureDefaultCategories()
    {
        if (Workspace.Kategorie.Count == 0)
        {
            Workspace.Kategorie.AddRange(new[]
            {
                new KategoriaBudzetu { Name = "Jedzenie i zakupy", MonthlyLimit = 1500, HeaderColor = "#F49AB8" },
                new KategoriaBudzetu { Name = "Rachunki i dom", MonthlyLimit = 2000, HeaderColor = "#8FD3C7" },
                new KategoriaBudzetu { Name = "Transport", MonthlyLimit = 500, HeaderColor = "#D8CEF0" },
                new KategoriaBudzetu { Name = "Rozrywka", MonthlyLimit = 400, HeaderColor = "#FDE68A" },
                new KategoriaBudzetu { Name = "Wynagrodzenie", MonthlyLimit = 0, HeaderColor = "#BFDBFE" }
            });
            _baza.Zapisz(Workspace);
        }
    }

}
