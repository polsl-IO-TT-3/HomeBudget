using System.Windows;
using HomeBudget.Services;

namespace HomeBudget
{
    public partial class WidocznoscKategoriiWindow : Window
    {
        private readonly IBudgetApi _api = BudgetApiProvider.Current;
        private readonly Gospodarstwo _gospodarstwo;

        public WidocznoscKategoriiWindow(Gospodarstwo gospodarstwo)
        {
            InitializeComponent();
            _gospodarstwo = gospodarstwo;
            CategoriesList.ItemsSource = _api.GetCategories(gospodarstwo);
        }

        private void Gotowe_Click(object sender, RoutedEventArgs e)
        {
            _api.SaveCategoriesVisibility(_gospodarstwo);
            DialogResult = true;
            Close();
        }
    }
}
