using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Windows.Media;
using HomeBudget.Models;

namespace HomeBudget.Services
{
    public sealed class BudgetApiService : IBudgetApi
    {
        private static readonly CultureInfo PlCulture = new("pl-PL");
        private static readonly JsonSerializerOptions PrettyJsonOptions = new() { WriteIndented = true };

        private sealed class HouseholdCache
        {
            public Dictionary<Guid, KategoriaBudzetu> CategoriesById { get; } = new();
            public Dictionary<Guid, ProfilDomownika> MembersById { get; } = new();
            public Dictionary<(int Year, int Month), MonthlyBudgetSnapshot> MonthlySnapshots { get; } = new();
            public Dictionary<int, ChartComparisonSnapshot> YearlyCharts { get; } = new();
            public Dictionary<(int Year, int Month), ChartComparisonSnapshot> MonthlyCharts { get; } = new();
        }

        private readonly Dictionary<Gospodarstwo, HouseholdCache> _cacheByHousehold = new();

        public event EventHandler? DataChanged;

        public string DatabasePath => BazaDanych.KatalogBazy;

        public string GetHouseholdFilePath(Gospodarstwo household) =>
            BazaDanych.PobierzSciezkePliku(household);

        private HouseholdCache GetOrBuildIndex(Gospodarstwo household)
        {
            if (!_cacheByHousehold.TryGetValue(household, out var cache))
            {
                cache = new HouseholdCache();
                RebuildIndexes(household, cache);
                _cacheByHousehold[household] = cache;
            }
            return cache;
        }

        private static void RebuildIndexes(Gospodarstwo household, HouseholdCache cache)
        {
            cache.CategoriesById.Clear();
            foreach (var kat in household.Kategorie)
            {
                cache.CategoriesById[kat.Id] = kat;
            }

            cache.MembersById.Clear();
            foreach (var prof in household.Profile)
            {
                cache.MembersById[prof.Id] = prof;
            }
        }

        private void InvalidateHouseholdCache(Gospodarstwo? household = null)
        {
            if (household == null)
            {
                _cacheByHousehold.Clear();
            }
            else
            {
                _cacheByHousehold.Remove(household);
            }
        }

        private void CommitAndNotify(Gospodarstwo? household = null)
        {
            InvalidateHouseholdCache(household);
            if (household != null)
                BazaDanych.ZapiszGospodarstwo(household);
            else
                BazaDanych.ZapiszWszystkie();
            DataChanged?.Invoke(this, EventArgs.Empty);
        }

        // ============================================================
        // BAZA DANYCH I IMPORT / EKSPORT
        // ============================================================

        public void ChangeDatabasePath(string newPath)
        {
            BazaDanych.ZmienKatalogBazy(newPath);
            DataChanged?.Invoke(this, EventArgs.Empty);
        }

        public void ResetDatabasePath()
        {
            BazaDanych.PrzywrocDomyslnyKatalog();
            DataChanged?.Invoke(this, EventArgs.Empty);
        }

        public string ExportHouseholdToJson(Gospodarstwo household)
        {
            return JsonSerializer.Serialize(household, PrettyJsonOptions);
        }

        public ImportPreview InspectJsonImport(string filePath)
        {
            string fileName = Path.GetFileName(filePath);
            try
            {
                string raw = File.ReadAllText(filePath).Trim();
                if (raw.StartsWith("["))
                {
                    var lista = JsonSerializer.Deserialize<List<Gospodarstwo>>(raw);
                    if (lista == null || lista.Count == 0)
                    {
                        return new ImportPreview
                        {
                            Kind = ImportFileKind.Invalid,
                            FileName = fileName,
                            ErrorMessage = "Wybrany plik nie zawiera żadnych gospodarstw."
                        };
                    }

                    return new ImportPreview
                    {
                        Kind = ImportFileKind.FullDatabase,
                        FileName = fileName,
                        DatabaseHouseholds = lista
                    };
                }

                var imported = JsonSerializer.Deserialize<Gospodarstwo>(raw);
                if (imported == null)
                {
                    return new ImportPreview
                    {
                        Kind = ImportFileKind.Invalid,
                        FileName = fileName,
                        ErrorMessage = "Nie udało się odczytać danych gospodarstwa z wybranego pliku JSON."
                    };
                }

                imported.Kategorie ??= new List<KategoriaBudzetu>();
                imported.Transakcje ??= new List<Transakcja>();
                imported.Profile ??= new ObservableCollection<ProfilDomownika>();
                imported.Ustawienia ??= new UstawieniaPowiadomien();
                imported.Ustawienia.ZamknieteTrwale ??= new HashSet<string>();

                return new ImportPreview
                {
                    Kind = ImportFileKind.SingleHousehold,
                    FileName = fileName,
                    SingleHousehold = imported
                };
            }
            catch (Exception ex)
            {
                return new ImportPreview
                {
                    Kind = ImportFileKind.Invalid,
                    FileName = fileName,
                    ErrorMessage = $"Błąd podczas wczytywania pliku JSON:\n{ex.Message}"
                };
            }
        }

        public void ApplySingleHouseholdImport(Gospodarstwo targetHousehold, Gospodarstwo importedData)
        {
            foreach (var kat in importedData.Kategorie)
            {
                if (string.IsNullOrWhiteSpace(kat.Icon))
                    kat.Icon = IkonyKategorii.DomyslnaIkonaDlaNazwy(kat.Name);
            }

            targetHousehold.Kategorie.Clear();
            targetHousehold.Kategorie.AddRange(importedData.Kategorie);

            targetHousehold.Transakcje.Clear();
            targetHousehold.Transakcje.AddRange(importedData.Transakcje);

            targetHousehold.Profile.Clear();
            foreach (var p in importedData.Profile)
                targetHousehold.Profile.Add(p);

            targetHousehold.Ustawienia = importedData.Ustawienia ?? new UstawieniaPowiadomien();
            targetHousehold.Ustawienia.ZamknieteTrwale ??= new HashSet<string>();

            if (!string.IsNullOrWhiteSpace(importedData.LogoIkona) || !string.IsNullOrWhiteSpace(importedData.LogoObrazekBase64))
            {
                targetHousehold.LogoIkona = importedData.LogoIkona;
                targetHousehold.LogoKolor = importedData.LogoKolor;
                targetHousehold.LogoObrazekBase64 = importedData.LogoObrazekBase64;
            }

            EnsureDefaultCategories(targetHousehold);
            CommitAndNotify(targetHousehold);
        }

        public void ApplyFullDatabaseImport(IEnumerable<Gospodarstwo> importedHouseholds)
        {
            InvalidateHouseholdCache(null);
            BazaDanych.ZastapWszystkieGospodarstwa(importedHouseholds);
            DataChanged?.Invoke(this, EventArgs.Empty);
        }

        // ============================================================
        // GOSPODARSTWA
        // ============================================================

        public ObservableCollection<Gospodarstwo> GetHouseholds() => BazaDanych.Gospodarstwa;

        public bool HouseholdNameExists(string name, Gospodarstwo? excluded = null) =>
            BazaDanych.CzyNazwaIstnieje(name, excluded);

        public Gospodarstwo CreateHousehold(
            string name,
            string password,
            string logoIcon,
            string logoColor,
            string? logoImageBase64,
            string? firstMemberName)
        {
            var nowe = new Gospodarstwo
            {
                Nazwa = name.Trim(),
                HasloHash = HasloHelper.Hash(password),
                LogoIkona = logoIcon,
                LogoKolor = logoColor,
                LogoObrazekBase64 = logoImageBase64
            };

            string member = firstMemberName?.Trim() ?? string.Empty;
            if (!string.IsNullOrEmpty(member))
            {
                nowe.Profile.Add(new ProfilDomownika
                {
                    Nazwa = member,
                    Kolor = ProfilDomownika.DostepneKolory[0]
                });
            }

            BazaDanych.Gospodarstwa.Add(nowe);
            CommitAndNotify(nowe);
            return nowe;
        }

        public void UpdateHousehold(
            Gospodarstwo household,
            string newName,
            string logoIcon,
            string logoColor,
            string? logoImageBase64,
            string? newPassword)
        {
            household.Nazwa = newName.Trim();
            household.LogoIkona = logoIcon;
            household.LogoKolor = logoColor;
            household.LogoObrazekBase64 = logoImageBase64;

            if (!string.IsNullOrEmpty(newPassword))
            {
                household.UstawHaslo(newPassword);
            }

            CommitAndNotify(household);
        }

        public void DeleteHousehold(Gospodarstwo household)
        {
            InvalidateHouseholdCache(household);
            BazaDanych.UsunGospodarstwo(household);
            DataChanged?.Invoke(this, EventArgs.Empty);
        }

        // ============================================================
        // SZYBKI ODCZYT Z CACHE I INDEKSOWANIEM
        // ============================================================

        public void EnsureDefaultCategories(Gospodarstwo household)
        {
            household.Ustawienia ??= new UstawieniaPowiadomien();
            household.Ustawienia.ZamknieteTrwale ??= new HashSet<string>();

            if (household.Kategorie.Count == 0)
            {
                household.Kategorie.AddRange(new[]
                {
                    new KategoriaBudzetu { Name = "Jedzenie i zakupy", Icon = "🛒", Type = TypTransakcji.Wydatek, MonthlyLimit = 1500, HeaderColor = "#F49AB8", CardOrder = 0 },
                    new KategoriaBudzetu { Name = "Rachunki i dom", Icon = "🏠", Type = TypTransakcji.Wydatek, MonthlyLimit = 2000, HeaderColor = "#8FD3C7", CardOrder = 1 },
                    new KategoriaBudzetu { Name = "Transport", Icon = "🚗", Type = TypTransakcji.Wydatek, MonthlyLimit = 500, HeaderColor = "#D8CEF0", CardOrder = 2 },
                    new KategoriaBudzetu { Name = "Rozrywka", Icon = "🎬", Type = TypTransakcji.Wydatek, MonthlyLimit = 400, HeaderColor = "#FDE68A", CardOrder = 3 },
                    new KategoriaBudzetu { Name = "Wynagrodzenie", Icon = "💰", Type = TypTransakcji.Przychod, MonthlyLimit = 0, HeaderColor = "#BFDBFE", CardOrder = 4 }
                });
                CommitAndNotify(household);
                return;
            }

            bool allZeroOrder = household.Kategorie.Count > 1 && household.Kategorie.All(k => k.CardOrder == 0);
            bool hasAnyIncomeCategory = household.Kategorie.Any(k => k.Type == TypTransakcji.Przychod);
            bool migrated = false;

            for (int i = 0; i < household.Kategorie.Count; i++)
            {
                var kat = household.Kategorie[i];
                if (string.IsNullOrWhiteSpace(kat.Icon))
                    kat.Icon = IkonyKategorii.DomyslnaIkonaDlaNazwy(kat.Name);
                if (allZeroOrder)
                    kat.CardOrder = i;

                if (!hasAnyIncomeCategory)
                {
                    string n = kat.Name.Trim().ToLowerInvariant();
                    if (n.Contains("wynagrodz") || n.Contains("przych") || n.Contains("pensj") || n.Contains("wypłat"))
                    {
                        kat.Type = TypTransakcji.Przychod;
                        kat.MonthlyLimit = 0;
                        migrated = true;
                    }
                }
            }

            if (migrated)
            {
                CommitAndNotify(household);
            }
        }

        public IReadOnlyList<KategoriaBudzetu> GetCategories(Gospodarstwo household) => household.Kategorie;

        public IReadOnlyList<KategoriaBudzetu> GetCategoriesByType(Gospodarstwo household, TypTransakcji type) =>
            household.Kategorie.Where(c => c.Type == type).ToList();

        public IReadOnlyList<ProfilDomownika> GetMembers(Gospodarstwo household) => household.Profile;

        public MonthlyBudgetSnapshot GetMonthlyBudget(Gospodarstwo household, DateTime monthFirstDay, Action? onPaidChanged = null)
        {
            var normalizedMonth = new DateTime(monthFirstDay.Year, monthFirstDay.Month, 1);
            var key = (normalizedMonth.Year, normalizedMonth.Month);
            var cache = GetOrBuildIndex(household);

            if (cache.MonthlySnapshots.TryGetValue(key, out var cached))
            {
                return cached;
            }

            Action wrappedPaidChanged = () =>
            {
                InvalidateHouseholdCache(household);
                BazaDanych.ZapiszGospodarstwo(household);
                onPaidChanged?.Invoke();
            };

            var monthTransactions = ComputeTransactionsForMonth(household, cache, normalizedMonth, wrappedPaidChanged);
            var recurringExpenses = new List<WidokTransakcji>();

            decimal totalIncome = 0m;
            decimal totalExpenses = 0m;
            decimal recurringTotal = 0m;
            var spentByCategory = new Dictionary<Guid, decimal>();
            var incomeByCategory = new Dictionary<Guid, decimal>();
            var txByCategory = new Dictionary<Guid, List<WidokTransakcji>>();

            foreach (var tx in monthTransactions)
            {
                if (tx.Type == TypTransakcji.Przychod)
                {
                    totalIncome += tx.Amount;
                    incomeByCategory.TryGetValue(tx.CategoryId, out decimal currentIncome);
                    incomeByCategory[tx.CategoryId] = currentIncome + tx.Amount;
                }
                else
                {
                    totalExpenses += tx.Amount;
                    spentByCategory.TryGetValue(tx.CategoryId, out decimal currentSpent);
                    spentByCategory[tx.CategoryId] = currentSpent + tx.Amount;

                    if (tx.IsRecurring)
                    {
                        recurringExpenses.Add(tx);
                        recurringTotal += tx.Amount;
                    }
                }

                if (!txByCategory.TryGetValue(tx.CategoryId, out var catList))
                {
                    catList = new List<WidokTransakcji>();
                    txByCategory[tx.CategoryId] = catList;
                }
                catList.Add(tx);
            }

            // Podsumowanie kategorii WYDATKÓW (bez kategorii przychodów takich jak Wynagrodzenie)
            var expenseSummaries = new List<PodsumowanieKategorii>();
            foreach (var cat in household.Kategorie.Where(c => c.IsVisibleInSummary && c.Type == TypTransakcji.Wydatek))
            {
                spentByCategory.TryGetValue(cat.Id, out decimal spent);
                double share = totalExpenses > 0 ? (double)(spent / totalExpenses) * 100.0 : 0.0;
                expenseSummaries.Add(new PodsumowanieKategorii
                {
                    CategoryIcon = cat.Icon,
                    CategoryName = cat.Name,
                    PlannedLimit = cat.MonthlyLimit,
                    ActualSpent = spent,
                    SharePercent = share
                });
            }

            var orderedExpenseSummaries = expenseSummaries
                .OrderByDescending(s => s.PlannedLimit)
                .ThenByDescending(s => s.ActualSpent)
                .ThenBy(s => s.CategoryName, StringComparer.CurrentCultureIgnoreCase)
                .ToList();

            // Podsumowanie kategorii PRZYCHODÓW (np. Wynagrodzenie)
            var incomeSummaries = new List<PodsumowanieKategorii>();
            foreach (var cat in household.Kategorie.Where(c => c.IsVisibleInSummary && c.Type == TypTransakcji.Przychod))
            {
                incomeByCategory.TryGetValue(cat.Id, out decimal income);
                double share = totalIncome > 0 ? (double)(income / totalIncome) * 100.0 : 0.0;
                incomeSummaries.Add(new PodsumowanieKategorii
                {
                    CategoryIcon = cat.Icon,
                    CategoryName = cat.Name,
                    PlannedLimit = 0,
                    ActualSpent = income,
                    SharePercent = share
                });
            }

            var orderedIncomeSummaries = incomeSummaries
                .OrderByDescending(s => s.ActualSpent)
                .ThenBy(s => s.CategoryName, StringComparer.CurrentCultureIgnoreCase)
                .ToList();

            var categoryCards = new List<KafelekKategorii>();
            foreach (var cat in household.Kategorie.Where(c => c.ShowAsSeparateCard).OrderBy(c => c.CardOrder))
            {
                txByCategory.TryGetValue(cat.Id, out var catTx);
                catTx ??= new List<WidokTransakcji>();
                decimal netSum = catTx.Sum(t => t.Type == TypTransakcji.Przychod ? t.Amount : -t.Amount);

                categoryCards.Add(new KafelekKategorii
                {
                    CategoryId = cat.Id,
                    HeaderTitle = $"{cat.Icon} {cat.Name.ToUpper(PlCulture)}",
                    HeaderColor = cat.HeaderColor,
                    TotalAmountText = $"{netSum:N2} zł",
                    Transactions = new ObservableCollection<WidokTransakcji>(catTx)
                });
            }

            var categoryTiles = new List<KafelekKategoriiWidok>();
            foreach (var cat in household.Kategorie)
            {
                string summaryLine;
                if (cat.Type == TypTransakcji.Przychod)
                {
                    incomeByCategory.TryGetValue(cat.Id, out decimal income);
                    summaryLine = $"Przychód w tym mies.: {income:N2} zł";
                }
                else
                {
                    spentByCategory.TryGetValue(cat.Id, out decimal spent);
                    summaryLine = cat.MonthlyLimit > 0
                        ? $"W tym mies.: {spent:N2} / {cat.MonthlyLimit:N2} zł"
                        : $"W tym mies.: {spent:N2} zł (brak limitu)";
                }

                categoryTiles.Add(new KafelekKategoriiWidok
                {
                    Category = cat,
                    SpentAndLimitText = summaryLine
                });
            }

            var snapshot = new MonthlyBudgetSnapshot
            {
                MonthFirstDay = normalizedMonth,
                MonthlyTransactions = monthTransactions,
                RecentTransactions = new List<WidokTransakcji>(monthTransactions),
                RecurringExpenses = recurringExpenses,
                CategorySummaries = orderedExpenseSummaries,
                IncomeCategorySummaries = orderedIncomeSummaries,
                CategoryCards = categoryCards,
                CategoryTiles = categoryTiles,
                TotalIncome = totalIncome,
                TotalExpenses = totalExpenses,
                RecurringTotal = recurringTotal
            };

            cache.MonthlySnapshots[key] = snapshot;
            return snapshot;
        }

        private static readonly string[] ShortMonthNames =
        {
            "Sty", "Lut", "Mar", "Kwi", "Maj", "Cze",
            "Lip", "Sie", "Wrz", "Paź", "Lis", "Gru"
        };

        public IReadOnlyList<int> GetAvailableYears(Gospodarstwo household)
        {
            int currentYear = DateTime.Today.Year;
            int minYear = currentYear - 2;
            int maxYear = currentYear + 1;

            foreach (var tx in household.Transakcje)
            {
                if (tx.Date.Year < minYear) minYear = tx.Date.Year;
                if (tx.Date.Year > maxYear) maxYear = tx.Date.Year;
                if (tx.RecurrenceEndDate.HasValue && tx.RecurrenceEndDate.Value.Year > maxYear)
                    maxYear = tx.RecurrenceEndDate.Value.Year;
            }

            minYear = Math.Max(2000, minYear);
            maxYear = Math.Min(2100, maxYear);

            var years = new List<int>(maxYear - minYear + 1);
            for (int y = minYear; y <= maxYear; y++)
                years.Add(y);
            return years;
        }

        public ChartComparisonSnapshot GetYearlyIncomeExpenseChart(Gospodarstwo household, int year)
        {
            var cache = GetOrBuildIndex(household);
            if (cache.YearlyCharts.TryGetValue(year, out var cached))
            {
                return cached;
            }

            var entries = new List<BarChartEntry>(12);
            decimal totalIncome = 0m;
            decimal totalExpenses = 0m;

            for (int month = 1; month <= 12; month++)
            {
                var monthStart = new DateTime(year, month, 1);
                var monthEnd = monthStart.AddMonths(1).AddDays(-1);
                decimal monthIncome = 0m;
                decimal monthExpenses = 0m;

                if (cache.MonthlySnapshots.TryGetValue((year, month), out var snap))
                {
                    monthIncome = snap.TotalIncome;
                    monthExpenses = snap.TotalExpenses;
                }
                else
                {
                    foreach (var t in household.Transakcje)
                    {
                        int count = 0;
                        foreach (var _ in GetOccurrencesInMonth(t, monthStart, monthEnd))
                            count++;

                        if (count == 0) continue;

                        decimal amount = t.Amount * count;
                        if (t.Type == TypTransakcji.Przychod)
                            monthIncome += amount;
                        else
                            monthExpenses += amount;
                    }
                }

                totalIncome += monthIncome;
                totalExpenses += monthExpenses;

                string fullMonthName = PlCulture.TextInfo.ToTitleCase(monthStart.ToString("MMMM yyyy", PlCulture));
                entries.Add(new BarChartEntry
                {
                    Label = ShortMonthNames[month - 1],
                    TooltipTitle = fullMonthName,
                    Income = monthIncome,
                    Expenses = monthExpenses
                });
            }

            var chart = new ChartComparisonSnapshot
            {
                PeriodTitle = $"Rok {year}",
                PeriodSubtitle = $"01.01.{year} – 31.12.{year}",
                IsYearly = true,
                TotalIncome = totalIncome,
                TotalExpenses = totalExpenses,
                Entries = entries
            };

            cache.YearlyCharts[year] = chart;
            return chart;
        }

        public ChartComparisonSnapshot GetMonthlyIncomeExpenseChart(Gospodarstwo household, DateTime monthFirstDay)
        {
            var normalizedMonth = new DateTime(monthFirstDay.Year, monthFirstDay.Month, 1);
            var key = (normalizedMonth.Year, normalizedMonth.Month);
            var cache = GetOrBuildIndex(household);

            if (cache.MonthlyCharts.TryGetValue(key, out var cached))
            {
                return cached;
            }

            int daysInMonth = DateTime.DaysInMonth(normalizedMonth.Year, normalizedMonth.Month);
            var monthEnd = normalizedMonth.AddMonths(1).AddDays(-1);

            var dailyIncome = new decimal[daysInMonth + 1];
            var dailyExpenses = new decimal[daysInMonth + 1];
            decimal totalIncome = 0m;
            decimal totalExpenses = 0m;

            if (cache.MonthlySnapshots.TryGetValue(key, out var snap))
            {
                foreach (var tx in snap.MonthlyTransactions)
                {
                    int day = tx.Date.Day;
                    if (day < 1 || day > daysInMonth) continue;

                    if (tx.Type == TypTransakcji.Przychod)
                    {
                        dailyIncome[day] += tx.Amount;
                        totalIncome += tx.Amount;
                    }
                    else
                    {
                        dailyExpenses[day] += tx.Amount;
                        totalExpenses += tx.Amount;
                    }
                }
            }
            else
            {
                foreach (var t in household.Transakcje)
                {
                    foreach (var occDate in GetOccurrencesInMonth(t, normalizedMonth, monthEnd))
                    {
                        int day = occDate.Day;
                        if (day < 1 || day > daysInMonth) continue;

                        if (t.Type == TypTransakcji.Przychod)
                        {
                            dailyIncome[day] += t.Amount;
                            totalIncome += t.Amount;
                        }
                        else
                        {
                            dailyExpenses[day] += t.Amount;
                            totalExpenses += t.Amount;
                        }
                    }
                }
            }

            var entries = new List<BarChartEntry>(daysInMonth);
            for (int day = 1; day <= daysInMonth; day++)
            {
                var date = new DateTime(normalizedMonth.Year, normalizedMonth.Month, day);
                entries.Add(new BarChartEntry
                {
                    Label = day.ToString(CultureInfo.InvariantCulture),
                    TooltipTitle = date.ToString("dd.MM.yyyy (dddd)", PlCulture),
                    Income = dailyIncome[day],
                    Expenses = dailyExpenses[day]
                });
            }

            var chart = new ChartComparisonSnapshot
            {
                PeriodTitle = PlCulture.TextInfo.ToTitleCase(normalizedMonth.ToString("MMMM yyyy", PlCulture)),
                PeriodSubtitle = $"{normalizedMonth:dd.MM.yyyy} – {monthEnd:dd.MM.yyyy}",
                IsYearly = false,
                TotalIncome = totalIncome,
                TotalExpenses = totalExpenses,
                Entries = entries
            };

            cache.MonthlyCharts[key] = chart;
            return chart;
        }

        private static List<WidokTransakcji> ComputeTransactionsForMonth(
            Gospodarstwo household,
            HouseholdCache cache,
            DateTime monthStart,
            Action? onPaidChanged)
        {
            var monthEnd = monthStart.AddMonths(1).AddDays(-1);
            var result = new List<WidokTransakcji>();

            foreach (var t in household.Transakcje)
            {
                cache.CategoriesById.TryGetValue(t.CategoryId, out var kat);
                ProfilDomownika? prof = null;
                if (t.ProfileId.HasValue)
                    cache.MembersById.TryGetValue(t.ProfileId.Value, out prof);

                string resolvedCatIcon = kat?.Icon ?? IkonyKategorii.DomyslnaIkonaDlaNazwy(t.CategoryName);
                string resolvedCatName = kat?.Name ?? t.CategoryName;
                string resolvedProfileName = prof != null
                    ? prof.DisplayBadge
                    : (!string.IsNullOrWhiteSpace(t.ProfileName) ? $"👤 {t.ProfileName}" : "👥 Wspólne");

                foreach (var date in GetOccurrencesInMonth(t, monthStart, monthEnd))
                {
                    result.Add(new WidokTransakcji(
                        t,
                        date,
                        onPaidChanged,
                        resolvedCatIcon,
                        resolvedCatName,
                        resolvedProfileName));
                }
            }

            result.Sort((a, b) => b.Date.CompareTo(a.Date));
            return result;
        }

        private static IEnumerable<DateTime> GetOccurrencesInMonth(Transakcja t, DateTime monthStart, DateTime monthEnd)
        {
            DateTime start = t.Date.Date;

            if (!t.IsRecurring)
            {
                if (start >= monthStart && start <= monthEnd)
                    yield return start;
                yield break;
            }

            if (start > monthEnd)
                yield break;

            DateTime effectiveEnd = monthEnd;
            if (t.RecurrenceEndDate.HasValue)
            {
                DateTime endLimit = t.RecurrenceEndDate.Value.Date;
                if (endLimit < monthStart)
                    yield break;
                if (endLimit < effectiveEnd)
                    effectiveEnd = endLimit;
            }

            bool IsExcluded(DateTime dt) =>
                t.ExcludedDates != null && t.ExcludedDates.Contains(dt.ToString("yyyy-MM-dd"));

            switch (t.RecurrenceInterval)
            {
                case CzestotliwoscCyklicznosci.Codziennie:
                case CzestotliwoscCyklicznosci.CoTydzien:
                case CzestotliwoscCyklicznosci.CoDwaTygodnie:
                    {
                        int stepDays = t.RecurrenceInterval switch
                        {
                            CzestotliwoscCyklicznosci.Codziennie => 1,
                            CzestotliwoscCyklicznosci.CoTydzien => 7,
                            _ => 14
                        };

                        DateTime current = start;
                        if (current < monthStart)
                        {
                            int daysDiff = (monthStart - current).Days;
                            int steps = daysDiff / stepDays;
                            current = current.AddDays(steps * stepDays);
                            if (current < monthStart)
                                current = current.AddDays(stepDays);
                        }

                        while (current <= effectiveEnd)
                        {
                            if (!IsExcluded(current))
                                yield return current;
                            current = current.AddDays(stepDays);
                        }
                        break;
                    }

                case CzestotliwoscCyklicznosci.CoMiesiac:
                case CzestotliwoscCyklicznosci.CoKwartal:
                case CzestotliwoscCyklicznosci.CoRok:
                    {
                        int monthStep = t.RecurrenceInterval switch
                        {
                            CzestotliwoscCyklicznosci.CoMiesiac => 1,
                            CzestotliwoscCyklicznosci.CoKwartal => 3,
                            _ => 12
                        };

                        int monthsDiff = (monthStart.Year - start.Year) * 12 + (monthStart.Month - start.Month);
                        if (monthsDiff >= 0 && monthsDiff % monthStep == 0)
                        {
                            int day = Math.Min(start.Day, DateTime.DaysInMonth(monthStart.Year, monthStart.Month));
                            var occurrence = new DateTime(monthStart.Year, monthStart.Month, day);
                            if (occurrence <= effectiveEnd && !IsExcluded(occurrence))
                                yield return occurrence;
                        }
                        break;
                    }
            }
        }

        public List<PrzypomnienieItem> GetReminders(
            Gospodarstwo household,
            DateTime selectedMonth,
            ISet<string> sessionDismissed,
            string selectedMonthTitle)
        {
            household.Ustawienia ??= new UstawieniaPowiadomien();
            household.Ustawienia.ZamknieteTrwale ??= new HashSet<string>();

            var settings = household.Ustawienia;
            var snapshot = GetMonthlyBudget(household, selectedMonth);

            bool IsDismissed(string key) =>
                sessionDismissed.Contains(key) ||
                (settings.Tryb == TrybPowiadomien.RazDlaTerminu && settings.ZamknieteTrwale.Contains(key));

            var critPalette = GetAlertPalette(settings.KolorAlertuKrytycznego, isCritical: true);
            var warnPalette = GetAlertPalette(settings.KolorOstrzezenia, isCritical: false);

            PrzypomnienieItem MakeItem(string key, string message, bool isCritical, Transakcja? tx = null, string occKey = "")
            {
                var p = isCritical ? critPalette : warnPalette;
                return new PrzypomnienieItem
                {
                    ReminderKey = key,
                    Message = message,
                    IsOverdue = isCritical,
                    BackgroundHex = p.BackgroundHex,
                    BorderHex = p.BorderHex,
                    TextHex = p.TextHex,
                    SourceTransaction = tx,
                    OccurrenceKey = occKey
                };
            }

            var criticalList = new List<PrzypomnienieItem>();
            var warningList = new List<PrzypomnienieItem>();

            decimal budgetThreshold = Math.Clamp(settings.ProgOstrzezeniaBudzetuProcent, 10, 100) / 100m;
            decimal categoryThreshold = Math.Clamp(settings.ProgOstrzezeniaKategoriiProcent, 10, 100) / 100m;
            int daysAhead = Math.Clamp(settings.DniPrzedTerminem, 0, 30);

            string monthKey = selectedMonth.ToString("yyyy-MM");

            // 1. Budżet ogólny miesiąca
            if (snapshot.TotalIncome > 0)
            {
                decimal ratio = snapshot.TotalExpenses / snapshot.TotalIncome;
                if (snapshot.TotalExpenses > snapshot.TotalIncome)
                {
                    string key = $"BUDGET_OVER_{monthKey}";
                    if (!IsDismissed(key))
                    {
                        criticalList.Add(MakeItem(
                            key,
                            $"🚨 Przekroczono budżet miesięczny ({selectedMonthTitle}): wydatki ({snapshot.TotalExpenses:N2} zł) przekraczają przychody ({snapshot.TotalIncome:N2} zł) o {(snapshot.TotalExpenses - snapshot.TotalIncome):N2} zł.",
                            isCritical: true));
                    }
                }
                else if (ratio >= budgetThreshold)
                {
                    string key = $"BUDGET_NEAR_{monthKey}";
                    if (!IsDismissed(key))
                    {
                        warningList.Add(MakeItem(
                            key,
                            $"⚠️ Zbliżasz się do wyczerpania budżetu miesięcznego ({selectedMonthTitle}): wykorzystano {ratio * 100:0}% przychodów (próg {settings.ProgOstrzezeniaBudzetuProcent}% — pozostało {snapshot.RemainingBudget:N2} zł).",
                            isCritical: false));
                    }
                }
            }

            // 2. Limity kategorii
            var spentByCategory = snapshot.MonthlyTransactions
                .Where(t => t.Type == TypTransakcji.Wydatek)
                .GroupBy(t => t.CategoryId)
                .ToDictionary(g => g.Key, g => g.Sum(x => x.Amount));

            foreach (var cat in household.Kategorie.Where(c => c.Type == TypTransakcji.Wydatek && c.MonthlyLimit > 0))
            {
                spentByCategory.TryGetValue(cat.Id, out decimal catSpent);

                if (catSpent > cat.MonthlyLimit)
                {
                    string key = $"CAT_OVER_{cat.Id}_{monthKey}";
                    if (!IsDismissed(key))
                    {
                        criticalList.Add(MakeItem(
                            key,
                            $"🚨 Przekroczono limit kategorii {cat.DisplayName}: wydano {catSpent:N2} zł z {cat.MonthlyLimit:N2} zł (przekroczenie o {(catSpent - cat.MonthlyLimit):N2} zł).",
                            isCritical: true));
                    }
                }
                else if (catSpent / cat.MonthlyLimit >= categoryThreshold)
                {
                    string key = $"CAT_NEAR_{cat.Id}_{monthKey}";
                    if (!IsDismissed(key))
                    {
                        decimal pct = (catSpent / cat.MonthlyLimit) * 100m;
                        warningList.Add(MakeItem(
                            key,
                            $"⚠️ Zbliżasz się do limitu kategorii {cat.DisplayName}: wydano {catSpent:N2} zł z {cat.MonthlyLimit:N2} zł ({pct:0}% — pozostało {(cat.MonthlyLimit - catSpent):N2} zł).",
                            isCritical: false));
                    }
                }
            }

            // 3. Zaległe i nadchodzące opłaty cykliczne
            var today = DateTime.Today;
            var horizon = today.AddDays(daysAhead);
            var oldestScanMonth = new DateTime(today.Year, today.Month, 1).AddMonths(-12);
            var lastScanMonth = new DateTime(horizon.Year, horizon.Month, 1);

            var recurringExpenses = household.Transakcje
                .Where(t => t.Type == TypTransakcji.Wydatek && t.IsRecurring)
                .ToList();

            var overdueList = new List<PrzypomnienieItem>();
            var upcomingList = new List<PrzypomnienieItem>();

            if (recurringExpenses.Count > 0)
            {
                var earliestMonth = recurringExpenses
                    .Select(t => new DateTime(t.Date.Year, t.Date.Month, 1))
                    .Min();

                var cursor = earliestMonth < oldestScanMonth ? oldestScanMonth : earliestMonth;
                while (cursor <= lastScanMonth)
                {
                    var monthEnd = cursor.AddMonths(1).AddDays(-1);
                    foreach (var tx in recurringExpenses)
                    {
                        foreach (var occDate in GetOccurrencesInMonth(tx, cursor, monthEnd))
                        {
                            if (occDate.Date > horizon) continue;

                            string occKey = occDate.ToString("yyyy-MM-dd");
                            if (tx.PaidDates.Contains(occKey)) continue;

                            string reminderKey = $"{tx.Id}_{occKey}";
                            if (IsDismissed(reminderKey)) continue;

                            if (occDate.Date < today)
                            {
                                int daysLate = (today - occDate.Date).Days;
                                string lateText = daysLate == 1 ? "1 dzień temu" : $"{daysLate} dni temu";
                                overdueList.Add(MakeItem(
                                    reminderKey,
                                    $"⚠️ ZALEGŁA opłata cykliczna: „{tx.Title}” — termin minął {lateText} ({occDate:dd.MM.yyyy}, kwota {tx.Amount:N2} zł).",
                                    isCritical: true,
                                    tx: tx,
                                    occKey: occKey));
                            }
                            else
                            {
                                string whenText = occDate.Date == today ? "dzisiaj" : $"dnia {occDate:dd.MM.yyyy}";
                                upcomingList.Add(MakeItem(
                                    reminderKey,
                                    $"🔔 Nadchodząca opłata cykliczna: „{tx.Title}” — termin płatności {whenText} ({tx.Amount:N2} zł).",
                                    isCritical: false,
                                    tx: tx,
                                    occKey: occKey));
                            }
                        }
                    }

                    cursor = cursor.AddMonths(1);
                }
            }

            var result = new List<PrzypomnienieItem>(criticalList.Count + overdueList.Count + warningList.Count + upcomingList.Count);
            result.AddRange(criticalList);
            result.AddRange(overdueList.OrderBy(r => r.OccurrenceKey));
            result.AddRange(warningList);
            result.AddRange(upcomingList.OrderBy(r => r.OccurrenceKey));
            return result;
        }

        // ============================================================
        // TRANSAKCJE I OPERACJE CYKLICZNE
        // ============================================================

        public Transakcja AddTransaction(Gospodarstwo household, TransactionDraft draft)
        {
            var nowa = new Transakcja
            {
                CategoryId = draft.CategoryId,
                CategoryName = draft.CategoryName,
                ProfileId = draft.ProfileId,
                ProfileName = draft.ProfileName,
                Title = draft.Title.Trim(),
                Amount = draft.Amount,
                Date = draft.Date.Date,
                Type = draft.Type,
                IsRecurring = draft.IsRecurring,
                RecurrenceInterval = draft.RecurrenceInterval
            };

            household.Transakcje.Add(nowa);
            CommitAndNotify(household);
            return nowa;
        }

        public (Transakcja Saved, string StatusMessage) UpdateTransaction(
            Gospodarstwo household,
            Transakcja existing,
            TransactionDraft draft,
            DateTime? occurrenceDate = null,
            RecurringEditScope scope = RecurringEditScope.SingleOccurrence)
        {
            string title = draft.Title.Trim();
            DateTime selectedDate = draft.Date.Date;

            if (existing.IsRecurring)
            {
                DateTime occDate = (occurrenceDate ?? existing.Date).Date;
                string occKey = occDate.ToString("yyyy-MM-dd");

                if (scope == RecurringEditScope.SingleOccurrence)
                {
                    existing.ExcludedDates ??= new HashSet<string>();
                    existing.ExcludedDates.Add(occKey);

                    bool wasPaid = existing.PaidDates.Contains(occKey);
                    var singleOverride = new Transakcja
                    {
                        CategoryId = draft.CategoryId,
                        CategoryName = draft.CategoryName,
                        ProfileId = draft.ProfileId,
                        ProfileName = draft.ProfileName,
                        Title = title,
                        Amount = draft.Amount,
                        Date = selectedDate,
                        Type = draft.Type,
                        IsRecurring = false,
                        RecurrenceInterval = existing.RecurrenceInterval
                    };

                    if (wasPaid)
                    {
                        singleOverride.PaidDates.Add(selectedDate.ToString("yyyy-MM-dd"));
                    }

                    household.Transakcje.Add(singleOverride);
                    CommitAndNotify(household);
                    return (singleOverride, $"Zmieniono tylko wystąpienie z dnia {occDate:dd.MM.yyyy} dla „{title}” ({draft.Amount:N2} zł).");
                }

                // Zakres: od wybranego wystąpienia do przodu (przeszłe miesiące bez zmian)
                if (occDate <= existing.Date.Date)
                {
                    ApplyDraftToExisting(existing, draft);
                    CommitAndNotify(household);
                    return (existing, $"Zaktualizowano operację cykliczną „{title}” od dnia {selectedDate:dd.MM.yyyy} do przodu.");
                }

                DateTime? previousEndDate = existing.RecurrenceEndDate;
                existing.RecurrenceEndDate = occDate.AddDays(-1);

                var forwardSeries = new Transakcja
                {
                    CategoryId = draft.CategoryId,
                    CategoryName = draft.CategoryName,
                    ProfileId = draft.ProfileId,
                    ProfileName = draft.ProfileName,
                    Title = title,
                    Amount = draft.Amount,
                    Date = selectedDate,
                    Type = draft.Type,
                    IsRecurring = draft.IsRecurring,
                    RecurrenceInterval = draft.RecurrenceInterval,
                    RecurrenceEndDate = draft.IsRecurring ? previousEndDate : null
                };

                var movedPaid = existing.PaidDates
                    .Where(k => DateTime.TryParseExact(k, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var dt) && dt >= occDate)
                    .ToList();
                foreach (string k in movedPaid)
                {
                    existing.PaidDates.Remove(k);
                    forwardSeries.PaidDates.Add(k);
                }

                if (existing.ExcludedDates != null)
                {
                    var movedExcl = existing.ExcludedDates
                        .Where(k => DateTime.TryParseExact(k, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var dt) && dt >= occDate)
                        .ToList();
                    foreach (string k in movedExcl)
                    {
                        existing.ExcludedDates.Remove(k);
                        forwardSeries.ExcludedDates.Add(k);
                    }
                }

                household.Transakcje.Add(forwardSeries);
                CommitAndNotify(household);
                return (forwardSeries, $"Zaktualizowano operację cykliczną „{title}” od dnia {selectedDate:dd.MM.yyyy} do przodu (poprzednie miesiące bez zmian).");
            }

            ApplyDraftToExisting(existing, draft);
            CommitAndNotify(household);
            return (existing, $"Zaktualizowano transakcję: „{title}” ({draft.Amount:N2} zł).");
        }

        private static void ApplyDraftToExisting(Transakcja target, TransactionDraft draft)
        {
            target.CategoryId = draft.CategoryId;
            target.CategoryName = draft.CategoryName;
            target.ProfileId = draft.ProfileId;
            target.ProfileName = draft.ProfileName;
            target.Title = draft.Title.Trim();
            target.Amount = draft.Amount;
            target.Date = draft.Date.Date;
            target.Type = draft.Type;
            target.IsRecurring = draft.IsRecurring;
            target.RecurrenceInterval = draft.RecurrenceInterval;
        }

        public void DeleteTransaction(Gospodarstwo household, Transakcja transaction)
        {
            household.Transakcje.Remove(transaction);
            CommitAndNotify(household);
        }

        public void SetOccurrencePaid(Gospodarstwo household, Transakcja transaction, string occurrenceKey, bool isPaid)
        {
            bool changed = isPaid
                ? transaction.PaidDates.Add(occurrenceKey)
                : transaction.PaidDates.Remove(occurrenceKey);

            if (changed)
            {
                CommitAndNotify(household);
            }
        }

        // ============================================================
        // KATEGORIE
        // ============================================================

        public KategoriaBudzetu SaveCategory(
            Gospodarstwo household,
            KategoriaBudzetu? existing,
            string name,
            string icon,
            string color,
            decimal monthlyLimit,
            bool isVisibleInSummary,
            bool showAsSeparateCard,
            TypTransakcji type = TypTransakcji.Wydatek)
        {
            string trimmedName = name.Trim();
            decimal effectiveLimit = type == TypTransakcji.Przychod ? 0 : monthlyLimit;
            KategoriaBudzetu result;

            if (existing != null)
            {
                existing.Name = trimmedName;
                existing.Icon = icon;
                existing.HeaderColor = color;
                existing.Type = type;
                existing.MonthlyLimit = effectiveLimit;
                existing.IsVisibleInSummary = isVisibleInSummary;
                existing.ShowAsSeparateCard = showAsSeparateCard;

                foreach (var tx in household.Transakcje.Where(t => t.CategoryId == existing.Id))
                {
                    tx.CategoryName = trimmedName;
                }

                result = existing;
            }
            else
            {
                int nextCardOrder = household.Kategorie.Count > 0
                    ? household.Kategorie.Max(k => k.CardOrder) + 1
                    : 0;

                result = new KategoriaBudzetu
                {
                    Name = trimmedName,
                    Icon = icon,
                    HeaderColor = color,
                    Type = type,
                    MonthlyLimit = effectiveLimit,
                    IsVisibleInSummary = isVisibleInSummary,
                    ShowAsSeparateCard = showAsSeparateCard,
                    CardOrder = nextCardOrder
                };
                household.Kategorie.Add(result);
            }

            CommitAndNotify(household);
            return result;
        }

        public void SetCategoryLimit(Gospodarstwo household, KategoriaBudzetu category, decimal limit)
        {
            category.MonthlyLimit = limit;
            CommitAndNotify(household);
        }

        public void SaveCategoriesVisibility(Gospodarstwo household)
        {
            CommitAndNotify(household);
        }

        public KategoriaBudzetu? ReorderCategoryCard(Gospodarstwo household, Guid sourceCategoryId, Guid targetCategoryId)
        {
            if (sourceCategoryId == targetCategoryId) return null;

            var orderedCards = household.Kategorie
                .Where(c => c.ShowAsSeparateCard)
                .OrderBy(c => c.CardOrder)
                .ToList();

            int sourceIndex = orderedCards.FindIndex(c => c.Id == sourceCategoryId);
            int targetIndex = orderedCards.FindIndex(c => c.Id == targetCategoryId);
            if (sourceIndex < 0 || targetIndex < 0) return null;

            var moved = orderedCards[sourceIndex];
            orderedCards.RemoveAt(sourceIndex);
            orderedCards.Insert(targetIndex, moved);

            for (int i = 0; i < orderedCards.Count; i++)
            {
                orderedCards[i].CardOrder = i;
            }

            int nextOrder = orderedCards.Count;
            foreach (var other in household.Kategorie.Where(c => !c.ShowAsSeparateCard).OrderBy(c => c.CardOrder))
            {
                other.CardOrder = nextOrder++;
            }

            CommitAndNotify(household);
            return moved;
        }

        public void DeleteCategory(Gospodarstwo household, KategoriaBudzetu category)
        {
            household.Kategorie.Remove(category);
            CommitAndNotify(household);
        }

        // ============================================================
        // CZŁONKOWIE GOSPODARSTWA (PROFILE)
        // ============================================================

        public ProfilDomownika SaveMember(
            Gospodarstwo household,
            ProfilDomownika? existing,
            string name,
            string color,
            string icon)
        {
            string trimmedName = name.Trim();
            ProfilDomownika result;

            if (existing != null)
            {
                existing.Nazwa = trimmedName;
                existing.Kolor = color;
                existing.Ikona = icon;

                foreach (var tx in household.Transakcje.Where(t => t.ProfileId == existing.Id))
                {
                    tx.ProfileName = trimmedName;
                }

                result = existing;
            }
            else
            {
                result = new ProfilDomownika
                {
                    Nazwa = trimmedName,
                    Kolor = color,
                    Ikona = icon
                };
                household.Profile.Add(result);
            }

            CommitAndNotify(household);
            return result;
        }

        public void DeleteMember(Gospodarstwo household, ProfilDomownika member)
        {
            household.Profile.Remove(member);
            CommitAndNotify(household);
        }

        // ============================================================
        // USTAWIENIA POWIADOMIEŃ I PALETY KOLORÓW
        // ============================================================

        public void UpdateNotificationSettings(Gospodarstwo household, Action<UstawieniaPowiadomien> updateAction)
        {
            household.Ustawienia ??= new UstawieniaPowiadomien();
            updateAction(household.Ustawienia);
            CommitAndNotify(household);
        }

        public void DismissReminder(Gospodarstwo household, string reminderKey)
        {
            household.Ustawienia ??= new UstawieniaPowiadomien();
            household.Ustawienia.ZamknieteTrwale ??= new HashSet<string>();

            if (household.Ustawienia.Tryb == TrybPowiadomien.RazDlaTerminu)
            {
                household.Ustawienia.ZamknieteTrwale.Add(reminderKey);
                CommitAndNotify(household);
            }
        }

        public void ResetDismissedReminders(Gospodarstwo household)
        {
            household.Ustawienia ??= new UstawieniaPowiadomien();
            household.Ustawienia.ZamknieteTrwale?.Clear();
            CommitAndNotify(household);
        }

        public (string BackgroundHex, string BorderHex, string TextHex) GetAlertPalette(string accentHex, bool isCritical)
        {
            bool dark = ThemeManager.IsDarkTheme;
            string defaultBg = dark
                ? (isCritical ? "#3F1D24" : "#3B2D16")
                : (isCritical ? "#FEE2E2" : "#FEF3C7");
            string defaultText = dark
                ? (isCritical ? "#FECACA" : "#FDE68A")
                : (isCritical ? "#991B1B" : "#92400E");
            string border = string.IsNullOrWhiteSpace(accentHex)
                ? (isCritical ? "#DC2626" : "#F59E0B")
                : accentHex;

            try
            {
                var c = (Color)ColorConverter.ConvertFromString(border);
                if (dark)
                {
                    byte bgR = (byte)(c.R * 0.24 + 30 * 0.76);
                    byte bgG = (byte)(c.G * 0.24 + 41 * 0.76);
                    byte bgB = (byte)(c.B * 0.24 + 59 * 0.76);

                    byte txR = (byte)(c.R * 0.30 + 255 * 0.70);
                    byte txG = (byte)(c.G * 0.30 + 255 * 0.70);
                    byte txB = (byte)(c.B * 0.30 + 255 * 0.70);

                    return ($"#{bgR:X2}{bgG:X2}{bgB:X2}", border, $"#{txR:X2}{txG:X2}{txB:X2}");
                }

                byte lBgR = (byte)(c.R * 0.14 + 255 * 0.86);
                byte lBgG = (byte)(c.G * 0.14 + 255 * 0.86);
                byte lBgB = (byte)(c.B * 0.14 + 255 * 0.86);

                byte lTxR = (byte)(c.R * 0.55 + 15 * 0.45);
                byte lTxG = (byte)(c.G * 0.55 + 23 * 0.45);
                byte lTxB = (byte)(c.B * 0.55 + 42 * 0.45);

                return ($"#{lBgR:X2}{lBgG:X2}{lBgB:X2}", border, $"#{lTxR:X2}{lTxG:X2}{lTxB:X2}");
            }
            catch
            {
                return (defaultBg, border, defaultText);
            }
        }
    }
}
