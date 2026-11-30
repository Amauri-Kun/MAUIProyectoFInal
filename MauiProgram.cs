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

		builder.Services.AddTransient<DashboardViewModel>();
		builder.Services.AddTransient<DashboardPage>();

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
