using LiveChartsCore.SkiaSharpView;
using LiveChartsCore.SkiaSharpView.Maui;
using Microsoft.Extensions.Logging;
using Microsoft.Maui.LifecycleEvents;
using MoneyTrackApp.Helpers;
using MoneyTrackApp.Services;
using MoneyTrackApp.ViewModels;
using MoneyTrackApp.Views;
using Plugin.Firebase.Auth;
using SkiaSharp.Views.Maui.Controls.Hosting;
#if ANDROID
using Plugin.Firebase.Core.Platforms.Android;
using Plugin.Firebase.Auth.Google;
#endif

namespace MoneyTrackApp;

public static class MauiProgram
{
	public static MauiApp CreateMauiApp()
	{
		var builder = MauiApp.CreateBuilder();
		builder
			.UseMauiApp<App>()
			.UseSkiaSharp()
			// Forzar tema claro: sin esto, LiveCharts sigue el dark mode del sistema (fondo negro).
			.UseLiveCharts(config => config.AddLightTheme())
			.ConfigureFonts(fonts =>
			{
				fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular");
				fonts.AddFont("OpenSans-Semibold.ttf", "OpenSansSemibold");
				fonts.AddFont("MaterialIconsOutlined-Regular.otf", "MaterialIcons");
			})
			.RegisterFirebaseServices();

#if DEBUG
		builder.Logging.AddDebug();
#endif

		builder.Services.AddSingleton<SessionService>();

		builder.Services.AddHttpClient<DashboardApiService>(ConfigureHttpClient);
		builder.Services.AddHttpClient<MovimientoApiService>(ConfigureHttpClient);
		builder.Services.AddHttpClient<CategoriaApiService>(ConfigureHttpClient);
		builder.Services.AddHttpClient<CuentaApiService>(ConfigureHttpClient);
		builder.Services.AddHttpClient<PresupuestoApiService>(ConfigureHttpClient);
		builder.Services.AddHttpClient<AuthApiService>(ConfigureHttpClient);
		builder.Services.AddHttpClient<DiagnosticoService>();

		builder.Services.AddTransient<AnalisisService>();
		builder.Services.AddTransient<PrediccionService>();
		builder.Services.AddTransient<ReportePdfService>();

		builder.Services.AddTransient<DashboardViewModel>();
		builder.Services.AddTransient<MovimientosViewModel>();
		builder.Services.AddTransient<MovimientoFormViewModel>();
		builder.Services.AddTransient<PresupuestosViewModel>();
		builder.Services.AddTransient<CategoriaFormViewModel>();
		builder.Services.AddTransient<CuentaFormViewModel>();
		builder.Services.AddTransient<AnalisisViewModel>();
		builder.Services.AddTransient<ProfileViewModel>();

		builder.Services.AddTransient<DashboardPage>();
		builder.Services.AddTransient<MovimientosPage>();
		builder.Services.AddTransient<MovimientoFormPage>();
		builder.Services.AddTransient<PresupuestosPage>();
		builder.Services.AddTransient<CategoriaFormPage>();
		builder.Services.AddTransient<CuentaFormPage>();
		builder.Services.AddTransient<AnalisisPage>();
		builder.Services.AddTransient<ProfilePage>();

		builder.Services.AddSingleton(_ => CrossFirebaseAuth.Current);

		var app = builder.Build();
		ServiceHelper.Initialize(app.Services);
		return app;
	}

	private static MauiAppBuilder RegisterFirebaseServices(this MauiAppBuilder builder)
	{
		builder.ConfigureLifecycleEvents(events =>
		{
#if ANDROID
			events.AddAndroid(android => android.OnCreate((activity, _) =>
			{
				// Core 3.1.x: Initialize(activity) — sin ActivityLocator
				CrossFirebase.Initialize(activity);
				FirebaseAuthGoogleImplementation.Initialize(FirebaseConstants.GoogleWebClientId);
			}));
#endif
		});


		return builder;
	}

	private static void ConfigureHttpClient(HttpClient client)
	{
		client.BaseAddress = new Uri(ApiConstants.BaseUrl);
		client.Timeout = TimeSpan.FromSeconds(30);
	}
}
