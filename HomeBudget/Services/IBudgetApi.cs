using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using HomeBudget.Models;

namespace HomeBudget.Services
{
    public enum RecurringEditScope
    {
        SingleOccurrence,
        FromOccurrenceForward
    }

    public class TransactionDraft
    {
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
    }

    public class MonthlyBudgetSnapshot
    {
        public DateTime MonthFirstDay { get; init; }
        public List<WidokTransakcji> MonthlyTransactions { get; init; } = new();
        public List<WidokTransakcji> RecentTransactions { get; init; } = new();
        public List<WidokTransakcji> RecurringExpenses { get; init; } = new();
        public List<PodsumowanieKategorii> CategorySummaries { get; init; } = new();
        public List<PodsumowanieKategorii> IncomeCategorySummaries { get; init; } = new();
        public List<KafelekKategorii> CategoryCards { get; init; } = new();
        public List<KafelekKategoriiWidok> CategoryTiles { get; init; } = new();
        public decimal TotalIncome { get; init; }
        public decimal TotalExpenses { get; init; }
        public decimal RemainingBudget => TotalIncome - TotalExpenses;
        public decimal RecurringTotal { get; init; }
        public double SpentRatio => TotalIncome > 0
            ? (double)(TotalExpenses / TotalIncome)
            : (TotalExpenses > 0 ? 1.0 : 0.0);
    }

    public class BarChartEntry
    {
        public string Label { get; init; } = string.Empty;
        public string TooltipTitle { get; init; } = string.Empty;
        public decimal Income { get; init; }
        public decimal Expenses { get; init; }
        public decimal Balance => Income - Expenses;
    }

    public class ChartComparisonSnapshot
    {
        public string PeriodTitle { get; init; } = string.Empty;
        public string PeriodSubtitle { get; init; } = string.Empty;
        public bool IsYearly { get; init; }
        public decimal TotalIncome { get; init; }
        public decimal TotalExpenses { get; init; }
        public decimal Balance => TotalIncome - TotalExpenses;
        public List<BarChartEntry> Entries { get; init; } = new();
    }

    public enum ImportFileKind
    {
        Invalid,
        SingleHousehold,
        FullDatabase
    }

    public class ImportPreview
    {
        public ImportFileKind Kind { get; init; }
        public string FileName { get; init; } = string.Empty;
        public string? ErrorMessage { get; init; }
        public Gospodarstwo? SingleHousehold { get; init; }
        public List<Gospodarstwo>? DatabaseHouseholds { get; init; }
    }

    /// <summary>
    /// Wewnętrzne szybkie API danych aplikacji HomeBudget.
    /// Jedna centralna warstwa odczytu (z cache i indeksowaniem w pamięci) oraz zapisu,
    /// z której korzystają wszystkie strony, okna modalne i ViewModele.
    /// </summary>
    public interface IBudgetApi
    {
        event EventHandler? DataChanged;

        // --- Baza danych i import/eksport ---
        string DatabasePath { get; }
        string GetHouseholdFilePath(Gospodarstwo household);
        void ChangeDatabasePath(string newPath);
        void ResetDatabasePath();
        string ExportHouseholdToJson(Gospodarstwo household);
        ImportPreview InspectJsonImport(string filePath);
        void ApplySingleHouseholdImport(Gospodarstwo targetHousehold, Gospodarstwo importedData);
        void ApplyFullDatabaseImport(IEnumerable<Gospodarstwo> importedHouseholds);

        // --- Gospodarstwa ---
        ObservableCollection<Gospodarstwo> GetHouseholds();
        bool HouseholdNameExists(string name, Gospodarstwo? excluded = null);
        Gospodarstwo CreateHousehold(
            string name,
            string password,
            string logoIcon,
            string logoColor,
            string? logoImageBase64,
            string? firstMemberName);
        void UpdateHousehold(
            Gospodarstwo household,
            string newName,
            string logoIcon,
            string logoColor,
            string? logoImageBase64,
            string? newPassword);
        void DeleteHousehold(Gospodarstwo household);

        // --- Szybki odczyt (cache + indeksy w pamięci) ---
        void EnsureDefaultCategories(Gospodarstwo household);
        MonthlyBudgetSnapshot GetMonthlyBudget(Gospodarstwo household, DateTime monthFirstDay, Action? onPaidChanged = null);
        ChartComparisonSnapshot GetYearlyIncomeExpenseChart(Gospodarstwo household, int year);
        ChartComparisonSnapshot GetMonthlyIncomeExpenseChart(Gospodarstwo household, DateTime monthFirstDay);
        IReadOnlyList<int> GetAvailableYears(Gospodarstwo household);
        List<PrzypomnienieItem> GetReminders(
            Gospodarstwo household,
            DateTime selectedMonth,
            ISet<string> sessionDismissed,
            string selectedMonthTitle);
        IReadOnlyList<KategoriaBudzetu> GetCategories(Gospodarstwo household);
        IReadOnlyList<KategoriaBudzetu> GetCategoriesByType(Gospodarstwo household, TypTransakcji type);
        IReadOnlyList<ProfilDomownika> GetMembers(Gospodarstwo household);

        // --- Transakcje i operacje cykliczne ---
        Transakcja AddTransaction(Gospodarstwo household, TransactionDraft draft);
        (Transakcja Saved, string StatusMessage) UpdateTransaction(
            Gospodarstwo household,
            Transakcja existing,
            TransactionDraft draft,
            DateTime? occurrenceDate = null,
            RecurringEditScope scope = RecurringEditScope.SingleOccurrence);
        void DeleteTransaction(Gospodarstwo household, Transakcja transaction);
        void SetOccurrencePaid(Gospodarstwo household, Transakcja transaction, string occurrenceKey, bool isPaid);

        // --- Kategorie ---
        KategoriaBudzetu SaveCategory(
            Gospodarstwo household,
            KategoriaBudzetu? existing,
            string name,
            string icon,
            string color,
            decimal monthlyLimit,
            bool isVisibleInSummary,
            bool showAsSeparateCard,
            TypTransakcji type = TypTransakcji.Wydatek);
        void SetCategoryLimit(Gospodarstwo household, KategoriaBudzetu category, decimal limit);
        void SaveCategoriesVisibility(Gospodarstwo household);
        KategoriaBudzetu? ReorderCategoryCard(Gospodarstwo household, Guid sourceCategoryId, Guid targetCategoryId);
        void DeleteCategory(Gospodarstwo household, KategoriaBudzetu category);

        // --- Członkowie gospodarstwa (Profile) ---
        ProfilDomownika SaveMember(
            Gospodarstwo household,
            ProfilDomownika? existing,
            string name,
            string color,
            string icon);
        void DeleteMember(Gospodarstwo household, ProfilDomownika member);

        // --- Ustawienia powiadomień ---
        void UpdateNotificationSettings(Gospodarstwo household, Action<UstawieniaPowiadomien> updateAction);
        void DismissReminder(Gospodarstwo household, string reminderKey);
        void ResetDismissedReminders(Gospodarstwo household);
        (string BackgroundHex, string BorderHex, string TextHex) GetAlertPalette(string accentHex, bool isCritical);
    }
}
