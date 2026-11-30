using MoneyTrackApp.Views;

namespace MoneyTrackApp;

public partial class AppShell : Shell
{
	public AppShell()
	{
		InitializeComponent();
		Routing.RegisterRoute(nameof(MovimientoFormPage), typeof(MovimientoFormPage));
		Routing.RegisterRoute(nameof(CategoriaFormPage), typeof(CategoriaFormPage));
		Routing.RegisterRoute(nameof(CuentaFormPage), typeof(CuentaFormPage));
		Routing.RegisterRoute(nameof(ProfilePage), typeof(ProfilePage));
	}
}
