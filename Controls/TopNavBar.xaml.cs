using MoneyTrackApp.Helpers;

namespace MoneyTrackApp.Controls;

public partial class TopNavBar : ContentView
{
    public static readonly BindableProperty TitleTextProperty =
        BindableProperty.Create(nameof(TitleText), typeof(string), typeof(TopNavBar), string.Empty);

    public string TitleText
    {
        get => (string)GetValue(TitleTextProperty);
        set => SetValue(TitleTextProperty, value);
    }

    public TopNavBar()
    {
        InitializeComponent();
        Loaded += (_, _) => RefreshAvatar();
    }

    public void RefreshAvatar()
    {
        var url = Preferences.Default.Get(SessionKeys.UserPhoto, string.Empty)?.Trim() ?? string.Empty;
        var hayFoto = Uri.TryCreate(url, UriKind.Absolute, out var uri)
                      && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps);

        if (hayFoto)
        {
            AvatarImage.Source = ImageSource.FromUri(uri);
            AvatarImage.IsVisible = true;
            AvatarIcon.IsVisible = false;
        }
        else
        {
            AvatarImage.Source = null;
            AvatarImage.IsVisible = false;
            AvatarIcon.IsVisible = true;
        }
    }

    private async void OnProfileTapped(object? sender, TappedEventArgs e)
        => await Shell.Current.GoToAsync(nameof(Views.ProfilePage));
}
