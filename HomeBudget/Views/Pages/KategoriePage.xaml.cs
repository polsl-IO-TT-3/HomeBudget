using System.Windows;
using System.Windows.Controls;
using HomeBudget.Models;

namespace HomeBudget
{
    public partial class KategoriePage : Page
    {
        private readonly DashboardViewModel _viewModel;

        public KategoriePage(DashboardViewModel viewModel)
        {
            InitializeComponent();
            _viewModel = viewModel;
            DataContext = viewModel;
        }

        private void OpenAddCategory_Click(object sender, RoutedEventArgs e)
        {
            var okno = new KategoriaWindow(_viewModel.LoggedInWorkspace)
            {
                Owner = Window.GetWindow(this)
            };

            if (okno.ShowDialog() == true && okno.ZapisanaKategoria != null)
            {
                _viewModel.RefreshDashboard();
                _viewModel.SelectedCategoryForLimit = okno.ZapisanaKategoria;
                _viewModel.StatusMessage = $"Utworzono kategorię: {okno.ZapisanaKategoria.DisplayName} (od razu widoczna w Panelu podglądu).";
            }
        }

        private void SelectCategoryTile_Click(object sender, RoutedEventArgs e)
        {
            if (sender is FrameworkElement fe && fe.Tag is KategoriaBudzetu kat)
            {
                _viewModel.SelectedCategoryForLimit = kat;
            }
        }

        private void CategoryVisibilityInline_Click(object sender, RoutedEventArgs e)
        {
            _viewModel.SaveCategoryVisibilityChanges();
        }

        private void EditSelectedCategory_Click(object sender, RoutedEventArgs e)
        {
            var kat = _viewModel.SelectedCategoryForLimit;
            if (kat == null) return;

            var okno = new KategoriaWindow(_viewModel.LoggedInWorkspace, kat)
            {
                Owner = Window.GetWindow(this)
            };

            if (okno.ShowDialog() == true)
            {
                _viewModel.RefreshDashboard();
                if (!okno.CzyUsunieto)
                {
                    _viewModel.SelectedCategoryForLimit = kat;
                    _viewModel.StatusMessage = $"Zaktualizowano kategorię: {kat.DisplayName}.";
                }
                else
                {
                    _viewModel.StatusMessage = "Usunięto wybraną kategorię.";
                }
            }
        }

        private void OpenCategoryVisibility_Click(object sender, RoutedEventArgs e)
        {
            var okno = new WidocznoscKategoriiWindow(_viewModel.LoggedInWorkspace)
            {
                Owner = Window.GetWindow(this)
            };

            if (okno.ShowDialog() == true)
            {
                _viewModel.RefreshDashboard();
                _viewModel.StatusMessage = "Zaktualizowano ustawienia wyświetlania kategorii na Panelu podglądu.";
            }
        }
    }
}
