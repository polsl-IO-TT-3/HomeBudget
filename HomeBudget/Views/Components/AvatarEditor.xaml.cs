using System.Globalization;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using HomeBudget.Models;
using Microsoft.Win32;

namespace HomeBudget.Components;

public partial class AvatarEditor : UserControl
{
    private const string InitialsOption = "AB";
    private AvatarAppearance _appearance = new();
    private string _name = string.Empty;
    private bool _initializing;

    public AvatarEditor()
    {
        InitializeComponent();
        Colors.ItemsSource = new[] { "#5145A6", "#AA3266", "#087D79", "#A74F12", "#6742BC", "#30558D", "#38723F", "#AD2E40" };
        Icons.ItemsSource = new[] { InitialsOption, "⌂", "☺", "★", "♥", "☀", "🌿", "🐾", "🎵", "🎓", "💼", "🚗", "🎮", "☕", "🌙", "◆" };
    }

    internal AvatarAppearance Appearance => _appearance;

    internal void Configure(AvatarAppearance appearance, bool allowPhoto)
    {
        _initializing = true;
        _appearance = appearance;
        Upload.Visibility = allowPhoto ? Visibility.Visible : Visibility.Collapsed;
        AvatarTitle.Text = allowPhoto ? "Logo gospodarstwa" : "Avatar domownika";
        Icons.SelectedItem = string.IsNullOrEmpty(appearance.Icon) ? InitialsOption : appearance.Icon;
        _initializing = false;
        Refresh();
    }

    internal void SetName(string name)
    {
        _name = name;
        Refresh();
    }

    internal static string Initials(string name)
    {
        var words = name.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        return words.Length == 0 ? "?" : string.Concat(words.Take(2)
            .Select(word => StringInfo.GetNextTextElement(word).ToUpperInvariant()));
    }

    internal static BitmapSource? ReadPhoto(string? encoded)
    {
        if (string.IsNullOrEmpty(encoded)) return null;
        try
        {
            using var stream = new MemoryStream(Convert.FromBase64String(encoded));
            var image = new BitmapImage();
            image.BeginInit();
            image.CacheOption = BitmapCacheOption.OnLoad;
            image.StreamSource = stream;
            image.EndInit();
            image.Freeze();
            return image;
        }
        catch (Exception ex) when (ex is FormatException or IOException or NotSupportedException) { return null; }
    }

    private void Refresh()
    {
        Sample.Background = (Brush)new BrushConverter().ConvertFromString(_appearance.Color)!;
        Glyph.Foreground = ColorPickerWindow.Contrast(_appearance.Color);
        Glyph.Text = string.IsNullOrEmpty(_appearance.Icon) ? Initials(_name) : _appearance.Icon;
        Photo.Source = ReadPhoto(_appearance.Image);
        Glyph.Visibility = Photo.Source is null ? Visibility.Visible : Visibility.Collapsed;
    }

    private void Color_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button { DataContext: string color }) SetColor(color);
    }

    private void CustomColor_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new ColorPickerWindow(_appearance.Color) { Owner = Window.GetWindow(this) };
        if (dialog.ShowDialog() == true) SetColor(dialog.SelectedColor);
    }

    private void SetColor(string color)
    {
        _appearance = _appearance with { Color = color };
        Refresh();
    }

    private void IconChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_initializing || Icons.SelectedItem is not string icon) return;
        _appearance = _appearance with { Icon = icon == InitialsOption ? "" : icon, Image = null };
        Refresh();
    }

    private void Upload_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFileDialog { Filter = "Zdjęcia (*.png;*.jpg;*.jpeg)|*.png;*.jpg;*.jpeg" };
        if (dialog.ShowDialog(Window.GetWindow(this)) != true) return;
        try
        {
            using var input = File.OpenRead(dialog.FileName);
            var image = new BitmapImage();
            image.BeginInit();
            image.StreamSource = input;
            image.DecodePixelWidth = 128;
            image.CacheOption = BitmapCacheOption.OnLoad;
            image.EndInit();
            var encoder = new PngBitmapEncoder();
            encoder.Frames.Add(BitmapFrame.Create(image));
            using var output = new MemoryStream();
            encoder.Save(output);
            Icons.SelectedIndex = -1;
            _appearance = _appearance with { Image = Convert.ToBase64String(output.ToArray()) };
            Error.Text = "";
            Refresh();
        }
        catch (Exception ex) { Error.Text = $"Nie można wczytać zdjęcia. {ex.Message}"; }
    }
}
