using System.Windows;
using System.Windows.Controls;
using HomeBudget.Services;
using HomeBudget.Models;

namespace HomeBudget;

public partial class CategoriesPage : UserControl
{
    private readonly BudgetTransactions _controller;

    internal CategoriesPage(BudgetTransactions controller)
    {
        InitializeComponent();
        _controller = controller;
        DataContext = controller;
    }

    private void AddCategory_Click(object sender, RoutedEventArgs e) => OpenCategory(null);

    private void Visibility_Click(object sender, RoutedEventArgs e) =>
        new CategoryVisibilityWindow(_controller) { Owner = Window.GetWindow(this) }.ShowDialog();

    private void EditCategory_Click(object sender, RoutedEventArgs e)
    {
        if (_controller.SelectedLimitCategory is { } category) OpenCategory(category);
    }

    private void SaveLimit_Click(object sender, RoutedEventArgs e) => _controller.SetCategoryLimit();

    private void ClearLimit_Click(object sender, RoutedEventArgs e)
    {
        _controller.NewLimitAmountText = "0";
        _controller.SetCategoryLimit();
    }

    private void Summary_Click(object sender, RoutedEventArgs e) => SetVisibility((CheckBox)sender, false);

    private void SeparateCard_Click(object sender, RoutedEventArgs e) => SetVisibility((CheckBox)sender, true);

    private void SetVisibility(CheckBox checkBox, bool separateCard)
    {
        if (_controller.SelectedLimitCategory is { } category)
            _controller.SetCategoryVisibility(category, checkBox.IsChecked == true, separateCard);
    }

    private void OpenCategory(KategoriaBudzetu? category) =>
        new CategoryWindow(_controller, category, null) { Owner = Window.GetWindow(this) }.ShowDialog();
}
