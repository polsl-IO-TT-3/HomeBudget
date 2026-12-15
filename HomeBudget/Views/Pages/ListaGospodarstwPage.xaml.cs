using System.Windows;
using System.Windows.Controls;
using HomeBudget.Services;

namespace HomeBudget
{
    public partial class ListaGospodarstwPage : Page
    {
        public ListaGospodarstwPage()
        {
            InitializeComponent();
            ListaGospodarstw.ItemsSource = BudgetApiProvider.Current.GetHouseholds();
            UpdateThemeButtonLabel();

            Loaded += (s, e) =>
            {
                var okno = Window.GetWindow(this);
                if (okno != null) okno.Title = "Budżet domowy";
                ThemeManager.ThemeChanged += OnThemeChanged;
                UpdateThemeButtonLabel();
            };

            Unloaded += (_, _) => ThemeManager.ThemeChanged -= OnThemeChanged;
        }

        private void OnThemeChanged(object? sender, System.EventArgs e)
        {
            Dispatcher.Invoke(UpdateThemeButtonLabel);
        }

        private void UpdateThemeButtonLabel()
        {
            if (ThemeToggleButton != null)
            {
                ThemeToggleButton.Content = ThemeManager.GetQuickToggleLabel();
            }
        }

        private void ThemeToggle_Click(object sender, RoutedEventArgs e)
        {
            ThemeManager.ToggleTheme();
            UpdateThemeButtonLabel();
        }

        private void DodajGospodarstwo_Click(object sender, RoutedEventArgs e)
        {
            NavigationService?.Navigate(new TworzenieGospodarstwaPage());
        }
    }
}