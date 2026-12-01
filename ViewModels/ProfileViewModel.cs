using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MoneyTrackApp.Services;
using Plugin.Firebase.Auth;

namespace MoneyTrackApp.ViewModels;

public partial class ProfileViewModel : BaseViewModel
{
    private readonly SessionService _session;

    [ObservableProperty] private string nombre = string.Empty;
    [ObservableProperty] private string correo = string.Empty;
    [ObservableProperty] private string iniciales = "?";
    [ObservableProperty] private string fotoUrl = string.Empty;
    [ObservableProperty] private bool hayFoto;

    public ProfileViewModel(SessionService session)
    {
        _session = session;
        Title = "Perfil";
        CargarPerfilLocal();
    }

    private void CargarPerfilLocal()
    {
        Nombre = string.IsNullOrWhiteSpace(_session.UserName) ? "Usuario MoneyTrack" : _session.UserName;
        Correo = string.IsNullOrWhiteSpace(_session.UserEmail) ? "—" : _session.UserEmail;
        FotoUrl = (_session.UserPhoto ?? string.Empty).Trim();
        HayFoto = Uri.TryCreate(FotoUrl, UriKind.Absolute, out var uri)
                  && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps);

        var parts = Nombre.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        Iniciales = parts.Length >= 2
            ? $"{char.ToUpperInvariant(parts[0][0])}{char.ToUpperInvariant(parts[1][0])}"
            : Nombre.Length > 0
                ? char.ToUpperInvariant(Nombre[0]).ToString()
                : "?";
    }

    [RelayCommand]
    private async Task VolverAsync()
        => await Shell.Current.GoToAsync("//DashboardPage");

    [RelayCommand]
    private async Task CerrarSesionAsync()
    {
        var ok = await Shell.Current.DisplayAlertAsync(
            "Cerrar sesión",
            "¿Deseas cerrar sesión?",
            "Sí",
            "Cancelar");

        if (!ok) return;

        try
        {
            await CrossFirebaseAuth.Current.SignOutAsync();
        }
        catch
        {
            // Continuar limpiando sesión local
        }

        await _session.ClearSessionAsync();

        // Volver a Login sin reutilizar el Shell (evita rutas duplicadas / estado roto).
        MainThread.BeginInvokeOnMainThread(() =>
        {
            if (Application.Current?.Windows.FirstOrDefault() is Window window)
                window.Page = new Views.LoginPage();
        });
    }
}
