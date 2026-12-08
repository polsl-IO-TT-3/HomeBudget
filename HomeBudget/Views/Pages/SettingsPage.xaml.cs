using System.Diagnostics;
using System.IO;
using HomeBudget.Models;
using Microsoft.Win32;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using HomeBudget.Components;
using HomeBudget.Services;

namespace HomeBudget;

public partial class SettingsPage : UserControl
{
    private readonly DashboardSession _session;

    private readonly Func<string?> _restoreReminders;
    private readonly RoutedEventHandler _export;

    internal SettingsPage(DashboardSession session, Func<string?> restoreReminders, RoutedEventHandler export)
    {
        InitializeComponent();
        _session = session;
        _restoreReminders = restoreReminders;
        _export = export;
        BudgetThreshold.Value = session.Workspace.ProgOstrzezeniaBudzetu;
        DaysAhead.Value = session.Workspace.DniPrzedPlatnoscia;
        DatabasePath.Text = session.DatabasePath;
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

    private void RestoreReminders_Click(object sender, RoutedEventArgs e) =>
        Result.Text = _restoreReminders() ?? "Przywrócono powiadomienia.";

    private void ResetColors_Click(object sender, RoutedEventArgs e)
    {
        SetColor(WarningColor, Gospodarstwo.DomyslnyKolorOstrzezenia);
        SetColor(ExceededColor, Gospodarstwo.DomyslnyKolorPrzekroczenia);
        SetColor(PaymentColor, Gospodarstwo.DomyslnyKolorPlatnosci);
        Result.Text = "Przywrócono domyślne kolory. Zapisz ustawienia, aby je zastosować.";
    }

    private void Export_Click(object sender, RoutedEventArgs e) => _export(sender, e);

    private void ChooseFolder_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFolderDialog
        {
            Title = "Wybierz folder danych HomeBudget",
            InitialDirectory = Path.GetDirectoryName(_session.DatabasePath)!
        };
        if (dialog.ShowDialog(Window.GetWindow(this)) == true) ChangeFolder(dialog.FolderName);
    }

    private void DefaultFolder_Click(object sender, RoutedEventArgs e) => ChangeFolder(BazaDanych.DomyslnyKatalog);

    private void ChangeFolder(string folder)
    {
        try
        {
            string target = Path.GetFullPath(Path.Combine(folder, Path.GetFileName(_session.DatabasePath)));
            if (string.Equals(target, _session.DatabasePath, StringComparison.OrdinalIgnoreCase))
            {
                StorageResult.Text = "Aplikacja już korzysta z tego folderu.";
                return;
            }

            bool openExisting = File.Exists(target);
            string message = openExisting
                ? "W tym folderze jest już plik gospodarstw. Po potwierdzeniu aplikacja otworzy dane z tego pliku i wróci do listy gospodarstw."
                : "Aplikacja skopiuje wszystkie gospodarstwa do wybranego folderu i wróci do listy gospodarstw.";
            if (Window.GetWindow(this) is MainWindow window &&
                MessageBox.Show(window, message, "Zmiana lokalizacji danych", MessageBoxButton.YesNo,
                    MessageBoxImage.Question, MessageBoxResult.No) == MessageBoxResult.Yes)
                window.ZmienLokalizacjeBazy(folder, openExisting);
        }
        catch (Exception ex) { StorageResult.Text = ex.Message; }
    }

    private void OpenFolder_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            Process.Start(new ProcessStartInfo(Path.GetDirectoryName(_session.DatabasePath)!) { UseShellExecute = true });
        }
        catch (Exception ex) { StorageResult.Text = ex.Message; }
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
        var previous = (workspace.ProgOstrzezeniaBudzetu, workspace.DniPrzedPlatnoscia, workspace.ProgOstrzezeniaLimitu, workspace.LimityTylkoRaz, workspace.PlatnosciTylkoRaz, workspace.KolorOstrzezeniaLimitu,
            workspace.KolorPrzekroczeniaLimitu, workspace.KolorPrzypomnieniaPlatnosci);
        workspace.ProgOstrzezeniaBudzetu = (int)BudgetThreshold.Value;
        workspace.DniPrzedPlatnoscia = (int)DaysAhead.Value;
        workspace.ProgOstrzezeniaLimitu = threshold;
        workspace.LimityTylkoRaz = LimitsOnce.IsChecked == true;
        workspace.PlatnosciTylkoRaz = PaymentsOnce.IsChecked == true;
        workspace.KolorOstrzezeniaLimitu = (string)WarningColor.Tag;
        workspace.KolorPrzekroczeniaLimitu = (string)ExceededColor.Tag;
        workspace.KolorPrzypomnieniaPlatnosci = (string)PaymentColor.Tag;
        var error = _session.Save();
        Result.Text = error ?? "Zapisano ustawienia.";
        if (error is null) _session.Refresh();
        else (workspace.ProgOstrzezeniaBudzetu, workspace.DniPrzedPlatnoscia, workspace.ProgOstrzezeniaLimitu, workspace.LimityTylkoRaz, workspace.PlatnosciTylkoRaz, workspace.KolorOstrzezeniaLimitu,
            workspace.KolorPrzekroczeniaLimitu, workspace.KolorPrzypomnieniaPlatnosci) = previous;
    }
}
