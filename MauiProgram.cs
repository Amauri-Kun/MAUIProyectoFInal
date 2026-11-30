using Microsoft.Extensions.Logging;
using MoneyTrackApp.Helpers;
using MoneyTrackApp.Services;
using MoneyTrackApp.ViewModels;
using MoneyTrackApp.Views;

namespace MoneyTrackApp;

public static class MauiProgram
{
	public static MauiApp CreateMauiApp()
	{
		var builder = MauiApp.CreateBuilder();
		builder
			.UseMauiApp<App>()
			.ConfigureFonts(fonts =>
			{
				fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular");
				fonts.AddFont("OpenSans-Semibold.ttf", "OpenSansSemibold");
				fonts.AddFont("MaterialIconsOutlined-Regular.otf", "MaterialIcons");
			});

#if DEBUG
		builder.Logging.AddDebug();
#endif

		builder.Services.AddHttpClient<DashboardApiService>(ConfigureHttpClient);
		builder.Services.AddHttpClient<MovimientoApiService>(ConfigureHttpClient);
		builder.Services.AddHttpClient<CategoriaApiService>(ConfigureHttpClient);
		builder.Services.AddHttpClient<CuentaApiService>(ConfigureHttpClient);
		builder.Services.AddHttpClient<PresupuestoApiService>(ConfigureHttpClient);

		builder.Services.AddTransient<AnalisisService>();

		builder.Services.AddTransient<DashboardViewModel>();
		builder.Services.AddTransient<MovimientosViewModel>();
		builder.Services.AddTransient<MovimientoFormViewModel>();
		builder.Services.AddTransient<PresupuestosViewModel>();
		builder.Services.AddTransient<AnalisisViewModel>();
		builder.Services.AddTransient<ProfileViewModel>();

		builder.Services.AddTransient<DashboardPage>();
		builder.Services.AddTransient<MovimientosPage>();
		builder.Services.AddTransient<MovimientoFormPage>();
		builder.Services.AddTransient<PresupuestosPage>();
		builder.Services.AddTransient<AnalisisPage>();
		builder.Services.AddTransient<ProfilePage>();


		var app = builder.Build();
		ServiceHelper.Initialize(app.Services);
		return app;
	}

	private static void ConfigureHttpClient(HttpClient client)
	{
		client.BaseAddress = new Uri(ApiConstants.BaseUrl);
		client.Timeout = TimeSpan.FromSeconds(30);
	}
}
