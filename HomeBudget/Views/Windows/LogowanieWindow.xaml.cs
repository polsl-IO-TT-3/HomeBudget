using System.Windows;

namespace HomeBudget;

public partial class LogowanieWindow : Window
{
    private readonly Func<string, bool> _sprawdzHaslo;

    internal LogowanieWindow(string nazwa, Func<string, bool> sprawdzHaslo, bool usuwanie)
    {
        InitializeComponent();
        _sprawdzHaslo = sprawdzHaslo;
        WorkspaceTitleText.Text = nazwa;
        if (usuwanie)
        {
            Title = "Usuwanie gospodarstwa";
            PromptText.Text = "Potwierdź trwałe usunięcie hasłem";
            ConfirmButton.Content = "Usuń";
            ConfirmButton.ToolTip = "Usuń wybrane gospodarstwo";
        }

        Loaded += (_, _) => HasloBox.Focus();
    }

    private void Loguj_Click(object sender, RoutedEventArgs e)
    {
        if (_sprawdzHaslo(HasloBox.Password))
        {
            DialogResult = true;
            return;
        }

        ErrorText.Text = "Nieprawidłowe hasło.";
        HasloBox.SelectAll();
        HasloBox.Focus();
    }
}
