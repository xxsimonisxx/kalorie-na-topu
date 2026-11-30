using System.Globalization;
using KalorieApp.Models;
using KalorieApp.Services;

namespace KalorieApp.Views;

public partial class MealsPage : ContentPage
{
	private readonly Database _db;

	public MealsPage(Database db)
	{
		InitializeComponent();
		_db = db;
	}

	protected override async void OnAppearing()
	{
		base.OnAppearing();
		await ReloadAsync(Search.Text);
	}

	private async Task ReloadAsync(string? query)
	{
		FoodList.ItemsSource = await _db.GetFoodsAsync(query);
	}

	private async void OnSearchChanged(object? sender, TextChangedEventArgs e)
	{
		await ReloadAsync(e.NewTextValue);
	}

	private async void OnAddFood(object? sender, EventArgs e)
	{
		var name = await DisplayPromptAsync("Nová potravina", "Název:", "Dál", "Zrušit");
		if (string.IsNullOrWhiteSpace(name))
			return;

		var kcal = await AskNumberAsync("Kalorie na 100 g:");
		if (kcal is null) return;
		var protein = await AskNumberAsync("Bílkoviny na 100 g:") ?? 0;
		var carbs = await AskNumberAsync("Sacharidy na 100 g:") ?? 0;
		var fat = await AskNumberAsync("Tuky na 100 g:") ?? 0;

		await _db.AddFoodAsync(new FoodItem
		{
			Name = name.Trim(),
			KcalPer100 = kcal.Value,
			ProteinPer100 = protein,
			CarbsPer100 = carbs,
			FatPer100 = fat
		});

		await ReloadAsync(Search.Text);
	}

	private async Task<double?> AskNumberAsync(string message)
	{
		var raw = await DisplayPromptAsync("Hodnota", message, "Dál", "Přeskočit", keyboard: Keyboard.Numeric);
		if (string.IsNullOrWhiteSpace(raw))
			return null;
		raw = raw.Replace(',', '.');
		return double.TryParse(raw, NumberStyles.Any, CultureInfo.InvariantCulture, out var v) ? v : null;
	}

	private async void OnFoodTapped(object? sender, TappedEventArgs e)
	{
		if (sender is not BindableObject bo || bo.BindingContext is not FoodItem item)
			return;

		var favLabel = item.IsFavorite ? "Odebrat z oblíbených" : "Přidat do oblíbených";
		var action = await DisplayActionSheet(item.Name, "Zrušit", "Smazat",
			"Přidat do deníku (dnes)", favLabel);

		if (action == "Přidat do deníku (dnes)")
		{
			var grams = await AskNumberAsync($"{item.Name} — kolik gramů?");
			if (grams is null || grams <= 0)
				return;
			var f = grams.Value / 100.0;
			await _db.AddEntryAsync(new FoodEntry
			{
				Date = DateTime.Today,
				Meal = MealType.Breakfast,
				Name = item.Name,
				Grams = grams.Value,
				Kcal = item.KcalPer100 * f,
				Protein = item.ProteinPer100 * f,
				Carbs = item.CarbsPer100 * f,
				Fat = item.FatPer100 * f
			});
			await DisplayAlert("Přidáno", $"{item.Name} přidáno do dnešní snídaně.", "OK");
		}
		else if (action == favLabel)
		{
			item.IsFavorite = !item.IsFavorite;
			await _db.UpdateFoodAsync(item);
			await ReloadAsync(Search.Text);
		}
		else if (action == "Smazat")
		{
			await _db.DeleteFoodAsync(item);
			await ReloadAsync(Search.Text);
		}
	}

	private async void OnComposeMeal(object? sender, EventArgs e)
	{
		await Shell.Current.GoToAsync("mealbuilder");
	}
}
