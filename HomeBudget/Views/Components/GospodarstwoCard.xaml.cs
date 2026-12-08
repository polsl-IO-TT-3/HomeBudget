using System.Windows;
using System.Windows.Controls;

namespace HomeBudget.Components;

public partial class GospodarstwoCard : UserControl
{
    public GospodarstwoCard() => InitializeComponent();

    public event RoutedEventHandler? Otworz;
    public event RoutedEventHandler? Edytuj;
    public event RoutedEventHandler? Usun;

    private void Otworz_Click(object sender, RoutedEventArgs e) => Otworz?.Invoke(this, e);

    private void Edytuj_Click(object sender, RoutedEventArgs e) => Edytuj?.Invoke(this, e);

    private void Usun_Click(object sender, RoutedEventArgs e) => Usun?.Invoke(this, e);
}
