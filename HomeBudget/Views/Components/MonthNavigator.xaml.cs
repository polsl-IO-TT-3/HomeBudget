using System.Windows;
using System.Windows.Controls;
using HomeBudget.Services;

namespace HomeBudget.Components;

public partial class MonthNavigator : UserControl
{
    public MonthNavigator() => InitializeComponent();

    private void PreviousMonth_Click(object sender, RoutedEventArgs e) => ChangeMonth(-1);

    private void NextMonth_Click(object sender, RoutedEventArgs e) => ChangeMonth(1);

    private void ChangeMonth(int offset)
    {
        if (DataContext is DashboardSession session)
            session.ChangeMonth(offset);
    }
}
