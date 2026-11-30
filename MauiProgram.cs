using Microsoft.Extensions.Logging;
using KalorieApp.Services;
using KalorieApp.ViewModels;
using KalorieApp.Views;

namespace KalorieApp;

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
			});

		// Services (single shared instances)
		builder.Services.AddSingleton<Database>();
		builder.Services.AddSingleton<NutritionCalculator>();
		builder.Services.AddSingleton<OpenFoodFactsService>();
		builder.Services.AddSingleton<IFoodVisionService, FoodVisionService>();
#if IOS
		builder.Services.AddSingleton<IHealthService, HealthService>();
#else
		builder.Services.AddSingleton<IHealthService, NoopHealthService>();
#endif

		// ViewModels
		builder.Services.AddSingleton<DashboardViewModel>();

		// Pages
		builder.Services.AddSingleton<DashboardPage>();
		builder.Services.AddTransient<ProgressPage>();
		builder.Services.AddTransient<MealsPage>();
		builder.Services.AddTransient<SettingsPage>();
		builder.Services.AddTransient<AddFoodPage>();
		builder.Services.AddTransient<MealBuilderPage>();
		builder.Services.AddTransient<OnboardingPage>();

#if DEBUG
		builder.Logging.AddDebug();
#endif

		return builder.Build();
	}
}
