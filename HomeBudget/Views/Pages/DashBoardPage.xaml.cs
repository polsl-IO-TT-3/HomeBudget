using System.Windows;
using System.Windows.Controls;
using HomeBudget.Models;

namespace HomeBudget
{
    public partial class DashboardPage : Page
    {
        private readonly DashboardViewModel _viewModel;

        public DashboardPage(Gospodarstwo gospodarstwo)
        {
            InitializeComponent();
            _viewModel = new DashboardViewModel(
                gospodarstwo,
                navigateLogout: () =>
                {
                    if (NavigationService != null)
                    {
                        NavigationService.Navigate(new ListaGospodarstwPage());
                        while (NavigationService.CanGoBack)
                        {
                            NavigationService.RemoveBackEntry();
                        }
                    }
                });

            DataContext = _viewModel;

            PanelPodgladuFrame.Navigate(new PanelPodgladuPage(_viewModel));
            TransakcjeFrame.Navigate(new TransakcjePage(_viewModel));
            WykresyFrame.Navigate(new WykresyPage(_viewModel));
            KategorieFrame.Navigate(new KategoriePage(_viewModel));
            ProfileFrame.Navigate(new ProfilePage(_viewModel));
            UstawieniaFrame.Navigate(new UstawieniaPage(_viewModel));

            Loaded += (s, e) =>
            {
                var okno = Window.GetWindow(this);
                if (okno != null)
                {
                    okno.Title = $"Budżet domowy — {gospodarstwo.Nazwa}";
                }
            };
        }

        private void OpenAddExpense_Click(object sender, RoutedEventArgs e)
        {
            var okno = new TransakcjaWindow(
                _viewModel.LoggedInWorkspace,
                edytowanaTransakcja: null,
                occurrenceDate: null,
                domyslnyTyp: TypTransakcji.Wydatek)
            {
                Owner = Window.GetWindow(this)
            };

            if (okno.ShowDialog() == true && okno.ZapisanaTransakcja != null)
            {
                _viewModel.RefreshDashboard();
                _viewModel.StatusMessage = okno.KomunikatPoZapisie
                    ?? $"Dodano wydatek: „{okno.ZapisanaTransakcja.Title}” ({okno.ZapisanaTransakcja.Amount:N2} zł).";
            }
        }

        private void OpenAddIncome_Click(object sender, RoutedEventArgs e)
        {
            var okno = new TransakcjaWindow(
                _viewModel.LoggedInWorkspace,
                edytowanaTransakcja: null,
                occurrenceDate: null,
                domyslnyTyp: TypTransakcji.Przychod)
            {
                Owner = Window.GetWindow(this)
            };

            if (okno.ShowDialog() == true && okno.ZapisanaTransakcja != null)
            {
                _viewModel.RefreshDashboard();
                _viewModel.StatusMessage = okno.KomunikatPoZapisie
                    ?? $"Dodano przychód: „{okno.ZapisanaTransakcja.Title}” ({okno.ZapisanaTransakcja.Amount:N2} zł).";
            }
        }
    }
}
