using System.Globalization;
using System.Text.Json.Serialization;

namespace HomeBudget.Models;

public enum TypTransakcji
{
    Wydatek,
    Przychod
}

public enum CzestotliwoscCyklicznosci
{
    Codziennie,
    CoTydzien,
    CoDwaTygodnie,
    CoMiesiac,
    CoKwartal,
    CoRok
}

public class Transakcja
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid CategoryId { get; set; }
    public string CategoryName { get; set; } = string.Empty;
    public string Person { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public decimal Amount { get; set; }
    public DateTime Date { get; set; } = DateTime.Today;
    public TypTransakcji Type { get; set; } = TypTransakcji.Wydatek;
    public bool IsRecurring { get; set; }
    public CzestotliwoscCyklicznosci RecurrenceInterval { get; set; } = CzestotliwoscCyklicznosci.CoMiesiac;

    // Lista konkretnych dat wystąpień w formacie "yyyy-MM-dd", które zostały opłacone
    public HashSet<string> PaidDates { get; set; } = new();

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public Dictionary<string, DaneMiesieczneTransakcji>? ZmianyMiesieczne { get; set; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public HashSet<string>? UsunieteMiesiace { get; set; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public DateTime? UsunietaOdMiesiaca { get; set; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public HashSet<string>? WydzieloneDaty { get; set; }

    internal static string KluczDnia(DateTime date) =>
        date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

    internal static string KluczMiesiaca(DateTime date) =>
        date.ToString("yyyy-MM", CultureInfo.InvariantCulture);
}

public sealed record DaneMiesieczneTransakcji(Guid CategoryId, string CategoryName,
    string Title, decimal Amount, TypTransakcji Type, string? Person = null);
