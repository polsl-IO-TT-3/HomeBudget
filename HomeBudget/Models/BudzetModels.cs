using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Text.Json.Serialization;

namespace HomeBudget.Models
{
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

    public enum TrybPowiadomien
    {
        PrzyKazdymUruchomieniu,
        RazDlaTerminu
    }

    public class UstawieniaPowiadomien
    {
        public int ProgOstrzezeniaBudzetuProcent { get; set; } = 85;
        public int ProgOstrzezeniaKategoriiProcent { get; set; } = 80;
        public int DniPrzedTerminem { get; set; } = 5;
        public TrybPowiadomien Tryb { get; set; } = TrybPowiadomien.PrzyKazdymUruchomieniu;
        public string KolorAlertuKrytycznego { get; set; } = "#DC2626";
        public string KolorOstrzezenia { get; set; } = "#F59E0B";
        public HashSet<string> ZamknieteTrwale { get; set; } = new();
    }

    public class OpcjaCyklicznosci
    {
        public CzestotliwoscCyklicznosci Value { get; set; }
        public string Label { get; set; } = string.Empty;
    }

    public class OpcjaFiltruProfilu
    {
        public Guid? ProfileId { get; set; }
        public string Label { get; set; } = string.Empty;
    }

    public static class IkonyKategorii
    {
        public static IReadOnlyList<string> DostepneIkony { get; } = new[]
        {
            "🛒", "🏠", "🚗", "🎬", "💰", "🍽️", "💡",
            "📱", "💊", "👗", "🎓", "🎁", "🐾", "✈️",
            "🏋️", "☕", "🔧", "🏦", "👶", "📚", "🎮",
            "🚌", "⛽", "🧹", "💼", "📈", "🧾", "🏷️"
        };

        public static IReadOnlyList<string> DostepneKolory { get; } = new[]
        {
            "#F49AB8", "#8FD3C7", "#D8CEF0", "#FDE68A", "#BFDBFE",
            "#FDBA74", "#A7F3D0", "#DDD6FE", "#FECACA", "#BAE6FD"
        };

        public static string DomyslnaIkonaDlaNazwy(string? nazwa)
        {
            if (string.IsNullOrWhiteSpace(nazwa)) return "🏷️";
            string n = nazwa.Trim().ToLowerInvariant();

            if (n.Contains("jedzen") || n.Contains("zakup") || n.Contains("spożyw")) return "🛒";
            if (n.Contains("rachun") || n.Contains("dom") || n.Contains("czynsz") || n.Contains("mieszkan")) return "🏠";
            if (n.Contains("transp") || n.Contains("auto") || n.Contains("samoch") || n.Contains("paliw")) return "🚗";
            if (n.Contains("rozryw") || n.Contains("kino") || n.Contains("film")) return "🎬";
            if (n.Contains("wynagrodz") || n.Contains("pensj") || n.Contains("wypłat") || n.Contains("przych")) return "💰";
            if (n.Contains("zdrow") || n.Contains("lek") || n.Contains("apte")) return "💊";
            if (n.Contains("ubran") || n.Contains("odzież") || n.Contains("buty")) return "👗";
            if (n.Contains("edukac") || n.Contains("szkoł") || n.Contains("kurs") || n.Contains("studia")) return "🎓";
            if (n.Contains("telefon") || n.Contains("internet") || n.Contains("abonam")) return "📱";
            if (n.Contains("prąd") || n.Contains("gaz") || n.Contains("woda") || n.Contains("media")) return "💡";
            if (n.Contains("oszczęd") || n.Contains("bank") || n.Contains("lokata")) return "🏦";
            if (n.Contains("restaur") || n.Contains("kaw")) return "☕";
            if (n.Contains("podróż") || n.Contains("wakacj")) return "✈️";
            if (n.Contains("sport") || n.Contains("siłown")) return "🏋️";
            if (n.Contains("zwierz") || n.Contains("pies") || n.Contains("kot")) return "🐾";
            if (n.Contains("prezent")) return "🎁";

            return "🏷️";
        }
    }

    public class KategoriaBudzetu : INotifyPropertyChanged
    {
        public Guid Id { get; set; } = Guid.NewGuid();

        private string _name = string.Empty;
        public string Name
        {
            get => _name;
            set
            {
                _name = value;
                OnPropertyChanged();
                OnPropertyChanged(nameof(DisplayName));
            }
        }

        private string _icon = "🏷️";
        public string Icon
        {
            get => _icon;
            set
            {
                _icon = string.IsNullOrWhiteSpace(value) ? "🏷️" : value;
                OnPropertyChanged();
                OnPropertyChanged(nameof(DisplayName));
            }
        }

        private TypTransakcji _type = TypTransakcji.Wydatek;
        public TypTransakcji Type
        {
            get => _type;
            set
            {
                if (_type == value) return;
                _type = value;
                OnPropertyChanged();
                OnPropertyChanged(nameof(IsIncomeCategory));
                OnPropertyChanged(nameof(IsExpenseCategory));
                OnPropertyChanged(nameof(TypeLabel));
            }
        }

        [JsonIgnore]
        public bool IsIncomeCategory => Type == TypTransakcji.Przychod;

        [JsonIgnore]
        public bool IsExpenseCategory => Type == TypTransakcji.Wydatek;

        [JsonIgnore]
        public string TypeLabel => Type == TypTransakcji.Przychod ? "Przychód" : "Wydatek";

        private decimal _monthlyLimit;
        public decimal MonthlyLimit
        {
            get => _monthlyLimit;
            set { _monthlyLimit = value; OnPropertyChanged(); }
        }

        private string _headerColor = "#D8CEF0";
        public string HeaderColor
        {
            get => _headerColor;
            set
            {
                _headerColor = string.IsNullOrWhiteSpace(value) ? "#D8CEF0" : value;
                OnPropertyChanged();
            }
        }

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

        public int CardOrder { get; set; }

        [JsonIgnore]
        public string DisplayName => string.IsNullOrWhiteSpace(Icon) ? Name : $"{Icon} {Name}";

        public event PropertyChangedEventHandler? PropertyChanged;
        protected void OnPropertyChanged([CallerMemberName] string? prop = null) =>
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(prop));
    }

    public class Transakcja
    {
        public Guid Id { get; set; } = Guid.NewGuid();
        public Guid CategoryId { get; set; }
        public string CategoryName { get; set; } = string.Empty;
        public Guid? ProfileId { get; set; }
        public string ProfileName { get; set; } = string.Empty;
        public string Title { get; set; } = string.Empty;
        public decimal Amount { get; set; }
        public DateTime Date { get; set; } = DateTime.Today;
        public TypTransakcji Type { get; set; } = TypTransakcji.Wydatek;
        public bool IsRecurring { get; set; }
        public CzestotliwoscCyklicznosci RecurrenceInterval { get; set; } = CzestotliwoscCyklicznosci.CoMiesiac;

        // Opcjonalna data końcowa (włącznie) dla serii cyklicznej — pozwala dzielić serię bez zmiany przeszłości
        public DateTime? RecurrenceEndDate { get; set; }

        // Lista dat wystąpień w formacie "yyyy-MM-dd", które zostały wykluczone (np. nadpisane jednorazową edycją)
        public HashSet<string> ExcludedDates { get; set; } = new();

        // Lista konkretnych dat wystąpień w formacie "yyyy-MM-dd", które zostały opłacone
        public HashSet<string> PaidDates { get; set; } = new();
    }

    public class WidokTransakcji : INotifyPropertyChanged
    {
        private readonly string _occurrenceKey;
        private readonly Action? _onPaidChanged;
        private readonly string _resolvedCategoryIcon;
        private readonly string _resolvedCategoryName;
        private readonly string _resolvedProfileName;

        public Transakcja Source { get; }
        public DateTime Date { get; }

        public WidokTransakcji(
            Transakcja source,
            DateTime displayDate,
            Action? onPaidChanged = null,
            string? categoryIcon = null,
            string? resolvedCategoryName = null,
            string? resolvedProfileName = null)
        {
            Source = source;
            Date = displayDate;
            _occurrenceKey = displayDate.ToString("yyyy-MM-dd");
            _onPaidChanged = onPaidChanged;
            _resolvedCategoryIcon = string.IsNullOrWhiteSpace(categoryIcon)
                ? IkonyKategorii.DomyslnaIkonaDlaNazwy(resolvedCategoryName ?? source.CategoryName)
                : categoryIcon!;
            _resolvedCategoryName = !string.IsNullOrWhiteSpace(resolvedCategoryName)
                ? resolvedCategoryName!
                : source.CategoryName;
            _resolvedProfileName = !string.IsNullOrWhiteSpace(resolvedProfileName)
                ? resolvedProfileName!
                : (!string.IsNullOrWhiteSpace(source.ProfileName) ? source.ProfileName : "Wspólne");
        }

        public Guid Id => Source.Id;
        public Guid CategoryId => Source.CategoryId;
        public string CategoryIcon => _resolvedCategoryIcon;
        public string CategoryName => _resolvedCategoryName;
        public string CategoryDisplay => $"{CategoryIcon} {CategoryName}";
        public Guid? ProfileId => Source.ProfileId;
        public string ProfileDisplayName => _resolvedProfileName;
        public string Title => Source.Title;
        public string TitleDisplay => Source.Title;
        public decimal Amount => Source.Amount;
        public string SignedAmountText => Source.Type == TypTransakcji.Przychod
            ? $"+{Source.Amount:N2} zł"
            : $"-{Source.Amount:N2} zł";
        public bool IsIncome => Source.Type == TypTransakcji.Przychod;
        public TypTransakcji Type => Source.Type;
        public bool IsRecurring => Source.IsRecurring;
        public string RecurrenceColumnText
        {
            get
            {
                if (!Source.IsRecurring) return "Nie";
                return Source.RecurrenceInterval switch
                {
                    CzestotliwoscCyklicznosci.Codziennie => "Codziennie",
                    CzestotliwoscCyklicznosci.CoTydzien => "Co tydzień",
                    CzestotliwoscCyklicznosci.CoDwaTygodnie => "Co 2 tyg.",
                    CzestotliwoscCyklicznosci.CoMiesiac => "Co miesiąc",
                    CzestotliwoscCyklicznosci.CoKwartal => "Co kwartał",
                    CzestotliwoscCyklicznosci.CoRok => "Co roku",
                    _ => "Tak"
                };
            }
        }
        public string TypeLabel => Source.Type == TypTransakcji.Przychod ? "Przychód" : "Wydatek";

        public bool IsPaid
        {
            get => Source.PaidDates.Contains(_occurrenceKey);
            set
            {
                bool changed = value
                    ? Source.PaidDates.Add(_occurrenceKey)
                    : Source.PaidDates.Remove(_occurrenceKey);

                if (changed)
                {
                    OnPropertyChanged();
                    _onPaidChanged?.Invoke();
                }
            }
        }

        public event PropertyChangedEventHandler? PropertyChanged;
        protected void OnPropertyChanged([CallerMemberName] string? prop = null) =>
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(prop));
    }

    public class PrzypomnienieItem
    {
        public string ReminderKey { get; set; } = string.Empty;
        public string Message { get; set; } = string.Empty;
        public bool IsOverdue { get; set; }
        public string BackgroundHex { get; set; } = "#FEF3C7";
        public string BorderHex { get; set; } = "#F59E0B";
        public string TextHex { get; set; } = "#92400E";
        public bool CanMarkAsPaid => SourceTransaction != null && !string.IsNullOrEmpty(OccurrenceKey);
        public Transakcja? SourceTransaction { get; set; }
        public string OccurrenceKey { get; set; } = string.Empty;
    }

    public class PodsumowanieKategorii
    {
        public string CategoryIcon { get; set; } = "🏷️";
        public string CategoryName { get; set; } = string.Empty;
        public string CategoryDisplay => string.IsNullOrWhiteSpace(CategoryIcon) ? CategoryName : $"{CategoryIcon} {CategoryName}";
        public decimal PlannedLimit { get; set; }
        public decimal ActualSpent { get; set; }
        public double SharePercent { get; set; }

        public string PlannedLimitText => PlannedLimit > 0 ? $"{PlannedLimit:N2} zł" : "Brak limitu";
        public string ActualSpentText => $"{ActualSpent:N2} zł";
        public string SharePercentText => $"{SharePercent:0.#}%";
    }

    public class KafelekKategorii
    {
        public Guid CategoryId { get; set; }
        public string HeaderTitle { get; set; } = string.Empty;
        public string HeaderColor { get; set; } = "#D8CEF0";
        public string TotalAmountText { get; set; } = "0,00 zł";
        public ObservableCollection<WidokTransakcji> Transactions { get; set; } = new();
    }

    public class KafelekKategoriiWidok : INotifyPropertyChanged
    {
        public KategoriaBudzetu Category { get; set; } = null!;
        public string Icon => Category.Icon;
        public string Name => Category.Name;
        public string HeaderColor => Category.HeaderColor;
        public string TypeBadgeText => Category.IsIncomeCategory ? "💰 Przychód" : "💸 Wydatek";
        public string LimitText => Category.IsIncomeCategory
            ? "Kategoria przychodów"
            : (Category.MonthlyLimit > 0 ? $"Limit: {Category.MonthlyLimit:N2} zł" : "Brak limitu");
        public string SpentAndLimitText { get; set; } = string.Empty;
        public string VisibilitySummaryText =>
            Category.ShowAsSeparateCard ? "Panel + Osobny kafelek"
            : (Category.IsVisibleInSummary ? "Widoczna w podsumowaniu" : "Ukryta w podsumowaniu");

        private bool _isSelected;
        public bool IsSelected
        {
            get => _isSelected;
            set
            {
                if (_isSelected == value) return;
                _isSelected = value;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(IsSelected)));
            }
        }

        public event PropertyChangedEventHandler? PropertyChanged;
    }
}