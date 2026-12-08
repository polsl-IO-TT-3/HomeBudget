using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using HomeBudget.Services;
using HomeBudget.Models;

namespace HomeBudget;

public partial class EditTransactionWindow : Window
{
    private static readonly CultureInfo PolishCulture = CultureInfo.GetCultureInfo("pl-PL");
    private readonly BudgetTransactions _controller;
    private readonly WidokTransakcji? _selected;
    private bool _invalidDate;

    internal EditTransactionWindow(BudgetTransactions controller, WidokTransakcji? transaction, bool income = false)
    {
        InitializeComponent();
        _controller = controller;
        _selected = transaction;

        string addLabel = income ? "Dodaj przychód" : "Dodaj wydatek";
        Title = transaction is null ? addLabel : "Edycja transakcji";
        TypeSelector.Visibility = transaction is null ? Visibility.Collapsed : Visibility.Visible;
        Heading.Text = Title;
        SaveButton.Content = transaction is null ? addLabel : "Zapisz";
        PersonInput.Items.Add("Wspólnie (całe gospodarstwo)");
        foreach (var name in controller.People) PersonInput.Items.Add(name);
        var person = transaction?.Person;
        if (!string.IsNullOrEmpty(person) && !controller.People.Contains(person))
            PersonInput.Items.Add(person);
        PersonInput.SelectedIndex = string.IsNullOrEmpty(person) ? 0 : PersonInput.Items.IndexOf(person);
        TitleInput.Text = transaction?.Title ?? string.Empty;
        AmountInput.Text = transaction?.Amount.ToString(PolishCulture) ?? string.Empty;
        DateInput.SelectedDate = transaction?.Date ?? controller.EntryDate;
        DateInput.SelectedDateChanged += (_, _) => _invalidDate = false;
        var categories = controller.GetCategoriesForEdit(transaction?.CategoryId ?? Guid.Empty).ToList();
        CategoryInput.ItemsSource = categories;
        CategoryInput.SelectedItem = transaction is null ? categories.FirstOrDefault() : categories.FirstOrDefault(category => category.Id == transaction.CategoryId);
        IncomeInput.IsChecked = transaction?.Type == TypTransakcji.Przychod || income; ExpenseInput.IsChecked = IncomeInput.IsChecked != true;
        RecurringInput.IsChecked = transaction?.IsRecurring == true;
        IntervalInput.ItemsSource = controller.RecurrenceOptions;
        IntervalInput.SelectedItem = controller.RecurrenceOptions.FirstOrDefault(option => option.Value == (transaction?.Source.RecurrenceInterval ?? CzestotliwoscCyklicznosci.CoMiesiac));
        if (transaction?.IsRecurring == true)
        {
            var month = transaction.Date.ToString("MMMM yyyy", PolishCulture);
            SeriesNotice.Text = $"Zmiany dotyczą tylko tego miesiąca ({month}).";
            SeriesNotice.Visibility = Visibility.Visible;
            DateInput.IsEnabled = false;
            FrequencyPanel.Visibility = Visibility.Collapsed;
            RecurringInput.Checked += (_, _) => SeriesNotice.Text = $"Zmiany dotyczą tylko tego miesiąca ({month}).";
            RecurringInput.Unchecked += (_, _) => SeriesNotice.Text = "Wybrane wystąpienie stanie się transakcją jednorazową.";
        }

        Loaded += (_, _) =>
        {
            TitleInput.Focus();
            TitleInput.SelectAll();
        };
    }

    private void DateInput_ValidationError(object? sender, DatePickerDateValidationErrorEventArgs e)
    {
        _invalidDate = true;
        ErrorText.Text = "Wprowadź poprawną datę transakcji.";
    }

    private void Save_Click(object sender, RoutedEventArgs e)
    {
        if (_invalidDate)
        {
            _invalidDate = false;
            DateInput.Focus();
            return;
        }

        var error = _controller.EditTransaction(_selected, CategoryInput.SelectedItem as KategoriaBudzetu,
            TitleInput.Text, AmountInput.Text, DateInput.SelectedDate,
            IncomeInput.IsChecked == true ? TypTransakcji.Przychod : TypTransakcji.Wydatek,
            RecurringInput.IsChecked == true, (IntervalInput.SelectedItem as OpcjaCyklicznosci)?.Value, PersonInput.SelectedIndex > 0 ? (string)PersonInput.SelectedItem : string.Empty);

        if (error is null)
            DialogResult = true;
        else
            ErrorText.Text = error;
    }
}
