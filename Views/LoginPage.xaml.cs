namespace MoneyTrackApp.Views;

public partial class LoginPage : ContentPage
{
    public LoginPage()
    {
        InitializeComponent();
    }

    private void OnGoogleSignInTapped(object? sender, TappedEventArgs e)
    {
        // Sin OAuth real: entra directo a la app
        if (Application.Current?.Windows.FirstOrDefault() is Window window)
            window.Page = new AppShell();
    }
}
