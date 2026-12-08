using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Threading;

namespace HomeBudget.Models;

internal sealed class BazaDanych
{
    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };
    private readonly string _sciezka;
    private readonly string _nazwaBlokady;

    public BazaDanych(string katalog)
    {
        katalog = Path.GetFullPath(katalog);
        Directory.CreateDirectory(katalog);
        _sciezka = Path.Combine(katalog, "gospodarstwa.json");
        var identyfikator = SHA256.HashData(Encoding.UTF8.GetBytes(_sciezka.ToUpperInvariant()));
        _nazwaBlokady = $"HomeBudget-{Convert.ToHexString(identyfikator)}";
    }

    public List<Gospodarstwo> Wczytaj() => ZBlokada(WczytajPlik);

    public void Utworz(string nazwa, string haslo)
    {
        nazwa = SprawdzNazwe(nazwa);
        if (string.IsNullOrEmpty(haslo))
            throw new ArgumentException("Hasło nie może być puste.");

        var gospodarstwo = new Gospodarstwo { Nazwa = nazwa };
        gospodarstwo.UstawHaslo(haslo);
        ZmienPlik(gospodarstwa =>
        {
            SprawdzUnikalnosc(gospodarstwa, nazwa);
            gospodarstwa.Add(gospodarstwo);
        });
    }

    public void Edytuj(Gospodarstwo gospodarstwo, string nazwa, string haslo, string noweHaslo)
    {
        nazwa = SprawdzNazwe(nazwa);
        if (!gospodarstwo.SprawdzHaslo(haslo))
            throw new UnauthorizedAccessException("Nieprawidłowe obecne hasło.");

        var staraNazwa = gospodarstwo.Nazwa;
        var staryHash = gospodarstwo.HasloHash;
        try
        {
            gospodarstwo.Nazwa = nazwa;
            if (!string.IsNullOrEmpty(noweHaslo))
                gospodarstwo.UstawHaslo(noweHaslo);

            ZmienPlik(gospodarstwa =>
            {
                int indeks = ZnajdzGospodarstwo(gospodarstwa, gospodarstwo);
                SprawdzUnikalnosc(gospodarstwa, nazwa, gospodarstwa[indeks]);
                gospodarstwa[indeks] = gospodarstwo;
            });
            gospodarstwo.StanZapisany = JsonSerializer.Serialize(gospodarstwo);
        }
        catch
        {
            gospodarstwo.Nazwa = staraNazwa;
            gospodarstwo.HasloHash = staryHash;
            throw;
        }
    }

    public void Zapisz(Gospodarstwo gospodarstwo)
    {
        ZmienPlik(gospodarstwa =>
        {
            int indeks = ZnajdzGospodarstwo(gospodarstwa, gospodarstwo);
            gospodarstwa[indeks] = gospodarstwo;
        });
        gospodarstwo.StanZapisany = JsonSerializer.Serialize(gospodarstwo);
    }

    public void Usun(Gospodarstwo gospodarstwo) => ZmienPlik(gospodarstwa =>
        gospodarstwa.RemoveAt(ZnajdzGospodarstwo(gospodarstwa, gospodarstwo)));

    public void Eksportuj(Gospodarstwo gospodarstwo, string sciezka)
    {
        if (string.Equals(Path.GetFullPath(sciezka), _sciezka, StringComparison.OrdinalIgnoreCase))
            throw new ArgumentException("Wybierz osobny plik dla eksportu JSON.");

        File.WriteAllText(sciezka, JsonSerializer.Serialize(gospodarstwo, JsonOptions));
    }

    private List<Gospodarstwo> WczytajPlik()
    {
        if (!File.Exists(_sciezka))
            return new List<Gospodarstwo>();

        var gospodarstwa = JsonSerializer.Deserialize<List<Gospodarstwo>>(File.ReadAllText(_sciezka))
            ?? throw new JsonException("Nie można odczytać listy gospodarstw.");

        foreach (var gospodarstwo in gospodarstwa)
            gospodarstwo.StanZapisany = JsonSerializer.Serialize(gospodarstwo);

        return gospodarstwa;
    }

    private void ZmienPlik(Action<List<Gospodarstwo>> zmiana) => ZBlokada(() =>
    {
        var gospodarstwa = WczytajPlik();
        zmiana(gospodarstwa);
        var plikTymczasowy = $"{_sciezka}.{Guid.NewGuid():N}.tmp";

        try
        {
            using (var strumien = new FileStream(plikTymczasowy, FileMode.CreateNew, FileAccess.Write))
            {
                JsonSerializer.Serialize(strumien, gospodarstwa, JsonOptions);
                strumien.Flush(flushToDisk: true);
            }

            File.Move(plikTymczasowy, _sciezka, overwrite: true);
        }
        finally
        {
            File.Delete(plikTymczasowy);
        }

        return true;
    });

    private T ZBlokada<T>(Func<T> akcja)
    {
        using var blokada = new Mutex(false, _nazwaBlokady);
        try
        {
            if (!blokada.WaitOne(TimeSpan.FromSeconds(5)))
                throw new IOException("Plik gospodarstw jest zajęty. Spróbuj ponownie.");
        }
        catch (AbandonedMutexException)
        {
            // Poprzedni proces zakończył pracę, a bieżący przejął blokadę.
        }

        try
        {
            return akcja();
        }
        finally
        {
            blokada.ReleaseMutex();
        }
    }

    private static int ZnajdzGospodarstwo(List<Gospodarstwo> gospodarstwa, Gospodarstwo gospodarstwo)
    {
        int indeks = gospodarstwa.FindIndex(g => g.StanZapisany == gospodarstwo.StanZapisany);
        if (indeks < 0)
            throw new InvalidOperationException("Gospodarstwo zmieniło się od ostatniego odczytu. Wróć do listy i otwórz je ponownie.");
        return indeks;
    }

    private static string SprawdzNazwe(string nazwa)
    {
        nazwa = nazwa.Trim();
        if (nazwa.Length == 0)
            throw new ArgumentException("Podaj nazwę gospodarstwa.");
        return nazwa;
    }

    private static void SprawdzUnikalnosc(IEnumerable<Gospodarstwo> gospodarstwa, string nazwa, Gospodarstwo? pomijane = null)
    {
        if (gospodarstwa.Any(g => g != pomijane && string.Equals(g.Nazwa.Trim(), nazwa, StringComparison.OrdinalIgnoreCase)))
            throw new ArgumentException("Gospodarstwo o takiej nazwie już istnieje.");
    }
}
