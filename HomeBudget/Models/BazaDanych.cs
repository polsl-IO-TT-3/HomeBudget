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

    public string Sciezka => _sciezka;
    public static string DomyslnyKatalog => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "HomeBudget");

    private static string PlikLokalizacji => Path.Combine(DomyslnyKatalog, "lokalizacja.txt");

    public static BazaDanych OtworzSkonfigurowana()
    {
        if (!File.Exists(PlikLokalizacji)) return new BazaDanych(DomyslnyKatalog);

        var baza = new BazaDanych(File.ReadAllText(PlikLokalizacji));
        if (!File.Exists(baza.Sciezka))
            throw new FileNotFoundException("Skonfigurowany plik danych jest niedostępny.", baza.Sciezka);
        return baza;
    }

    public BazaDanych ZmienLokalizacje(string katalog, bool otworzIstniejaca)
    {
        var target = new BazaDanych(katalog);
        if (string.Equals(_sciezka, target.Sciezka, StringComparison.OrdinalIgnoreCase)) return this;

        var snapshot = Wczytaj();
        target.ZBlokada(() =>
        {
            if (File.Exists(target.Sciezka))
            {
                if (!otworzIstniejaca)
                    throw new IOException("W wybranym folderze pojawił się plik gospodarstw. Wybierz lokalizację ponownie.");
                target.WczytajPlik();
            }
            else ZapiszAtomowo(target.Sciezka, stream => JsonSerializer.Serialize(stream, snapshot, JsonOptions), overwrite: false);
            return true;
        });

        Directory.CreateDirectory(DomyslnyKatalog);
        ZapiszAtomowo(PlikLokalizacji, stream => stream.Write(Encoding.UTF8.GetBytes(Path.GetDirectoryName(target.Sciezka)!)));
        return target;
    }

    public List<Gospodarstwo> Wczytaj() => ZBlokada(WczytajPlik);

    public void Utworz(string nazwa, string haslo, AvatarAppearance? avatar = null)
    {
        nazwa = SprawdzNazwe(nazwa);
        if (string.IsNullOrEmpty(haslo))
            throw new ArgumentException("Hasło nie może być puste.");

        var gospodarstwo = new Gospodarstwo { Nazwa = nazwa, Avatar = avatar ?? new() };
        gospodarstwo.UstawHaslo(haslo);
        ZmienPlik(gospodarstwa =>
        {
            SprawdzUnikalnosc(gospodarstwa, nazwa);
            gospodarstwa.Add(gospodarstwo);
        });
    }

    public void Edytuj(Gospodarstwo gospodarstwo, string nazwa, string haslo, string noweHaslo, AvatarAppearance? avatar = null)
    {
        nazwa = SprawdzNazwe(nazwa);
        if (!gospodarstwo.SprawdzHaslo(haslo))
            throw new UnauthorizedAccessException("Nieprawidłowe obecne hasło.");

        var staraNazwa = gospodarstwo.Nazwa;
        var staryHash = gospodarstwo.HasloHash;
        var staryAvatar = gospodarstwo.Avatar;
        try
        {
            gospodarstwo.Nazwa = nazwa;
            if (avatar is not null) gospodarstwo.Avatar = avatar;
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
            gospodarstwo.Avatar = staryAvatar;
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

    public string ZapiszKopieZapasowa() => ZBlokada(() =>
    {
        var gospodarstwa = WczytajPlik();
        string katalog = Path.Combine(Path.GetDirectoryName(_sciezka)!, "Kopie zapasowe");
        Directory.CreateDirectory(katalog);
        string plik = Path.Combine(katalog, $"gospodarstwa-{DateTime.Now:yyyyMMdd-HHmmss-fffffff}-{Guid.NewGuid():N}.json");
        ZapiszAtomowo(plik, stream => JsonSerializer.Serialize(stream, gospodarstwa, JsonOptions), overwrite: false);
        return plik;
    });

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
        ZapiszAtomowo(_sciezka, stream => JsonSerializer.Serialize(stream, gospodarstwa, JsonOptions));
        return true;
    });

    private static void ZapiszAtomowo(string sciezka, Action<FileStream> zapisz, bool overwrite = true)
    {
        var plikTymczasowy = $"{sciezka}.{Guid.NewGuid():N}.tmp";
        try
        {
            using (var strumien = new FileStream(plikTymczasowy, FileMode.CreateNew, FileAccess.Write))
            {
                zapisz(strumien);
                strumien.Flush(flushToDisk: true);
            }
            File.Move(plikTymczasowy, sciezka, overwrite);
        }
        finally
        {
            File.Delete(plikTymczasowy);
        }
    }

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
