using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using HomeBudget.Components;
using HomeBudget.Services;


namespace HomeBudget;

public partial class TransactionsPage : UserControl
{
    private readonly BudgetTransactions _controller;


    internal TransactionsPage(BudgetTransactions controller, DashboardSession session)
    {
        InitializeComponent();
        _controller = controller;
        MonthControls.DataContext = session;
        DataContext = controller;
    }

    private void AddExpense_Click(object sender, RoutedEventArgs e) => OpenNewTransaction(false);

    private void AddIncome_Click(object sender, RoutedEventArgs e) => OpenNewTransaction(true);

    private void OpenNewTransaction(bool income)
    {
        new EditTransactionWindow(_controller, null, income) { Owner = Window.GetWindow(this) }.ShowDialog();
    }

    private void TransactionRow_DoubleClick(object sender, MouseButtonEventArgs e)
    {
        if (sender is not DataGridRow { Item: WidokTransakcji row }) return;
        _controller.SelectedTransaction = row;
        e.Handled = true;
        EditTransaction_Click(sender, e);
    }
    private void EditTransaction_Click(object sender, RoutedEventArgs e)
    {
        if (_controller.SelectedTransaction is not { } selected)
            return;

        var dialog = new EditTransactionWindow(_controller, selected)
        {
            Owner = Window.GetWindow(this)
        };
        dialog.ShowDialog();
    }

    private void DeleteTransaction_Click(object sender, RoutedEventArgs e)
    {
        if (_controller.SelectedTransaction is not { } selected)
            return;

        bool includeFutureMonths = false;
        if (selected.IsRecurring)
        {
            var dialog = new DeleteTransactionWindow(selected.Title, selected.Date, selected.Amount)
            {
                Owner = Window.GetWindow(this)
            };
            if (dialog.ShowDialog() != true)
                return;

            includeFutureMonths = dialog.IncludeFutureMonths;
        }

        _controller.DeleteSelectedTransaction(includeFutureMonths);
    }

}
