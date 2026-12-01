using MoneyTrackApp.Views;

namespace MoneyTrackApp;

public partial class AppShell : Shell
{
	private static bool _routesRegistered;

	public AppShell()
	{
		InitializeComponent();
		EnsureRoutesRegistered();
	}

	private static void EnsureRoutesRegistered()
	{
		if (_routesRegistered)
			return;

		Routing.RegisterRoute(nameof(MovimientoFormPage), typeof(MovimientoFormPage));
		Routing.RegisterRoute(nameof(CategoriaFormPage), typeof(CategoriaFormPage));
		Routing.RegisterRoute(nameof(CuentaFormPage), typeof(CuentaFormPage));
		Routing.RegisterRoute(nameof(ProfilePage), typeof(ProfilePage));
		_routesRegistered = true;
	}
}
