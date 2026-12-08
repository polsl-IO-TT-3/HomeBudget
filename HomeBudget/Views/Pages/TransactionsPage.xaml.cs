using System.Windows;
using System.Windows.Controls;
using HomeBudget.Components;
using HomeBudget.Services;
using HomeBudget.Models;

namespace HomeBudget;

public partial class TransactionsPage : UserControl
{
    private readonly BudgetTransactions _controller;

    internal TransactionsPage(BudgetTransactions controller)
    {
        InitializeComponent();
        _controller = controller;
        DataContext = controller;
    }

    private void AddTransaction_Click(object sender, RoutedEventArgs e)
    {
        new EditTransactionWindow(_controller, null) { Owner = Window.GetWindow(this) }.ShowDialog();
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
