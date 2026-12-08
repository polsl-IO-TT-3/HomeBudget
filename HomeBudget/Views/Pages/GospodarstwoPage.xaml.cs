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
        LogoPicker.Configure(gospodarstwo?.Avatar ?? new(), allowPhoto: true);
        Heading.Text = gospodarstwo is null ? "Nowe gospodarstwo domowe" : "Edytuj gospodarstwo";
        NazwaBox.Text = gospodarstwo?.Nazwa ?? string.Empty;
        StareHasloPanel.Visibility = string.IsNullOrEmpty(gospodarstwo?.HasloHash)
            ? Visibility.Collapsed
            : Visibility.Visible;

        if (gospodarstwo is null)
        {
            NoweHasloLabel.Text = "Hasło";
            ZapiszButton.Content = "Utwórz gospodarstwo";
        }

        Loaded += (_, _) =>
        {
            NazwaBox.SelectAll();
            NazwaBox.Focus();
        };
    }

    private void NameChanged(object sender, TextChangedEventArgs e) => LogoPicker?.SetName(NazwaBox.Text);

    private void Cofnij_Click(object sender, RoutedEventArgs e) => _window.PokazListe();

    private void Zapisz_Click(object sender, RoutedEventArgs e)
    {
        ErrorText.Text = _window.ZapiszFormularz(_gospodarstwo, NazwaBox.Text, StareHasloBox.Password, NoweHasloBox.Password, LogoPicker.Appearance);
    }
}
