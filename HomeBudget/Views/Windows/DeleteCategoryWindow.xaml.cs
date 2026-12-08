using System.Windows;

namespace HomeBudget.Components;

public partial class DeleteCategoryWindow : Window
{
    internal DeleteCategoryWindow(string categoryName)
    {
        InitializeComponent();
        CategoryNameText.Text = categoryName;
    }

    private void Delete_Click(object sender, RoutedEventArgs e) => DialogResult = true;
}
