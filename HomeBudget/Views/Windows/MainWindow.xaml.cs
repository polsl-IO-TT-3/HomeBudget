using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using HomeBudget.Services;
using HomeBudget.Models;

namespace HomeBudget;

public partial class MainWindow : Window
{
    private BazaDanych _baza = null!;

    public MainWindow()
    {
        InitializeComponent();
        Loaded += OtworzBaze;
    }

    protected override void OnClosing(CancelEventArgs e)
    {
        base.OnClosing(e);
        if (e.Cancel || _baza is null) return;

        try
        {
            _baza.ZapiszKopieZapasowa();
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, $"Nie udało się zapisać kopii zapasowej.\n{ex.Message}",
                "Kopia zapasowa HomeBudget", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    private void OtworzBaze(object sender, RoutedEventArgs e)
    {
        Loaded -= OtworzBaze;

        try
        {
            _baza = BazaDanych.OtworzSkonfigurowana();
            PokazListe();
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, $"Nie można otworzyć bazy HomeBudget.\n{ex.Message}",
                "Błąd HomeBudget", MessageBoxButton.OK, MessageBoxImage.Error);
            Close();
        }
    }

    internal void ZmienLokalizacjeBazy(string katalog, bool otworzIstniejaca)
    {
        _baza = _baza.ZmienLokalizacje(katalog, otworzIstniejaca);
        PokazListe();
    }

    internal void PokazListe() => Wykonaj(() =>
    {
        var gospodarstwa = _baza.Wczytaj();
        UstawInicjaly(gospodarstwa);
        PokazWidok(new ListaGospodarstwPage(this, gospodarstwa), "Budżet domowy");
    });

    internal void NoweGospodarstwo() =>
        PokazWidok(new GospodarstwoPage(this, null), "Tworzenie gospodarstwa");

    internal void Edytuj(Gospodarstwo gospodarstwo) =>
        PokazWidok(new GospodarstwoPage(this, gospodarstwo), "Edycja gospodarstwa");

    internal string ZapiszFormularz(Gospodarstwo? gospodarstwo, string nazwa, string haslo, string noweHaslo, AvatarAppearance avatar)
    {
        try
        {
            if (gospodarstwo is null)
                _baza.Utworz(nazwa, noweHaslo, avatar);
            else
                _baza.Edytuj(gospodarstwo, nazwa, haslo, noweHaslo, avatar);
        }
        catch (Exception ex)
        {
            return ex.Message;
        }

        PokazListe();
        return string.Empty;
    }

    internal void Otworz(Gospodarstwo gospodarstwo) => Wykonaj(() =>
    {
        if (PotwierdzHaslo(gospodarstwo, usuwanie: false))
        {
            var session = new DashboardSession(gospodarstwo, _baza);
            PokazWidok(new DashboardPage(session, PokazListe), $"Budżet domowy — {gospodarstwo.Nazwa}");
        }
    });

    internal void Usun(Gospodarstwo gospodarstwo) => Wykonaj(() =>
    {
        if (!PotwierdzHaslo(gospodarstwo, usuwanie: true))
            return;

        _baza.Usun(gospodarstwo);
        PokazListe();
    });

    private bool PotwierdzHaslo(Gospodarstwo gospodarstwo, bool usuwanie)
    {
        var dialog = new LogowanieWindow(gospodarstwo.Nazwa, gospodarstwo.SprawdzHaslo, usuwanie)
        {
            Owner = this
        };
        return dialog.ShowDialog() == true;
    }

    private void PokazWidok(UserControl widok, string tytul)
    {
        Title = tytul;
        ViewHost.Content = widok;
    }

    private void Wykonaj(Action akcja)
    {
        try
        {
            akcja();
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, ex.Message, "Błąd HomeBudget", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private static void UstawInicjaly(IEnumerable<Gospodarstwo> gospodarstwa)
    {
        var uzyte = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var gospodarstwo in gospodarstwa)
        {
            var slowa = gospodarstwo.Nazwa.Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            if (slowa.Length == 0)
                continue;

            char pierwsza = char.ToUpper(slowa[0][0]);
            string inicjal = slowa.Length > 1 ? $"{pierwsza}{char.ToUpper(slowa[1][0])}" : pierwsza.ToString();
            if (uzyte.Contains(inicjal) && slowa[0].Length >= 2)
                inicjal = slowa[0][..2].ToUpper();

            int numer = 1;
            while (!uzyte.Add(inicjal))
                inicjal = $"{pierwsza}{numer++}";

            gospodarstwo.Inicjal = inicjal;
        }
    }
}
