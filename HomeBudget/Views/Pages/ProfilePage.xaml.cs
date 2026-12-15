using System.Windows;
using System.Windows.Controls;
using HomeBudget.Models;

namespace HomeBudget
{
    public partial class ProfilePage : Page
    {
        private readonly DashboardViewModel _viewModel;

        public ProfilePage(DashboardViewModel viewModel)
        {
            InitializeComponent();
            _viewModel = viewModel;
            DataContext = viewModel;
        }

        private void OpenAddMember_Click(object sender, RoutedEventArgs e)
        {
            var okno = new ProfilWindow(_viewModel.LoggedInWorkspace)
            {
                Owner = Window.GetWindow(this)
            };

            if (okno.ShowDialog() == true && okno.ZapisanyProfil != null)
            {
                _viewModel.RefreshDashboard();
                _viewModel.StatusMessage = $"Dodano członka gospodarstwa: {okno.ZapisanyProfil.Nazwa}.";
            }
        }

        private void EditMember_Click(object sender, RoutedEventArgs e)
        {
            if (sender is not FrameworkElement fe || fe.Tag is not ProfilDomownika profil) return;

            var okno = new ProfilWindow(_viewModel.LoggedInWorkspace, profil)
            {
                Owner = Window.GetWindow(this)
            };

            if (okno.ShowDialog() == true)
            {
                _viewModel.RefreshDashboard();
                _viewModel.StatusMessage = okno.CzyUsunieto
                    ? "Usunięto członka gospodarstwa."
                    : $"Zaktualizowano dane członka gospodarstwa: {profil.Nazwa}.";
            }
        }
    }
}
