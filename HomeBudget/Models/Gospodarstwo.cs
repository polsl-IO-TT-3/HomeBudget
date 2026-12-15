using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using HomeBudget.Models;

namespace HomeBudget
{
    public static class HasloHelper
    {
        public static string Hash(string tekst) =>
            string.IsNullOrEmpty(tekst)
                ? string.Empty
                : Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(tekst)));
    }

    public class ProfilDomownika : INotifyPropertyChanged
    {
        public static readonly string[] DostepneKolory =
        {
            "#6366F1", "#EC4899", "#14B8A6", "#F59E0B",
            "#8B5CF6", "#0EA5E9", "#10B981", "#EF4444"
        };

        public static readonly string[] DostepneIkony =
        {
            "", "👤", "👩", "👨", "🧑", "👧", "👦", "👵", "👴", "🧑‍💻", "🎓", "🐱", "🐶"
        };

        public Guid Id { get; set; } = Guid.NewGuid();

        private string _nazwa = string.Empty;
        public string Nazwa
        {
            get => _nazwa;
            set
            {
                _nazwa = value;
                OnPropertyChanged();
                OnPropertyChanged(nameof(Inicjal));
                OnPropertyChanged(nameof(AvatarDisplay));
                OnPropertyChanged(nameof(DisplayBadge));
            }
        }

        private string _kolor = "#6366F1";
        public string Kolor
        {
            get => _kolor;
            set
            {
                _kolor = string.IsNullOrWhiteSpace(value) ? "#6366F1" : value;
                OnPropertyChanged();
            }
        }

        private string _ikona = string.Empty;
        public string Ikona
        {
            get => _ikona;
            set
            {
                _ikona = value ?? string.Empty;
                OnPropertyChanged();
                OnPropertyChanged(nameof(AvatarDisplay));
                OnPropertyChanged(nameof(DisplayBadge));
            }
        }

        [JsonIgnore]
        public string Inicjal
        {
            get
            {
                string trimmed = Nazwa?.Trim() ?? string.Empty;
                if (string.IsNullOrEmpty(trimmed)) return "?";
                var parts = trimmed.Split(' ', StringSplitOptions.RemoveEmptyEntries);
                return parts.Length >= 2
                    ? $"{char.ToUpper(parts[0][0])}{char.ToUpper(parts[1][0])}"
                    : char.ToUpper(parts[0][0]).ToString();
            }
        }

        [JsonIgnore]
        public string AvatarDisplay => !string.IsNullOrWhiteSpace(Ikona) ? Ikona : Inicjal;

        [JsonIgnore]
        public string DisplayBadge => !string.IsNullOrWhiteSpace(Ikona) ? $"{Ikona} {Nazwa}" : $"👤 {Nazwa}";

        public event PropertyChangedEventHandler? PropertyChanged;
        protected void OnPropertyChanged([CallerMemberName] string? prop = null) =>
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(prop));
    }

    public class Gospodarstwo : INotifyPropertyChanged
    {
        public static readonly string[] DostepneIkonyLogo =
        {
            "", "🏠", "🏡", "🏢", "🏘️", "👨‍👩‍👧‍👦", "💑", "💰", "🏦", "🌿", "⭐", "🐾", "🔑", "💎", "☀️"
        };

        public static readonly string[] DostepneKoloryLogo =
        {
            "#EEF2FF", "#FEF3C7", "#DCFCE7", "#FCE7F3",
            "#E0F2FE", "#6366F1", "#14B8A6", "#F59E0B",
            "#EC4899", "#1E293B"
        };

        public Guid Id { get; set; } = Guid.NewGuid();

        [JsonIgnore]
        internal string? SciezkaPlikuNaDysku { get; set; }

        public List<KategoriaBudzetu> Kategorie { get; set; } = new();
        public List<Transakcja> Transakcje { get; set; } = new();
        public UstawieniaPowiadomien Ustawienia { get; set; } = new();

        private string _logoIkona = string.Empty;
        public string LogoIkona
        {
            get => _logoIkona;
            set
            {
                _logoIkona = value ?? string.Empty;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(LogoIkona)));
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(LogoTekst)));
            }
        }

        private string _logoKolor = "#EEF2FF";
        public string LogoKolor
        {
            get => _logoKolor;
            set
            {
                _logoKolor = string.IsNullOrWhiteSpace(value) ? "#EEF2FF" : value;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(LogoKolor)));
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(LogoTekstKolor)));
            }
        }

        private string? _logoObrazekBase64;
        private ImageSource? _cachedLogoImage;
        public string? LogoObrazekBase64
        {
            get => _logoObrazekBase64;
            set
            {
                _logoObrazekBase64 = string.IsNullOrWhiteSpace(value) ? null : value;
                _cachedLogoImage = null;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(LogoObrazekBase64)));
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(MaObrazekLogo)));
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(LogoObrazekSource)));
            }
        }

        [JsonIgnore]
        public bool MaObrazekLogo => !string.IsNullOrEmpty(LogoObrazekBase64);

        [JsonIgnore]
        public ImageSource? LogoObrazekSource
        {
            get
            {
                if (_cachedLogoImage != null) return _cachedLogoImage;
                if (string.IsNullOrEmpty(LogoObrazekBase64)) return null;
                try
                {
                    byte[] bytes = Convert.FromBase64String(LogoObrazekBase64);
                    using var ms = new MemoryStream(bytes);
                    var bmp = new BitmapImage();
                    bmp.BeginInit();
                    bmp.CacheOption = BitmapCacheOption.OnLoad;
                    bmp.StreamSource = ms;
                    bmp.EndInit();
                    bmp.Freeze();
                    _cachedLogoImage = bmp;
                    return bmp;
                }
                catch
                {
                    return null;
                }
            }
        }

        [JsonIgnore]
        public string LogoTekst => !string.IsNullOrWhiteSpace(LogoIkona) ? LogoIkona : Inicjal;

        [JsonIgnore]
        public string LogoTekstKolor
        {
            get
            {
                try
                {
                    var c = (Color)ColorConverter.ConvertFromString(LogoKolor);
                    double luminance = 0.299 * c.R + 0.587 * c.G + 0.114 * c.B;
                    return luminance < 145 ? "#FFFFFF" : "#1E293B";
                }
                catch
                {
                    return "#1E293B";
                }
            }
        }

        public static string? WczytajObrazekJakoBase64(string sciezkaPliku)
        {
            try
            {
                var bmp = new BitmapImage();
                bmp.BeginInit();
                bmp.CacheOption = BitmapCacheOption.OnLoad;
                bmp.DecodePixelWidth = 128;
                bmp.UriSource = new Uri(sciezkaPliku, UriKind.Absolute);
                bmp.EndInit();
                bmp.Freeze();

                var encoder = new PngBitmapEncoder();
                encoder.Frames.Add(BitmapFrame.Create(bmp));
                using var ms = new MemoryStream();
                encoder.Save(ms);
                return Convert.ToBase64String(ms.ToArray());
            }
            catch
            {
                return null;
            }
        }

        private ObservableCollection<ProfilDomownika> _profile = new();
        public ObservableCollection<ProfilDomownika> Profile
        {
            get => _profile;
            set
            {
                if (_profile != null)
                    _profile.CollectionChanged -= Profile_CollectionChanged;

                _profile = value ?? new ObservableCollection<ProfilDomownika>();
                _profile.CollectionChanged += Profile_CollectionChanged;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Profile)));
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(LiczbaProfiliText)));
            }
        }

        public Gospodarstwo()
        {
            _profile.CollectionChanged += Profile_CollectionChanged;
        }

        private void Profile_CollectionChanged(object? sender, NotifyCollectionChangedEventArgs e)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(LiczbaProfiliText)));
        }

        private string _nazwa = string.Empty;
        public string Nazwa
        {
            get => _nazwa;
            set
            {
                _nazwa = value;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Nazwa)));
            }
        }

        private string _inicjal = "?";
        [JsonIgnore]
        public string Inicjal
        {
            get => _inicjal;
            set
            {
                if (_inicjal == value) return;
                _inicjal = value;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Inicjal)));
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(LogoTekst)));
            }
        }

        private string _hasloHash = string.Empty;
        public string HasloHash
        {
            get => _hasloHash;
            set
            {
                _hasloHash = value;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(HasloHash)));
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(CzyChronione)));
            }
        }

        [JsonIgnore]
        public bool CzyChronione => !string.IsNullOrEmpty(HasloHash);

        [JsonIgnore]
        public string LiczbaProfiliText
        {
            get
            {
                int count = Profile?.Count ?? 0;
                if (count == 0) return "Brak dodanych członków";
                if (count == 1) return "1 członek gospodarstwa";
                if (count % 10 >= 2 && count % 10 <= 4 && (count % 100 < 10 || count % 100 >= 20))
                    return $"{count} członków gospodarstwa";
                return $"{count} członków gospodarstwa";
            }
        }

        public void UstawHaslo(string noweHaslo) => HasloHash = HasloHelper.Hash(noweHaslo);

        public bool SprawdzHaslo(string wpisaneHaslo) =>
            string.IsNullOrEmpty(HasloHash) || HasloHelper.Hash(wpisaneHaslo) == HasloHash;

        public event PropertyChangedEventHandler? PropertyChanged;
    }

    internal class KonfiguracjaAplikacji
    {
        public string? KatalogBazyDanych { get; set; }
        public string? SciezkaBazyDanych { get; set; }
        public string? TrybMotywu { get; set; }
    }

    public static class BazaDanych
    {
        private static readonly JsonSerializerOptions PrettyJsonOptions = new() { WriteIndented = true };

        private static readonly string KatalogDomyslny = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "HomeBudget");

        private static readonly string SciezkaKonfiguracji = Path.Combine(KatalogDomyslny, "app_config.json");
        private static readonly string StaryPlikJednejBazy = Path.Combine(KatalogDomyslny, "gospodarstwa.json");

        public static string DomyslnyKatalogBazy => Path.Combine(KatalogDomyslny, "gospodarstwa");

        private static string? _legacySingleFileDoMigracji;

        public static string KatalogBazy { get; private set; } = WczytajKatalogBazy();

        public static ObservableCollection<Gospodarstwo> Gospodarstwa { get; } = Wczytaj();

        static BazaDanych()
        {
            OdswiezInicjaly();
        }

        private static string WczytajKatalogBazy()
        {
            try
            {
                if (File.Exists(SciezkaKonfiguracji))
                {
                    string json = File.ReadAllText(SciezkaKonfiguracji);
                    var cfg = JsonSerializer.Deserialize<KonfiguracjaAplikacji>(json);
                    if (!string.IsNullOrWhiteSpace(cfg?.KatalogBazyDanych))
                    {
                        return cfg.KatalogBazyDanych.Trim();
                    }

                    // Zgodność wsteczna ze starą konfiguracją pojedynczego pliku .json
                    if (!string.IsNullOrWhiteSpace(cfg?.SciezkaBazyDanych))
                    {
                        string stara = cfg.SciezkaBazyDanych.Trim();
                        if (stara.EndsWith(".json", StringComparison.OrdinalIgnoreCase))
                        {
                            _legacySingleFileDoMigracji = stara;
                            string? parentDir = Path.GetDirectoryName(stara);
                            return string.IsNullOrEmpty(parentDir)
                                ? DomyslnyKatalogBazy
                                : Path.Combine(parentDir, "gospodarstwa");
                        }
                        return stara;
                    }
                }
            }
            catch
            {
                // W razie błędu użyj ścieżki domyślnej
            }

            return DomyslnyKatalogBazy;
        }

        private static void ZapiszKonfiguracjeKatalogu(string katalog)
        {
            Directory.CreateDirectory(KatalogDomyslny);
            KonfiguracjaAplikacji cfg = new();
            if (File.Exists(SciezkaKonfiguracji))
            {
                try
                {
                    cfg = JsonSerializer.Deserialize<KonfiguracjaAplikacji>(File.ReadAllText(SciezkaKonfiguracji))
                          ?? new KonfiguracjaAplikacji();
                }
                catch
                {
                    cfg = new KonfiguracjaAplikacji();
                }
            }
            cfg.KatalogBazyDanych = katalog;
            cfg.SciezkaBazyDanych = null;
            string json = JsonSerializer.Serialize(cfg, PrettyJsonOptions);
            File.WriteAllText(SciezkaKonfiguracji, json);
        }

        public static string PobierzSciezkePliku(Gospodarstwo g)
        {
            if (g.Id == Guid.Empty)
                g.Id = Guid.NewGuid();

            string safeName = SanitizeFileName(g.Nazwa);
            string shortId = g.Id.ToString("N")[..8];
            return Path.Combine(KatalogBazy, $"{safeName}_{shortId}.json");
        }

        private static string SanitizeFileName(string? name)
        {
            string trimmed = (name ?? string.Empty).Trim();
            if (string.IsNullOrEmpty(trimmed))
                return "gospodarstwo";

            var invalid = Path.GetInvalidFileNameChars();
            var sb = new StringBuilder(trimmed.Length);
            foreach (char ch in trimmed)
            {
                if (Array.IndexOf(invalid, ch) >= 0 || char.IsControl(ch))
                    sb.Append('_');
                else if (char.IsWhiteSpace(ch))
                    sb.Append('_');
                else
                    sb.Append(ch);
            }

            string cleaned = sb.ToString().Trim('_', '.');
            while (cleaned.Contains("__"))
                cleaned = cleaned.Replace("__", "_");

            if (string.IsNullOrEmpty(cleaned))
                return "gospodarstwo";

            return cleaned.Length > 48 ? cleaned[..48] : cleaned;
        }

        public static void ZmienKatalogBazy(string nowyKatalog)
        {
            if (string.IsNullOrWhiteSpace(nowyKatalog)) return;

            string docelowy = nowyKatalog.Trim();
            if (docelowy.EndsWith(".json", StringComparison.OrdinalIgnoreCase))
            {
                docelowy = Path.GetDirectoryName(docelowy) ?? DomyslnyKatalogBazy;
            }

            KatalogBazy = docelowy;
            ZapiszKonfiguracjeKatalogu(KatalogBazy);

            foreach (var g in Gospodarstwa)
            {
                g.SciezkaPlikuNaDysku = null;
            }

            ZapiszWszystkie();
        }

        public static void PrzywrocDomyslnyKatalog()
        {
            ZmienKatalogBazy(DomyslnyKatalogBazy);
        }

        public static void ZastapWszystkieGospodarstwa(IEnumerable<Gospodarstwo> noweGospodarstwa)
        {
            // Usuń dotychczasowe pliki gospodarstw z dysku
            foreach (var stare in Gospodarstwa)
            {
                UsunPlikZDysku(stare);
            }

            Gospodarstwa.Clear();
            foreach (var g in noweGospodarstwa)
            {
                NormalizujGospodarstwo(g);
                g.SciezkaPlikuNaDysku = null;
                Gospodarstwa.Add(g);
            }
            ZapiszWszystkie();
        }

        public static void UsunGospodarstwo(Gospodarstwo gospodarstwo)
        {
            Gospodarstwa.Remove(gospodarstwo);
            UsunPlikZDysku(gospodarstwo);
            OdswiezInicjaly();
        }

        private static void UsunPlikZDysku(Gospodarstwo g)
        {
            try
            {
                string? sciezka = g.SciezkaPlikuNaDysku;
                if (!string.IsNullOrWhiteSpace(sciezka) && File.Exists(sciezka))
                {
                    File.Delete(sciezka);
                }

                string oczekiwana = PobierzSciezkePliku(g);
                if (File.Exists(oczekiwana))
                {
                    File.Delete(oczekiwana);
                }
            }
            catch
            {
                // Ignoruj ewentualny brak dostępu przy usuwaniu starego pliku
            }
        }

        public static bool CzyNazwaIstnieje(string nazwa, Gospodarstwo? pomijane = null)
        {
            return Gospodarstwa.Any(g =>
                g != pomijane &&
                string.Equals(g.Nazwa.Trim(), nazwa.Trim(), StringComparison.OrdinalIgnoreCase));
        }

        public static void OdswiezInicjaly()
        {
            var uzyte = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            foreach (var g in Gospodarstwa)
            {
                string nazwa = g.Nazwa?.Trim() ?? string.Empty;
                if (string.IsNullOrEmpty(nazwa))
                {
                    g.Inicjal = "?";
                    continue;
                }

                var czesci = nazwa.Split(' ', StringSplitOptions.RemoveEmptyEntries);

                // 1. Bazowy inicjał (1 litera dla jednego słowa, 2 litery dla wielu słów)
                string kandydat = czesci.Length >= 2
                    ? $"{char.ToUpper(czesci[0][0])}{char.ToUpper(czesci[1][0])}"
                    : char.ToUpper(czesci[0][0]).ToString();

                // 2. Jeśli zajęty i pierwsze słowo ma min. 2 litery -> weź dwie pierwsze litery (np. S -> SY)
                if (uzyte.Contains(kandydat) && czesci[0].Length >= 2)
                {
                    kandydat = $"{char.ToUpper(czesci[0][0])}{char.ToUpper(czesci[0][1])}";
                }

                // 3. Jeśli nadal zajęty -> dopisz cyfrę (S1, S2...)
                if (uzyte.Contains(kandydat))
                {
                    char pierwsza = char.ToUpper(czesci[0][0]);
                    int numer = 1;
                    do
                    {
                        kandydat = $"{pierwsza}{numer}";
                        numer++;
                    } while (uzyte.Contains(kandydat));
                }

                uzyte.Add(kandydat);
                g.Inicjal = kandydat;
            }
        }

        private static bool CzyDomyslnaKategoriaPrzychodu(string? nazwa)
        {
            if (string.IsNullOrWhiteSpace(nazwa)) return false;
            string n = nazwa.Trim().ToLowerInvariant();
            return n.Contains("wynagrodz") || n.Contains("przych") || n.Contains("pensj") || n.Contains("wypłat");
        }

        private static void NormalizujGospodarstwo(Gospodarstwo g)
        {
            if (g.Id == Guid.Empty)
                g.Id = Guid.NewGuid();

            g.Kategorie ??= new List<KategoriaBudzetu>();
            g.Transakcje ??= new List<Transakcja>();
            g.Profile ??= new ObservableCollection<ProfilDomownika>();
            g.Ustawienia ??= new UstawieniaPowiadomien();
            g.Ustawienia.ZamknieteTrwale ??= new HashSet<string>();

            bool hasAnyIncomeCategory = g.Kategorie.Any(k => k.Type == TypTransakcji.Przychod);
            foreach (var kat in g.Kategorie)
            {
                if (string.IsNullOrWhiteSpace(kat.Icon))
                {
                    kat.Icon = IkonyKategorii.DomyslnaIkonaDlaNazwy(kat.Name);
                }
                if (!hasAnyIncomeCategory && CzyDomyslnaKategoriaPrzychodu(kat.Name))
                {
                    kat.Type = TypTransakcji.Przychod;
                    kat.MonthlyLimit = 0;
                }
            }
        }

        private static ObservableCollection<Gospodarstwo> Wczytaj()
        {
            var wynik = new ObservableCollection<Gospodarstwo>();
            var wczytaneId = new HashSet<Guid>();

            try
            {
                Directory.CreateDirectory(KatalogBazy);

                var pliki = Directory.GetFiles(KatalogBazy, "*.json")
                    .OrderBy(p => p, StringComparer.OrdinalIgnoreCase);

                foreach (string plik in pliki)
                {
                    string nazwaPliku = Path.GetFileName(plik);
                    if (string.Equals(nazwaPliku, "app_config.json", StringComparison.OrdinalIgnoreCase))
                        continue;

                    try
                    {
                        string raw = File.ReadAllText(plik).Trim();
                        if (string.IsNullOrEmpty(raw) || raw.StartsWith("["))
                            continue;

                        var g = JsonSerializer.Deserialize<Gospodarstwo>(raw);
                        if (g == null) continue;

                        NormalizujGospodarstwo(g);
                        if (!wczytaneId.Add(g.Id)) continue;

                        g.SciezkaPlikuNaDysku = plik;
                        wynik.Add(g);
                    }
                    catch
                    {
                        // Pomiń uszkodzony plik i wczytaj pozostałe gospodarstwa
                    }
                }

                // Automatyczna migracja ze starego pojedynczego pliku gospodarstwa.json
                if (wynik.Count == 0)
                {
                    string? staryPlik = !string.IsNullOrWhiteSpace(_legacySingleFileDoMigracji) && File.Exists(_legacySingleFileDoMigracji)
                        ? _legacySingleFileDoMigracji
                        : (File.Exists(StaryPlikJednejBazy) ? StaryPlikJednejBazy : null);

                    if (staryPlik != null)
                    {
                        MigrujZeStaregoPliku(staryPlik, wynik);
                    }
                }
            }
            catch
            {
                // W razie błędu zwróć to, co udało się odczytać
            }

            return wynik;
        }

        private static void MigrujZeStaregoPliku(string sciezkaStaregoPliku, ObservableCollection<Gospodarstwo> docelowaLista)
        {
            try
            {
                string json = File.ReadAllText(sciezkaStaregoPliku);
                var lista = JsonSerializer.Deserialize<List<Gospodarstwo>>(json);
                if (lista == null || lista.Count == 0) return;

                Directory.CreateDirectory(KatalogBazy);

                foreach (var g in lista)
                {
                    NormalizujGospodarstwo(g);
                    ZapiszPojedynczyPlik(g);
                    docelowaLista.Add(g);
                }

                ZapiszKonfiguracjeKatalogu(KatalogBazy);

                // Zachowaj kopię zapasową starego pliku i oznacz jako zmigrowany
                string backupPath = sciezkaStaregoPliku + ".migrated.bak";
                if (!File.Exists(backupPath))
                {
                    File.Move(sciezkaStaregoPliku, backupPath);
                }
            }
            catch
            {
                // W razie niepowodzenia migracji nie usuwaj starego pliku
            }
        }

        private static void ZapiszPojedynczyPlik(Gospodarstwo g)
        {
            Directory.CreateDirectory(KatalogBazy);

            string docelowaSciezka = PobierzSciezkePliku(g);
            string? poprzedniaSciezka = g.SciezkaPlikuNaDysku;

            string json = JsonSerializer.Serialize(g, PrettyJsonOptions);
            File.WriteAllText(docelowaSciezka, json);
            g.SciezkaPlikuNaDysku = docelowaSciezka;

            // Jeśli zmieniono nazwę gospodarstwa i powstał plik o nowej nazwie — usuń stary plik
            if (!string.IsNullOrWhiteSpace(poprzedniaSciezka) &&
                !string.Equals(poprzedniaSciezka, docelowaSciezka, StringComparison.OrdinalIgnoreCase) &&
                File.Exists(poprzedniaSciezka))
            {
                try
                {
                    File.Delete(poprzedniaSciezka);
                }
                catch
                {
                    // Ignoruj ewentualną blokadę pliku
                }
            }
        }

        public static void ZapiszGospodarstwo(Gospodarstwo gospodarstwo)
        {
            OdswiezInicjaly();
            ZapiszPojedynczyPlik(gospodarstwo);
        }

        public static void ZapiszWszystkie()
        {
            OdswiezInicjaly();
            Directory.CreateDirectory(KatalogBazy);

            foreach (var g in Gospodarstwa)
            {
                ZapiszPojedynczyPlik(g);
            }
        }

        public static void Zapisz() => ZapiszWszystkie();
    }
}