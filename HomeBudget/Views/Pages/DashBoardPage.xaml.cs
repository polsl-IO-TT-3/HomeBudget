using System;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using HomeBudget.Models;

namespace HomeBudget
{
    public partial class DashboardPage : Page
    {
        private readonly DashboardViewModel _viewModel;

        public DashboardPage(Gospodarstwo gospodarstwo)
        {
            InitializeComponent();
            _viewModel = new DashboardViewModel(
                gospodarstwo,
                navigateLogout: () =>
                {
                    if (NavigationService != null)
                    {
                        NavigationService.Navigate(new ListaGospodarstwPage());
                        while (NavigationService.CanGoBack)
                        {
                            NavigationService.RemoveBackEntry();
                        }
                    }
                });

            DataContext = _viewModel;

            PanelPodgladuFrame.Navigate(new PanelPodgladuPage(_viewModel));
            TransakcjeFrame.Navigate(new TransakcjePage(_viewModel));
            WykresyFrame.Navigate(new WykresyPage(_viewModel));
            KategorieFrame.Navigate(new KategoriePage(_viewModel));
            ProfileFrame.Navigate(new ProfilePage(_viewModel));
            UstawieniaFrame.Navigate(new UstawieniaPage(_viewModel));

            _viewModel.AmountsChanged += (s, e) => AdjustWindowWidthForAmounts();

            Loaded += (s, e) =>
            {
                var okno = Window.GetWindow(this);
                if (okno != null)
                {
                    okno.Title = $"Budżet domowy — {gospodarstwo.Nazwa}";
                }
                AdjustWindowWidthForAmounts();
            };
        }

        private void AdjustWindowWidthForAmounts()
        {
            var okno = Window.GetWindow(this);
            if (okno == null || okno.WindowState == WindowState.Maximized) return;

            string sample = _viewModel.LongestAmountDisplayText;
            if (string.IsNullOrWhiteSpace(sample)) return;

            var dpi = VisualTreeHelper.GetDpi(okno);
            var formatted = new FormattedText(
                sample,
                new CultureInfo("pl-PL"),
                FlowDirection.LeftToRight,
                new Typeface(okno.FontFamily, okno.FontStyle, FontWeights.SemiBold, okno.FontStretch),
                14.0,
                Brushes.Black,
                dpi.PixelsPerDip);

            const double normalAmountWidth = 105.0;
            double extraPx = Math.Max(0.0, formatted.Width - normalAmountWidth);
            if (extraPx <= 1.0) return;

            var workArea = SystemParameters.WorkArea;
            double maxAllowedWidth = Math.Max(okno.MinWidth, workArea.Width - 24.0);
            double desiredWidth = Math.Min(maxAllowedWidth, 1200.0 + (extraPx * 3.4));

            if (desiredWidth > okno.Width + 4.0)
            {
                double delta = desiredWidth - okno.Width;
                okno.Width = desiredWidth;
                double newLeft = okno.Left - (delta / 2.0);
                okno.Left = Math.Clamp(newLeft, workArea.Left + 8.0, Math.Max(workArea.Left + 8.0, workArea.Right - okno.Width - 8.0));
            }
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
    }
}
