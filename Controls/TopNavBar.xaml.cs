namespace MoneyTrackApp.Controls;

public partial class TopNavBar : ContentView
{
    public static readonly BindableProperty TitleTextProperty =
        BindableProperty.Create(nameof(TitleText), typeof(string), typeof(TopNavBar), "MoneyTrack");

    public string TitleText
    {
        get => (string)GetValue(TitleTextProperty);
        set => SetValue(TitleTextProperty, value);
    }

    public TopNavBar()
    {
        InitializeComponent();
    }

    private async void OnProfileTapped(object? sender, TappedEventArgs e)
        => await Shell.Current.GoToAsync(nameof(Views.ProfilePage));
}
