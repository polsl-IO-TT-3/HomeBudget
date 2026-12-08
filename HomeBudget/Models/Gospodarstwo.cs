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

    public int ProgOstrzezeniaLimitu { get; set; } = 80;
    public string KolorOstrzezeniaLimitu { get; set; } = "#FFF3CC";
    public string KolorPrzekroczeniaLimitu { get; set; } = "#FCE1E6";
    public string KolorPrzypomnieniaPlatnosci { get; set; } = "#E8E3FF";

    public bool LimityTylkoRaz { get; set; }
    public bool PlatnosciTylkoRaz { get; set; }
    public HashSet<string> PokazanePowiadomienia { get; set; } = new();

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
