namespace HomeBudget.Models;

internal static class Cyklicznosc
{
    internal static IEnumerable<DateTime> GetOccurrencesInMonth(Transakcja t, DateTime monthStart, DateTime monthEnd)
    {
        DateTime start = t.Date.Date;

        if (!t.IsRecurring)
        {
            if (start >= monthStart && start <= monthEnd)
                yield return start;
            yield break;
        }

        if (start > monthEnd ||
            (t.UsunietaOdMiesiaca is { } cutoff && monthStart >= cutoff) ||
            t.UsunieteMiesiace?.Contains(Transakcja.KluczMiesiaca(monthStart)) == true)
            yield break;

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

                    while (current <= monthEnd)
                    {
                        if (t.WydzieloneDaty?.Contains(Transakcja.KluczDnia(current)) != true)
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
                        if (t.WydzieloneDaty?.Contains(Transakcja.KluczDnia(occurrence)) != true)
                            yield return occurrence;
                    }
                    break;
                }
        }
    }
}
