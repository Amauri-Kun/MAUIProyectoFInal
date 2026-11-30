using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Plugin.Firebase.Auth;

namespace MoneyTrackApp.ViewModels;

public partial class ProfileViewModel : BaseViewModel
{
    [ObservableProperty] private string nombre = "Jesús Giovanni";
    [ObservableProperty] private string correo = "jesus.giovanni@moneytrack.app";
    [ObservableProperty] private string iniciales = "JG";

    public ProfileViewModel()
    {
        Title = "Perfil";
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
            // Si no hay sesión Firebase, igual volvemos al login
        }

        if (Application.Current?.Windows.FirstOrDefault() is Window window)
            window.Page = new Views.LoginPage();
    }
}
