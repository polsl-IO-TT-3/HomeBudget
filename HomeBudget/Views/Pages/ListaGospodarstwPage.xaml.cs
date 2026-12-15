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
            Loaded += (s, e) =>
            {
                var okno = Window.GetWindow(this);
                if (okno != null) okno.Title = "Budżet domowy";
            };
        }

        private void DodajGospodarstwo_Click(object sender, RoutedEventArgs e)
        {
            NavigationService?.Navigate(new TworzenieGospodarstwaPage());
        }
    }
}