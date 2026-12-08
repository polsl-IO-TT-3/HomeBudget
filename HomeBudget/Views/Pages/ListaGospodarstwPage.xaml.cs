using System.Windows;
using System.Windows.Controls;
using HomeBudget.Models;

namespace HomeBudget;

public partial class ListaGospodarstwPage : UserControl
{
    private readonly MainWindow _window;

    internal ListaGospodarstwPage(MainWindow window, IEnumerable<Gospodarstwo> gospodarstwa)
    {
        InitializeComponent();
        _window = window;
        ListaGospodarstw.ItemsSource = gospodarstwa;
    }

    private void DodajGospodarstwo_Click(object sender, RoutedEventArgs e) => _window.NoweGospodarstwo();

    private void Otworz_Click(object sender, RoutedEventArgs e)
    {
        if (sender is FrameworkElement { DataContext: Gospodarstwo gospodarstwo })
            _window.Otworz(gospodarstwo);
    }

    private void Edytuj_Click(object sender, RoutedEventArgs e)
    {
        if (sender is FrameworkElement { DataContext: Gospodarstwo gospodarstwo })
            _window.Edytuj(gospodarstwo);
    }

    private void Usun_Click(object sender, RoutedEventArgs e)
    {
        if (sender is FrameworkElement { DataContext: Gospodarstwo gospodarstwo })
            _window.Usun(gospodarstwo);
    }
}
