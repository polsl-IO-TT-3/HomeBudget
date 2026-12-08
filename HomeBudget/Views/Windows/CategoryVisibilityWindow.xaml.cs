using System.Windows;
using HomeBudget.Models;
using HomeBudget.Services;

namespace HomeBudget;

public partial class CategoryVisibilityWindow : Window
{
    private sealed class Row(KategoriaBudzetu category)
    {
        public KategoriaBudzetu Category { get; } = category;
        public bool Summary { get; set; } = category.IsVisibleInSummary;
        public bool Card { get; set; } = category.ShowAsSeparateCard;
    }

    private readonly BudgetTransactions _budget;
    private readonly List<Row> _rows;

    internal CategoryVisibilityWindow(BudgetTransactions budget)
    {
        InitializeComponent();
        _budget = budget;
        _rows = budget.Categories.Select(category => new Row(category)).ToList();
        Rows.ItemsSource = _rows;
    }

    private void Save_Click(object sender, RoutedEventArgs e)
    {
        var error = _budget.SaveCategoryVisibility(_rows.Select(row => (row.Category, row.Summary, row.Card)));
        if (error is null) DialogResult = true;
        else Error.Text = error;
    }
}
