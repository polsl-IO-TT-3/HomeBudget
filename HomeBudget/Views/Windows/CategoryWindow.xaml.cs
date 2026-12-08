using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using HomeBudget.Components;
using HomeBudget.Services;
using HomeBudget.Models;

namespace HomeBudget;

public partial class CategoryWindow : Window
{
    private readonly BudgetTransactions _controller;
    private KategoriaBudzetu? _category;
    private string _color = "#D8CEF0";

    internal CategoryWindow(BudgetTransactions controller, KategoriaBudzetu? category, string? field)
    {
        InitializeComponent();
        _controller = controller;
        Icons.ItemsSource = new[]
        {
            "◆", "⌂", "🛒", "🚗", "🎬", "💡", "🎁",
            "✈", "🍴", "📚", "💼", "♥", "🎵", "☕",
            "🌿", "🚌", "🚲", "🔧", "🏥", "🎓", "⚽",
            "🏦", "📱", "🎮", "🐾", "🛍", "💳", "🧾",
            "🏠", "🔑", "💧", "🔥", "🧹", "🛋", "🧺",
            "🍎", "🥖", "🥕", "🍕", "⛽", "🚆", "🚕",
            "💊", "🦷", "🏋", "🏊", "🧘", "🎨", "🎫",
            "💻", "📶", "📦", "💰", "🪙", "🛡", "📈"
        };
        LoadCategory(category);
        if (category is not null && field is not null)
        {
            CategoryPicker.ItemsSource = controller.Categories;
            CategoryPicker.SelectedItem = category;
            CategoryPicker.Visibility = Visibility.Visible;
        }
        Loaded += (_, _) => { if (field == "Limit") LimitInput.Focus(); else if (field == "Visibility") Summary.Focus(); else NameInput.Focus(); };
    }

    private void LoadCategory(KategoriaBudzetu? category)
    {
        _category = category;
        Heading.Text = category is null ? "Utwórz nową kategorię" : "Edytuj kategorię";
        NameInput.Text = category?.Name ?? "";
        Icons.SelectedItem = category?.DisplayIcon ?? "◆";
        SetColor(category?.HeaderColor ?? "#D8CEF0");
        LimitInput.Text = (category?.MonthlyLimit ?? 0).ToString();
        Summary.IsChecked = category?.IsVisibleInSummary ?? true;
        Tile.IsChecked = category?.ShowAsSeparateCard ?? false;
        Remove.Visibility = category is null ? Visibility.Collapsed : Visibility.Visible;
    }

    private void PickCategory(object sender, SelectionChangedEventArgs e)
    {
        if (CategoryPicker.SelectedItem is KategoriaBudzetu category) LoadCategory(category);
    }

    private void PreviewChanged(object sender, SelectionChangedEventArgs e)
    {
        PreviewText.Text = $"{Icons.SelectedItem}  Podgląd";
    }

    private void ChooseColor_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new ColorPickerWindow(_color) { Owner = this };
        if (dialog.ShowDialog() == true) SetColor(dialog.SelectedColor);
    }

    private void SetColor(string color)
    {
        _color = color;
        ColorLabel.Text = $"Wybierz kolor · {color}";
        Preview.Background = ColorSample.Fill = (Brush)new BrushConverter().ConvertFromString(color)!;
        PreviewText.Foreground = ColorPickerWindow.Contrast(color);
    }

    private void Save_Click(object sender, RoutedEventArgs e)
    {
        if (!decimal.TryParse(LimitInput.Text.Replace(',', '.'), NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var limit) || limit < 0)
        {
            Error.Text = "Podaj poprawny limit.";
            return;
        }
        var draft = new KategoriaBudzetu { Name = NameInput.Text, Icon = Icons.SelectedItem as string ?? "◆",
            HeaderColor = _color, Person = _category?.Person ?? "",
            MonthlyLimit = limit, IsVisibleInSummary = Summary.IsChecked == true, ShowAsSeparateCard = Tile.IsChecked == true };
        Error.Text = _controller.SaveCategory(_category, draft) ?? "";
        if (Error.Text.Length == 0) DialogResult = true;
    }

    private void Remove_Click(object sender, RoutedEventArgs e)
    {
        if (_category is not { } category || new DeleteCategoryWindow(category.Name) { Owner = this }.ShowDialog() != true) return;
        _controller.RemoveCategory(category);
        if (category.IsArchived) DialogResult = true;
        else Error.Text = _controller.FormErrorMessage;
    }
}
