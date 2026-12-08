using System.Windows.Media;
using HomeBudget.Components;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using HomeBudget.Services;
using Microsoft.Win32;

namespace HomeBudget;

public partial class DashboardPage : UserControl
{
    private readonly DashboardSession _session;
    private readonly BudgetPreviewPage _preview;
    private readonly Action _logout;
    private readonly BudgetTransactions _transactions;

    internal DashboardPage(DashboardSession session, Action logout)
    {
        InitializeComponent();
        _session = session;
        _logout = logout;
        _preview = new BudgetPreviewPage(session);
        _transactions = new BudgetTransactions(session);

        PreviewTab.Content = _preview;
        TransactionsTab.Content = new TransactionsPage(_transactions, session);
        CategoriesTab.Content = new CategoriesPage(_transactions);
        ProfilesTab.Content = new ProfilesPage(session);
        SettingsTab.Content = new SettingsPage(session, _preview.RestoreReminders, ExportBackup_Click);
        ReminderList.ItemsSource = _preview.Reminders;
        DataContext = session;
        var appearance = session.Workspace.Avatar;
        var photo = AvatarEditor.ReadPhoto(appearance.Image);
        HouseholdAvatar.Background = photo is null
            ? (Brush)new BrushConverter().ConvertFromString(appearance.Color)!
            : new ImageBrush(photo) { Stretch = Stretch.UniformToFill };
        HouseholdGlyph.Foreground = ColorPickerWindow.Contrast(appearance.Color);
        HouseholdGlyph.Text = photo is not null ? "" : string.IsNullOrEmpty(appearance.Icon)
            ? AvatarEditor.Initials(session.Workspace.Nazwa) : appearance.Icon;
    }

    private void QuickExpense_Click(object sender, RoutedEventArgs e) => OpenQuickTransaction(false);

    private void QuickIncome_Click(object sender, RoutedEventArgs e) => OpenQuickTransaction(true);

    private void OpenQuickTransaction(bool income)
    {
        new EditTransactionWindow(_transactions, null, income) { Owner = Window.GetWindow(this) }.ShowDialog();
    }

    private void ExportBackup_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new SaveFileDialog
        {
            FileName = $"Budzet_{_session.Workspace.Nazwa}_{_session.SelectedMonth:yyyy_MM}.json",
            Filter = "Plik JSON (*.json)|*.json"
        };

        if (dialog.ShowDialog(Window.GetWindow(this)) != true)
            return;

        try
        {
            _session.Export(dialog.FileName);
            _session.StatusMessage = $"Wyeksportowano dane do pliku {Path.GetFileName(dialog.FileName)}.";
        }
        catch (Exception ex)
        {
            _session.StatusMessage = ex.Message;
        }
    }

    private void Logout_Click(object sender, RoutedEventArgs e) => _logout();

    private void PayReminder_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button { DataContext: PrzypomnienieItem reminder })
            _preview.MarkPaid(reminder);
    }

    private void DismissReminder_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button { DataContext: PrzypomnienieItem item })
            _preview.DismissReminder(item);
    }
}
