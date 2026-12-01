using MoneyTrackApp.Helpers;
using MoneyTrackApp.Views;

namespace MoneyTrackApp;

public partial class App : Application
{
	public App()
	{
		InitializeComponent();
	}

	protected override Window CreateWindow(IActivationState? activationState)
	{
		// No usar DI aquí: CreateWindow puede correr antes de ServiceHelper.Initialize.
		// Preferencias es síncrono y seguro en el bootstrap.
		try
		{
			var loggedIn = Preferences.Default.Get(SessionKeys.HasSession, false);
			Page root = loggedIn ? new AppShell() : new LoginPage();
			return new Window(root);
		}
		catch (Exception ex)
		{
			System.Diagnostics.Debug.WriteLine($"CreateWindow falló: {ex}");
			return new Window(new LoginPage());
		}
	}
}
