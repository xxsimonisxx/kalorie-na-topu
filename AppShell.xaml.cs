using KalorieApp.Views;

namespace KalorieApp;

public partial class AppShell : Shell
{
	public AppShell()
	{
		InitializeComponent();

		// Routes that are navigated to (not tabs).
		Routing.RegisterRoute("addfood", typeof(AddFoodPage));
		Routing.RegisterRoute("mealbuilder", typeof(MealBuilderPage));
		Routing.RegisterRoute("onboarding", typeof(OnboardingPage));
	}
}
