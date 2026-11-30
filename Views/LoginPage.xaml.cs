using Plugin.Firebase.Auth;
using Plugin.Firebase.Auth.Google;

namespace MoneyTrackApp.Views;

public partial class LoginPage : ContentPage
{
    private bool _isSigningIn;

    public LoginPage()
    {
        InitializeComponent();
    }

    private async void OnGoogleSignInTapped(object? sender, TappedEventArgs e)
    {
        if (_isSigningIn)
            return;

        _isSigningIn = true;
        try
        {
#if ANDROID
            await CrossFirebaseAuthGoogle.Current.SignInWithGoogleAsync();
#endif
            if (Application.Current?.Windows.FirstOrDefault() is Window window)
                window.Page = new AppShell();

        }
        catch (Exception ex)
        {
            await DisplayAlertAsync("Error de autenticación", ex.Message, "OK");
        }
        finally
        {
            _isSigningIn = false;
        }
    }
}
