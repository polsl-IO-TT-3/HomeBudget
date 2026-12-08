using System.Globalization;
using System.Windows;

namespace HomeBudget.Components;

public partial class DeleteTransactionWindow : Window
{
    internal DeleteTransactionWindow(string transactionTitle, DateTime date, decimal amount)
    {
        InitializeComponent();

        var culture = CultureInfo.GetCultureInfo("pl-PL");
        TransactionTitleText.Text = transactionTitle;
        MonthText.Text = date.ToString("MMMM yyyy", culture);
        AmountText.Text = $"{amount.ToString("N2", culture)} zł";
    }

    internal bool IncludeFutureMonths { get; private set; }

    private void DeleteThisMonth_Click(object sender, RoutedEventArgs e) => DialogResult = true;

    private void DeleteFutureMonths_Click(object sender, RoutedEventArgs e)
    {
        IncludeFutureMonths = true;
        DialogResult = true;
    }
}
