using MoneyTrackApp.Dtos;
using MoneyTrackApp.Helpers;
using MoneyTrackApp.Services;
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
        SetBusy(true);

        try
        {
#if ANDROID
            await CrossFirebaseAuthGoogle.Current.SignInWithGoogleAsync();
#else
            throw new NotSupportedException("El login con Google solo está configurado en Android.");
#endif

            var user = CrossFirebaseAuth.Current.CurrentUser
                ?? throw new InvalidOperationException("Firebase no devolvió un usuario tras Google Sign-In.");

            if (string.IsNullOrWhiteSpace(user.Uid))
                throw new InvalidOperationException("Firebase no devolvió un Uid. No se puede registrar en la API.");

            var uid = user.Uid;
            var nombre = string.IsNullOrWhiteSpace(user.DisplayName) ? "Usuario MoneyTrack" : user.DisplayName!;
            var email = user.Email ?? string.Empty;
            var foto = user.PhotoUrl;

            if (string.IsNullOrWhiteSpace(email))
                throw new InvalidOperationException("La cuenta de Google no trae email. Usa otra cuenta.");

            string? idToken = null;
            try
            {
                var tokenResult = await user.GetIdTokenResultAsync(forceRefresh: false);
                idToken = tokenResult?.Token;
            }
            catch
            {
                // El token es opcional para este endpoint; el backend usa firebaseUid en el body.
            }

            var authApi = ServiceHelper.GetService<AuthApiService>();
            var session = ServiceHelper.GetService<SessionService>();

            // Obligatorio: crear/sincronizar usuario en la BD con el UID real.
            var registrado = await authApi.LoginWithGoogleAsync(new GoogleAuthDto
            {
                FirebaseUid = uid,
                Nombre = nombre,
                Email = email,
                FotoUrl = foto
            });

            var uidFinal = registrado.FirebaseUid!;
            var nombreFinal = string.IsNullOrWhiteSpace(registrado.Nombre) ? nombre : registrado.Nombre!;
            var emailFinal = string.IsNullOrWhiteSpace(registrado.Email) ? email : registrado.Email!;
            var fotoFinal = string.IsNullOrWhiteSpace(registrado.FotoUrl) ? foto : registrado.FotoUrl;

            await session.SaveSessionAsync(uidFinal, nombreFinal, emailFinal, fotoFinal, idToken);

            if (Application.Current?.Windows.FirstOrDefault() is Window window)
                window.Page = new AppShell();
        }
        catch (Exception ex)
        {
            await DisplayAlertAsync(
                "Error de inicio de sesión",
                ex.Message,
                "OK");
        }
        finally
        {
            _isSigningIn = false;
            SetBusy(false);
        }
    }

    private void SetBusy(bool busy)
    {
        BusyIndicator.IsRunning = busy;
        BusyIndicator.IsVisible = busy;
        GoogleButton.IsEnabled = !busy;
        GoogleButton.Opacity = busy ? 0.55 : 1;
    }
}
