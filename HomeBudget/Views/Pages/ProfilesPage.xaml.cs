using System.Collections.ObjectModel;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using HomeBudget.Services;
using HomeBudget.Components;
using System.Windows.Media;

namespace HomeBudget;

public partial class ProfilesPage : UserControl
{
    private static readonly string[] Colors = ["#5145A6", "#087D79", "#AA3266", "#A74F12", "#30558D", "#38723F"];

    private readonly ObservableCollection<ProfileAvatar> _profiles = new();
    private readonly DashboardSession _session;

    internal ProfilesPage(DashboardSession session)
    {
        InitializeComponent();
        _session = session;
        foreach (var name in session.Workspace.Domownicy)
        {
            var fallback = Colors[_profiles.Count % Colors.Length];
            _profiles.Add(new ProfileAvatar(name, session.Workspace.KoloryAwatarow.GetValueOrDefault(name, fallback)));
        }

        ProfileList.ItemsSource = new CompositeCollection
        {
            new CollectionContainer { Collection = _profiles },
            (Button)Resources["AddUserTile"]
        };
    }

    private void OpenAddProfile_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new AddProfileWindow(_session, Colors[_profiles.Count % Colors.Length])
        {
            Owner = Window.GetWindow(this)
        };
        if (dialog.ShowDialog() == true && dialog.SavedProfile is { } profile)
            _profiles.Add(profile);
    }

    private void EditProfile_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not Button { DataContext: ProfileAvatar profile }) return;
        var dialog = new AddProfileWindow(_session, profile) { Owner = Window.GetWindow(this) };
        if (dialog.ShowDialog() == true && dialog.SavedProfile is { } edited)
            _profiles[_profiles.IndexOf(profile)] = edited;
    }

    private void RemoveProfile_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not Button { DataContext: ProfileAvatar profile }) return;
        var answer = MessageBox.Show(Window.GetWindow(this),
            $"Usunąć profil „{profile.Name}”? Zapisane transakcje zachowają przypisane imię.",
            "Usuwanie profilu", MessageBoxButton.YesNo, MessageBoxImage.Question, MessageBoxResult.No);
        if (answer != MessageBoxResult.Yes) return;

        var error = _session.RemovePerson(profile.Name);
        Error.Text = error ?? string.Empty;
        if (error is null) _profiles.Remove(profile);
    }
}

internal sealed record ProfileAvatar(string Name, string Color)
{
    public Brush Ink => ColorPickerWindow.Contrast(Color);
    public string Initials => string.Concat(Name.Split(' ', StringSplitOptions.RemoveEmptyEntries)
        .Take(2).Select(word => StringInfo.GetNextTextElement(word).ToUpperInvariant()));
}
