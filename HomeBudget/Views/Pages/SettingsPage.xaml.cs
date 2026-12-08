using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using HomeBudget.Components;
using HomeBudget.Services;

namespace HomeBudget;

public partial class SettingsPage : UserControl
{
    private readonly DashboardSession _session;

    internal SettingsPage(DashboardSession session)
    {
        InitializeComponent();
        _session = session;
        LimitThreshold.Text = session.Workspace.ProgOstrzezeniaLimitu.ToString();
        LimitsOnce.IsChecked = session.Workspace.LimityTylkoRaz;
        LimitsAlways.IsChecked = !session.Workspace.LimityTylkoRaz;
        PaymentsOnce.IsChecked = session.Workspace.PlatnosciTylkoRaz;
        PaymentsAlways.IsChecked = !session.Workspace.PlatnosciTylkoRaz;
        SetColor(WarningColor, session.Workspace.KolorOstrzezeniaLimitu);
        SetColor(ExceededColor, session.Workspace.KolorPrzekroczeniaLimitu);
        SetColor(PaymentColor, session.Workspace.KolorPrzypomnieniaPlatnosci);
    }

    private static void SetColor(Button button, string color)
    {
        button.Tag = color;
        button.Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString(color));
        button.Foreground = ColorPickerWindow.Contrast(color);
    }

    private void ChooseColor_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not Button { Tag: string color } button) return;
        var dialog = new ColorPickerWindow(color) { Owner = Window.GetWindow(this) };
        if (dialog.ShowDialog() == true) SetColor(button, dialog.SelectedColor);
    }

    private void Save_Click(object sender, RoutedEventArgs e)
    {
        if (!int.TryParse(LimitThreshold.Text, out int threshold) || threshold is < 1 or > 99)
        {
            Result.Text = "Wpisz próg od 1 do 99%.";
            LimitThreshold.Focus();
            LimitThreshold.SelectAll();
            return;
        }

        var workspace = _session.Workspace;
        var previous = (workspace.ProgOstrzezeniaLimitu, workspace.LimityTylkoRaz, workspace.PlatnosciTylkoRaz, workspace.KolorOstrzezeniaLimitu,
            workspace.KolorPrzekroczeniaLimitu, workspace.KolorPrzypomnieniaPlatnosci);
        workspace.ProgOstrzezeniaLimitu = threshold;
        workspace.LimityTylkoRaz = LimitsOnce.IsChecked == true;
        workspace.PlatnosciTylkoRaz = PaymentsOnce.IsChecked == true;
        workspace.KolorOstrzezeniaLimitu = (string)WarningColor.Tag;
        workspace.KolorPrzekroczeniaLimitu = (string)ExceededColor.Tag;
        workspace.KolorPrzypomnieniaPlatnosci = (string)PaymentColor.Tag;
        var error = _session.Save();
        Result.Text = error ?? "Zapisano ustawienia.";
        if (error is null) _session.Refresh();
        else (workspace.ProgOstrzezeniaLimitu, workspace.LimityTylkoRaz, workspace.PlatnosciTylkoRaz, workspace.KolorOstrzezeniaLimitu,
            workspace.KolorPrzekroczeniaLimitu, workspace.KolorPrzypomnieniaPlatnosci) = previous;
    }
}
