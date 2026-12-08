using System.Security.Cryptography;
using System.Text;
using System.Text.Json.Serialization;

namespace HomeBudget.Models;

public class Gospodarstwo
{
    internal string? StanZapisany { get; set; }

    public System.Collections.ObjectModel.ObservableCollection<string> Domownicy { get; set; } = new();

    public Dictionary<string, string> KoloryAwatarow { get; set; } = new();

    public List<string> KolejnoscKafelkow { get; set; } = new();

    public const string DomyslnyKolorOstrzezenia = "#FFF3CC";
    public const string DomyslnyKolorPrzekroczenia = "#FCE1E6";
    public const string DomyslnyKolorPlatnosci = "#E8E3FF";

    public int ProgOstrzezeniaBudzetu { get; set; } = 80;
    public int DniPrzedPlatnoscia { get; set; } = 5;
    public int ProgOstrzezeniaLimitu { get; set; } = 80;
    public string KolorOstrzezeniaLimitu { get; set; } = DomyslnyKolorOstrzezenia;
    public string KolorPrzekroczeniaLimitu { get; set; } = DomyslnyKolorPrzekroczenia;
    public string KolorPrzypomnieniaPlatnosci { get; set; } = DomyslnyKolorPlatnosci;

    public bool LimityTylkoRaz { get; set; }
    public bool PlatnosciTylkoRaz { get; set; }
    public HashSet<string> PokazanePowiadomienia { get; set; } = new();

    public AvatarAppearance Avatar { get; set; } = new();
    public Dictionary<string, string> IkonyAwatarow { get; set; } = new();

    public string Nazwa { get; set; } = string.Empty;
    public string HasloHash { get; set; } = string.Empty;
    public List<KategoriaBudzetu> Kategorie { get; set; } = new();
    public List<Transakcja> Transakcje { get; set; } = new();

    [JsonIgnore]
    public string Inicjal { get; set; } = "?";

    public void UstawHaslo(string noweHaslo) => HasloHash = HashujHaslo(noweHaslo);

    public bool SprawdzHaslo(string wpisaneHaslo) =>
        string.IsNullOrEmpty(HasloHash) || HashujHaslo(wpisaneHaslo) == HasloHash;

    private static string HashujHaslo(string haslo) =>
        string.IsNullOrEmpty(haslo)
            ? string.Empty
            : Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(haslo)));
}
