using System.Windows;
using HomeBudget.Models;
using HomeBudget.Services;

namespace HomeBudget;

public partial class AddProfileWindow : Window
{
    private readonly DashboardSession _session;
    private readonly ProfileAvatar? _original;

    internal bool ProfileRemoved { get; private set; }
    internal ProfileAvatar? SavedProfile { get; private set; }

    internal AddProfileWindow(DashboardSession session, string color)
    {
        _session = session;
        InitializeComponent();
        AvatarPicker.Configure(new AvatarAppearance(color), allowPhoto: false);
    }

    internal AddProfileWindow(DashboardSession session, ProfileAvatar profile) : this(session, profile.Color)
    {
        _original = profile;
        Title = Heading.Text = "Edytuj profil";
        SaveButton.Content = "Zapisz zmiany";
        RemoveButton.Visibility = Visibility.Visible;
        AvatarPicker.Configure(new AvatarAppearance(profile.Color, profile.Icon), allowPhoto: false);
        NameInput.Text = profile.Name;
        NameInput.SelectAll();
    }

    private void PreviewChanged(object sender, RoutedEventArgs e) => AvatarPicker?.SetName(NameInput.Text);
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
        var avatar = AvatarPicker.Appearance;
        var error = _original is null
            ? _session.AddPerson(name, avatar.Color, avatar.Icon)
            : _session.EditPerson(_original.Name, name, avatar.Color, avatar.Icon);
        Error.Text = error ?? string.Empty;
        if (error is not null) return;

        SavedProfile = new ProfileAvatar(name, avatar.Color, avatar.Icon);
        DialogResult = true;
    }
}
