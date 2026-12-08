using System.Windows;
using System.Windows.Media;
using HomeBudget.Components;
using HomeBudget.Services;

namespace HomeBudget;

public partial class AddProfileWindow : Window
{
    private readonly DashboardSession _session;
    private string _color;
    private readonly ProfileAvatar? _original;

    internal bool ProfileRemoved { get; private set; }
    internal ProfileAvatar? SavedProfile { get; private set; }

    internal AddProfileWindow(DashboardSession session, string color)
    {
        _session = session;
        _color = color;
        InitializeComponent();
        SetColor(color);
    }

    internal AddProfileWindow(DashboardSession session, ProfileAvatar profile) : this(session, profile.Color)
    {
        _original = profile;
        Title = Heading.Text = "Edytuj profil";
        SaveButton.Content = "Zapisz zmiany";
        RemoveButton.Visibility = Visibility.Visible;
        NameInput.Text = profile.Name;
        NameInput.SelectAll();
    }

    private void PreviewChanged(object sender, RoutedEventArgs e)
    {
        if (Preview is not null)
        {
            string name = NameInput.Text.Trim();
            Preview.Content = new ProfileAvatar(name.Length == 0 ? "+" : name, _color);
        }
    }

    private void SetColor(string color)
    {
        _color = color;
        AvatarSample.Fill = (Brush)new BrushConverter().ConvertFromString(color)!;
        ColorLabel.Text = $"Wybierz kolor · {color}";
        PreviewChanged(this, new RoutedEventArgs());
    }

    private void ChooseColor_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new ColorPickerWindow(_color) { Owner = this };
        if (dialog.ShowDialog() == true) SetColor(dialog.SelectedColor);
    }

    private void RemoveProfile_Click(object sender, RoutedEventArgs e)
    {
        if (_original is not { } profile) return;
        var answer = MessageBox.Show(this,
            $"Usunąć profil „{profile.Name}”? Zapisane transakcje zachowają przypisane imię.",
            "Usuwanie profilu", MessageBoxButton.YesNo, MessageBoxImage.Question, MessageBoxResult.No);
        if (answer != MessageBoxResult.Yes) return;

        var error = _session.RemovePerson(profile.Name);
        Error.Text = error ?? string.Empty;
        if (error is not null) return;

        ProfileRemoved = true;
        DialogResult = true;
    }

    private void AddProfile_Click(object sender, RoutedEventArgs e)
    {
        string name = NameInput.Text.Trim();
        var error = _original is null ? _session.AddPerson(name, _color) : _session.EditPerson(_original.Name, name, _color);
        Error.Text = error ?? string.Empty;
        if (error is not null) return;

        SavedProfile = new ProfileAvatar(name, _color);
        DialogResult = true;
    }
}
