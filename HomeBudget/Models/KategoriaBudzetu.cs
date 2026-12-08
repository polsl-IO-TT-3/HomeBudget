using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Text.Json.Serialization;

namespace HomeBudget.Models;

public class KategoriaBudzetu : INotifyPropertyChanged
{
    public Guid Id { get; set; } = Guid.NewGuid();

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public bool IsArchived { get; set; }

    private string _name = string.Empty;
    public string Name
    {
        get => _name;
        set { _name = value; OnPropertyChanged(); }
    }

    private decimal _monthlyLimit;
    public decimal MonthlyLimit
    {
        get => _monthlyLimit;
        set { _monthlyLimit = value; OnPropertyChanged(); OnPropertyChanged(nameof(LimitLabel)); OnPropertyChanged(nameof(SpendingLabel)); }
    }

    [JsonIgnore]
    public string LimitLabel => MonthlyLimit > 0 ? $"Limit: {MonthlyLimit:N2} zł" : "Brak limitu";

    [JsonIgnore]
    public decimal MonthlySpent { get; private set; }

    [JsonIgnore]
    public string SpendingLabel => MonthlyLimit > 0
        ? $"Wydatki: {MonthlySpent:N2} / {MonthlyLimit:N2} zł"
        : $"Wydatki: {MonthlySpent:N2} zł (brak limitu)";

    internal void UpdateSpending(decimal amount)
    {
        MonthlySpent = amount;
        OnPropertyChanged(nameof(SpendingLabel));
    }

    public string Icon { get; set; } = "◆";
    public string Person { get; set; } = string.Empty;
    [JsonIgnore]
    public string DisplayIcon => Icon == "◆" ? Name switch
    {
        "Jedzenie i zakupy" => "🛒",
        "Rachunki i dom" => "⌂",
        "Transport" => "🚗",
        "Rozrywka" => "🎬",
        "Wynagrodzenie" => "💼",
        _ => Icon
    } : Icon;
    public string HeaderColor { get; set; } = "#D8CEF0";

    private bool _isVisibleInSummary = true;
    public bool IsVisibleInSummary
    {
        get => _isVisibleInSummary;
        set { _isVisibleInSummary = value; OnPropertyChanged(); }
    }

    private bool _showAsSeparateCard;
    public bool ShowAsSeparateCard
    {
        get => _showAsSeparateCard;
        set { _showAsSeparateCard = value; OnPropertyChanged(); }
    }

    public event PropertyChangedEventHandler? PropertyChanged;
    protected void OnPropertyChanged([CallerMemberName] string? prop = null) =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(prop));
}
