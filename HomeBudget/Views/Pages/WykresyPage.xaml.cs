using System.Windows.Controls;
using HomeBudget.Models;

namespace HomeBudget
{
    public partial class WykresyPage : Page
    {
        public WykresyPage(DashboardViewModel viewModel)
        {
            InitializeComponent();
            DataContext = viewModel;
        }
    }
}
