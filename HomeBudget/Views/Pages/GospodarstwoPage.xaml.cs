using System.Windows;
using System.Windows.Controls;
using HomeBudget.Models;

namespace HomeBudget;

public partial class GospodarstwoPage : UserControl
{
    private readonly MainWindow _window;
    private readonly Gospodarstwo? _gospodarstwo;

    internal GospodarstwoPage(MainWindow window, Gospodarstwo? gospodarstwo)
    {
        InitializeComponent();
        _window = window;
        _gospodarstwo = gospodarstwo;
        NazwaBox.Text = gospodarstwo?.Nazwa ?? string.Empty;
        StareHasloPanel.Visibility = string.IsNullOrEmpty(gospodarstwo?.HasloHash)
            ? Visibility.Collapsed
            : Visibility.Visible;

        if (gospodarstwo is null)
        {
            NoweHasloLabel.Text = "Hasło";
            ZapiszButton.Content = "Stwórz";
        }

        Loaded += (_, _) =>
        {
            NazwaBox.SelectAll();
            NazwaBox.Focus();
        };
    }

    private void Cofnij_Click(object sender, RoutedEventArgs e) => _window.PokazListe();

    private void Zapisz_Click(object sender, RoutedEventArgs e)
    {
        ErrorText.Text = _window.ZapiszFormularz(_gospodarstwo, NazwaBox.Text, StareHasloBox.Password, NoweHasloBox.Password);
    }
}
