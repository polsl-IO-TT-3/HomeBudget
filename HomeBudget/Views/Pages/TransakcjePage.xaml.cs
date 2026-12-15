using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using HomeBudget.Models;

namespace HomeBudget
{
    public partial class TransakcjePage : Page
    {
        private readonly DashboardViewModel _viewModel;

        public TransakcjePage(DashboardViewModel viewModel)
        {
            InitializeComponent();
            _viewModel = viewModel;
            DataContext = viewModel;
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

        private void OpenEditTransactionDialog(WidokTransakcji? widok)
        {
            if (widok == null) return;

            var okno = new TransakcjaWindow(_viewModel.LoggedInWorkspace, widok.Source, widok.Date)
            {
                Owner = Window.GetWindow(this)
            };

            if (okno.ShowDialog() == true && okno.ZapisanaTransakcja != null)
            {
                _viewModel.RefreshDashboard();
                _viewModel.StatusMessage = okno.KomunikatPoZapisie
                    ?? $"Zaktualizowano transakcję: „{okno.ZapisanaTransakcja.Title}” ({okno.ZapisanaTransakcja.Amount:N2} zł).";
            }
        }

        private void OpenEditSelectedTransaction_Click(object sender, RoutedEventArgs e)
        {
            OpenEditTransactionDialog(_viewModel.SelectedTransaction);
        }

        private void TransactionsGrid_PreviewKeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Delete && _viewModel.SelectedTransaction != null)
            {
                _viewModel.DeleteSelectedTransaction();
                e.Handled = true;
            }
        }

        private void TransactionsGrid_MouseDoubleClick(object sender, MouseButtonEventArgs e)
        {
            if (sender is DataGrid grid && grid.SelectedItem is WidokTransakcji widok)
            {
                if (e.OriginalSource is FrameworkElement src && src.DataContext is WidokTransakcji)
                {
                    OpenEditTransactionDialog(widok);
                }
            }
        }
    }
}
