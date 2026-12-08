using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using HomeBudget.Models;

namespace HomeBudget.Services;

public class OpcjaCyklicznosci
{
    public CzestotliwoscCyklicznosci Value { get; set; }
    public string Label { get; set; } = string.Empty;
}

public class WidokTransakcji : INotifyPropertyChanged
{
    private readonly string _occurrenceKey;
    private readonly DaneMiesieczneTransakcji? _monthlyDetails;
    private readonly Func<bool>? _onPaidChanged;

    public Transakcja Source { get; }
    public DateTime Date { get; }

    public WidokTransakcji(Transakcja source, DateTime displayDate, Func<bool>? onPaidChanged = null)
    {
        Source = source;
        Date = displayDate;
        _occurrenceKey = Transakcja.KluczDnia(displayDate);
        _onPaidChanged = onPaidChanged;
        if (source.IsRecurring && source.ZmianyMiesieczne is { } changes &&
            changes.TryGetValue(Transakcja.KluczMiesiaca(displayDate), out var details))
            _monthlyDetails = details;
    }

    public Guid Id => Source.Id;
    public Guid CategoryId => _monthlyDetails?.CategoryId ?? Source.CategoryId;
    public string CategoryName => _monthlyDetails?.CategoryName ?? Source.CategoryName;
    public string Person => _monthlyDetails?.Person ?? Source.Person;
    public string PersonLabel => string.IsNullOrEmpty(Person) ? "Wspólnie" : Person;
    public string Title => _monthlyDetails?.Title ?? Source.Title;
    public decimal Amount => _monthlyDetails?.Amount ?? Source.Amount;
    public TypTransakcji Type => _monthlyDetails?.Type ?? Source.Type;
    public decimal SignedAmount => Type == TypTransakcji.Wydatek ? -Amount : Amount;
    public bool IsRecurring => Source.IsRecurring;
    public string RecurrenceLabel => !IsRecurring ? "Nie" : Source.RecurrenceInterval switch
    {
        CzestotliwoscCyklicznosci.Codziennie => "Codziennie",
        CzestotliwoscCyklicznosci.CoTydzien => "Co tydzień",
        CzestotliwoscCyklicznosci.CoDwaTygodnie => "Co 2 tygodnie",
        CzestotliwoscCyklicznosci.CoKwartal => "Co kwartał",
        CzestotliwoscCyklicznosci.CoRok => "Co rok",
        _ => "Co miesiąc"
    };
    public string TypeLabel => Type == TypTransakcji.Przychod ? "Przychód" : "Wydatek";

    public bool IsPaid
    {
        get => Source.PaidDates.Contains(_occurrenceKey);
        set
        {
            bool changed = value
                ? Source.PaidDates.Add(_occurrenceKey)
                : Source.PaidDates.Remove(_occurrenceKey);

            if (!changed)
                return;

            if (_onPaidChanged?.Invoke() == false)
            {
                if (value)
                    Source.PaidDates.Remove(_occurrenceKey);
                else
                    Source.PaidDates.Add(_occurrenceKey);
            }

            OnPropertyChanged();
        }
    }

    public event PropertyChangedEventHandler? PropertyChanged;
    protected void OnPropertyChanged([CallerMemberName] string? prop = null) =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(prop));
}

public class PrzypomnienieItem
{
    public string BackgroundColor { get; init; } = "#E8E3FF";
    public System.Windows.Media.Brush TextBrush => HomeBudget.Components.ColorPickerWindow.Contrast(BackgroundColor);
    public WidokTransakcji? Payment { get; init; }
    public bool IsPayment => Payment is not null;
    public string ReminderKey { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
}

public class PodsumowanieKategorii
{
    public string CategoryName { get; set; } = string.Empty;
    public decimal PlannedLimit { get; set; }
    public decimal ActualSpent { get; set; }
    public double SharePercent { get; set; }

    public string PlannedLimitText => PlannedLimit > 0 ? $"{PlannedLimit:N2} zł" : "Brak limitu";
    public string ActualSpentText => $"{ActualSpent:N2} zł";
    public string SharePercentText => $"{SharePercent:0.#}%";
}

public class KafelekKategorii
{
    public Guid CategoryId { get; init; }
    public string HeaderTitle { get; set; } = string.Empty;
    public string HeaderColor { get; set; } = "#D8CEF0";
    public string TotalAmountText { get; set; } = "0,00 zł";
    public ObservableCollection<WidokTransakcji> Transactions { get; set; } = new();
}
