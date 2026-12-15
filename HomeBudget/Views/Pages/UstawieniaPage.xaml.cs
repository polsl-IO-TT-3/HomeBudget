using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using HomeBudget.Models;
using HomeBudget.Services;

namespace HomeBudget
{
    public partial class UstawieniaPage : Page
    {
        private static readonly string[] CriticalPresetColors = { "#DC2626", "#E11D48", "#EA580C", "#9333EA", "#1D4ED8", "#0F172A" };
        private static readonly string[] WarningPresetColors = { "#F59E0B", "#EAB308", "#0284C7", "#0D9488", "#7C3AED", "#EC4899" };

        private readonly DashboardViewModel _viewModel;
        private WrapPanel? _criticalColorsPanel;
        private WrapPanel? _warningColorsPanel;

        public UstawieniaPage(DashboardViewModel viewModel)
        {
            InitializeComponent();
            _viewModel = viewModel;
            DataContext = viewModel;
            _viewModel.SettingsReloaded += (s, e) => BuildAlertColorPickers();
            Loaded += (_, _) =>
            {
                ThemeManager.ThemeChanged += OnThemeChanged;
                BuildAlertColorPickers();
            };
            Unloaded += (_, _) => ThemeManager.ThemeChanged -= OnThemeChanged;
        }

        private void OnThemeChanged(object? sender, EventArgs e)
        {
            Dispatcher.Invoke(BuildAlertColorPickers);
        }

        private void CriticalColorsPanel_Loaded(object sender, RoutedEventArgs e)
        {
            _criticalColorsPanel = sender as WrapPanel;
            BuildAlertColorPickers();
        }

        private void WarningColorsPanel_Loaded(object sender, RoutedEventArgs e)
        {
            _warningColorsPanel = sender as WrapPanel;
            BuildAlertColorPickers();
        }

        private void BuildAlertColorPickers()
        {
            if (_criticalColorsPanel != null)
            {
                BuildAlertColorRow(
                    _criticalColorsPanel,
                    CriticalPresetColors,
                    _viewModel.CriticalAccentHex,
                    newHex =>
                    {
                        _viewModel.CriticalAccentHex = newHex;
                        _viewModel.StatusMessage = "Zaktualizowano kolor alertów krytycznych.";
                        BuildAlertColorPickers();
                    });
            }

            if (_warningColorsPanel != null)
            {
                BuildAlertColorRow(
                    _warningColorsPanel,
                    WarningPresetColors,
                    _viewModel.WarningAccentHex,
                    newHex =>
                    {
                        _viewModel.WarningAccentHex = newHex;
                        _viewModel.StatusMessage = "Zaktualizowano kolor ostrzeżeń i nadchodzących przypomnień.";
                        BuildAlertColorPickers();
                    });
            }
        }

        private void BuildAlertColorRow(WrapPanel panel, string[] presets, string currentHex, Action<string> onSelected)
        {
            if (panel == null) return;
            panel.Children.Clear();

            bool isCustom = !presets.Any(p => string.Equals(p, currentHex, StringComparison.OrdinalIgnoreCase));

            Brush selectedRing = TryFindResource("TextHeadingBrush") as Brush ?? new SolidColorBrush((Color)ColorConverter.ConvertFromString("#0F172A"));
            Brush subtleBorder = TryFindResource("BorderBrush") as Brush ?? new SolidColorBrush((Color)ColorConverter.ConvertFromString("#CBD5E1"));

            foreach (string hex in presets)
            {
                bool isSelected = string.Equals(hex, currentHex, StringComparison.OrdinalIgnoreCase);
                var swatch = new Border
                {
                    Width = 28,
                    Height = 28,
                    CornerRadius = new CornerRadius(14),
                    Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString(hex)),
                    BorderBrush = isSelected ? selectedRing : subtleBorder,
                    BorderThickness = new Thickness(isSelected ? 2.5 : 1),
                    Margin = new Thickness(0, 0, 8, 4),
                    Cursor = Cursors.Hand
                };

                swatch.MouseLeftButtonDown += (s, e) => onSelected(hex);
                panel.Children.Add(swatch);
            }

            Brush customBg = TryFindResource("SubtleSurfaceBrush") as Brush ?? new SolidColorBrush((Color)ColorConverter.ConvertFromString("#F8FAFC"));
            Brush plusFg = TryFindResource("TextPrimaryBrush") as Brush ?? new SolidColorBrush((Color)ColorConverter.ConvertFromString("#1E293B"));
            if (isCustom)
            {
                try
                {
                    Color c = (Color)ColorConverter.ConvertFromString(currentHex);
                    customBg = new SolidColorBrush(c);
                    double lum = 0.299 * c.R + 0.587 * c.G + 0.114 * c.B;
                    plusFg = lum < 140 ? Brushes.White : new SolidColorBrush((Color)ColorConverter.ConvertFromString("#0F172A"));
                }
                catch { }
            }

            var plusSwatch = new Border
            {
                Width = 28,
                Height = 28,
                CornerRadius = new CornerRadius(14),
                Background = customBg,
                BorderBrush = isCustom ? selectedRing : (TryFindResource("BorderMutedBrush") as Brush ?? new SolidColorBrush((Color)ColorConverter.ConvertFromString("#64748B"))),
                BorderThickness = new Thickness(isCustom ? 2.5 : 1.4),
                Margin = new Thickness(0, 0, 8, 4),
                Cursor = Cursors.Hand,
                ToolTip = "Wybierz własny kolor przypomnień z Color Pickera",
                Child = new System.Windows.Shapes.Path
                {
                    Data = Geometry.Parse("M 5,0 L 5,10 M 0,5 L 10,5"),
                    Width = 10,
                    Height = 10,
                    Stroke = plusFg,
                    StrokeThickness = 2,
                    StrokeStartLineCap = PenLineCap.Round,
                    StrokeEndLineCap = PenLineCap.Round,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    VerticalAlignment = VerticalAlignment.Center
                }
            };

            plusSwatch.MouseLeftButtonDown += (s, e) =>
            {
                var picker = new ColorPickerWindow(currentHex)
                {
                    Owner = Window.GetWindow(this)
                };
                if (picker.ShowDialog() == true)
                {
                    onSelected(picker.SelectedHexColor);
                }
            };

            panel.Children.Add(plusSwatch);
        }

        private void ResetAlertColors_Click(object sender, RoutedEventArgs e)
        {
            _viewModel.ResetAlertColorsCommand.Execute(null);
            BuildAlertColorPickers();
        }

        private void EditHousehold_Click(object sender, RoutedEventArgs e)
        {
            if (Window.GetWindow(this) is not MainWindow mainWindow) return;

            var editPage = new EdycjaGospodarstwaPage(
                _viewModel.LoggedInWorkspace,
                onFinished: saved =>
                {
                    if (mainWindow.MainFrame.CanGoBack)
                    {
                        mainWindow.MainFrame.GoBack();
                    }
                    else
                    {
                        mainWindow.MainFrame.Navigate(new DashboardPage(_viewModel.LoggedInWorkspace));
                    }

                    if (saved)
                    {
                        _viewModel.NotifyHouseholdUpdated();
                    }
                });

            mainWindow.MainFrame.Navigate(editPage);
        }

        private void DeleteHousehold_Click(object sender, RoutedEventArgs e)
        {
            var gospodarstwo = _viewModel.LoggedInWorkspace;
            var oknoUsuwania = new UsunGospodarstwoWindow(gospodarstwo)
            {
                Owner = Window.GetWindow(this)
            };

            if (oknoUsuwania.ShowDialog() == true)
            {
                _viewModel.Api.DeleteHousehold(gospodarstwo);
                _viewModel.LogoutCommand.Execute(null);
            }
        }
    }
}
