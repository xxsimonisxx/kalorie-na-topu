using System.Collections.ObjectModel;
using System.Globalization;
using KalorieApp.Models;
using KalorieApp.Services;

namespace KalorieApp.Views;

[QueryProperty(nameof(Meal), "meal")]
public partial class AddFoodPage : ContentPage
{
	private readonly Database _db;
	private readonly OpenFoodFactsService _off;
	private readonly ObservableCollection<FoodItem> _results = new();

	public int Meal { get; set; }

	public AddFoodPage(Database db, OpenFoodFactsService off)
	{
		InitializeComponent();
		_db = db;
		_off = off;
		Results.ItemsSource = _results;
	}

	protected override async void OnAppearing()
	{
		base.OnAppearing();
		if (MealPicker.SelectedIndex < 0)
			MealPicker.SelectedIndex = Math.Clamp(Meal, 0, 5);

		if (_results.Count == 0)
			await ShowLocalAsync(null);
	}

	private MealType SelectedMeal => (MealType)Math.Max(0, MealPicker.SelectedIndex);

	private async Task ShowLocalAsync(string? query)
	{
		var foods = await _db.GetFoodsAsync(query);
		_results.Clear();
		foreach (var f in foods) _results.Add(f);
	}

	private async void OnSearchChanged(object? sender, TextChangedEventArgs e)
	{
		// Local filter as you type (instant, offline).
		await ShowLocalAsync(e.NewTextValue);
	}

	private async void OnOnlineSearch(object? sender, EventArgs e)
	{
		var q = Search.Text?.Trim();
		if (string.IsNullOrWhiteSpace(q))
			return;

		SetBusy(true);
		try
		{
			var online = await _off.SearchAsync(q);
			_results.Clear();
			foreach (var f in online) _results.Add(f);
			if (online.Count == 0)
				await DisplayAlert("Open Food Facts", "Nic nenalezeno (nebo nejsi online).", "OK");
		}
		finally
		{
			SetBusy(false);
		}
	}

	private async void OnBarcodeLookup(object? sender, EventArgs e)
	{
		var code = BarcodeEntry.Text?.Trim();
		if (string.IsNullOrWhiteSpace(code))
			return;

		SetBusy(true);
		try
		{
			var item = await _off.LookupBarcodeAsync(code);
			if (item is null)
			{
				await DisplayAlert("Čárový kód", "Produkt nenalezen v Open Food Facts.", "OK");
				return;
			}
			_results.Clear();
			_results.Add(item);
			await AddWithGramsAsync(item);
		}
		finally
		{
			SetBusy(false);
		}
	}

	private async void OnResultTapped(object? sender, TappedEventArgs e)
	{
		if (sender is BindableObject b && b.BindingContext is FoodItem item)
			await AddWithGramsAsync(item);
	}

	private async Task AddWithGramsAsync(FoodItem item)
	{
		// Missing nutrition must not be saved as a "verified zero" — ask the user to fill it in.
		if (item.KcalPer100 <= 0 && item.ProteinPer100 <= 0 && item.CarbsPer100 <= 0 && item.FatPer100 <= 0)
		{
			var kcalRaw = await DisplayPromptAsync(item.Name,
				"Chybí výživové hodnoty. Kolik kcal na 100 g?", "Dál", "Zrušit", keyboard: Keyboard.Numeric);
			if (!TryNum(kcalRaw, out var kcal100) || kcal100 < 0)
				return;
			item.KcalPer100 = kcal100;
		}

		var gramsRaw = await DisplayPromptAsync(item.Name, "Kolik gramů?", "Dál", "Zrušit",
			initialValue: "100", keyboard: Keyboard.Numeric);
		if (!TryNum(gramsRaw, out var grams) || grams <= 0)
			return;

		var factor = grams / 100.0;
		double kcal = item.KcalPer100 * factor,
			   protein = item.ProteinPer100 * factor,
			   carbs = item.CarbsPer100 * factor,
			   fat = item.FatPer100 * factor;

		// Show the recalculated values and target meal before saving (Atra's rule).
		var ok = await DisplayAlert("Přidat jídlo?",
			$"{item.Name}\n{grams:0} g · {kcal:0} kcal\nB {protein:0} g · S {carbs:0} g · T {fat:0} g\n→ {MealName(SelectedMeal)}",
			"Přidat", "Zpět");
		if (!ok)
			return;

		await _db.AddEntryAsync(new FoodEntry
		{
			Date = DateTime.Today,
			Meal = SelectedMeal,
			Name = item.Name,
			Grams = grams,
			Kcal = kcal,
			Protein = protein,
			Carbs = carbs,
			Fat = fat
		});

		// Cache online items into the local DB so they're searchable offline next time.
		if (item.Id == 0)
			await _db.AddFoodAsync(item);

		await Shell.Current.GoToAsync("..");
	}

	private static bool TryNum(string? raw, out double value)
	{
		value = 0;
		if (string.IsNullOrWhiteSpace(raw)) return false;
		raw = raw.Replace(',', '.');
		return double.TryParse(raw, NumberStyles.Any, CultureInfo.InvariantCulture, out value);
	}

	private static string MealName(MealType m) => m switch
	{
		MealType.Breakfast => "Snídaně",
		MealType.MorningSnack => "Dopolední svačina",
		MealType.Lunch => "Oběd",
		MealType.AfternoonSnack => "Odpolední svačina",
		MealType.Dinner => "Večeře",
		MealType.SecondDinner => "Druhá večeře",
		_ => "Jídlo"
	};

	private void SetBusy(bool on)
	{
		Busy.IsRunning = on;
		Busy.IsVisible = on;
	}
}
