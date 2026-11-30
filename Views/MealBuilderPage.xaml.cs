using System.Collections.ObjectModel;
using System.Globalization;
using KalorieApp.Models;
using KalorieApp.Services;

namespace KalorieApp.Views;

[QueryProperty(nameof(Meal), "meal")]
[QueryProperty(nameof(DateIso), "date")]
public partial class MealBuilderPage : ContentPage
{
	private readonly Database _db;
	private readonly OpenFoodFactsService _off;
	private readonly ObservableCollection<FoodItem> _results = new();
	private readonly ObservableCollection<MealLine> _basket = new();
	private CancellationTokenSource? _searchCts;

	public int Meal { get; set; }

	private DateTime _date = DateTime.Today;
	public string? DateIso
	{
		set
		{
			if (!string.IsNullOrWhiteSpace(value)
				&& DateTime.TryParseExact(value, "yyyy-MM-dd", CultureInfo.InvariantCulture,
					DateTimeStyles.None, out var d))
				_date = d.Date;
		}
	}

	public MealBuilderPage(Database db, OpenFoodFactsService off)
	{
		InitializeComponent();
		_db = db;
		_off = off;
		Results.ItemsSource = _results;
		Basket.ItemsSource = _basket;
		_basket.CollectionChanged += (_, _) => UpdateTotal();
	}

	protected override async void OnAppearing()
	{
		base.OnAppearing();
		if (MealPicker.SelectedIndex < 0)
			MealPicker.SelectedIndex = Math.Clamp(Meal, 0, 5);
		DayPicker.Date = _date;

		if (_results.Count == 0)
			await ShowLocalAsync(null);
		UpdateTotal();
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
		var query = e.NewTextValue?.Trim() ?? "";
		await ShowLocalAsync(query);

		_searchCts?.Cancel();
		if (query.Length < 2)
		{
			SetBusy(false);
			return;
		}

		var cts = new CancellationTokenSource();
		_searchCts = cts;
		try
		{
			await Task.Delay(450, cts.Token);
			SetBusy(true);
			var online = await _off.SearchAsync(query, cts.Token);
			if (cts.Token.IsCancellationRequested) return;

			var seen = new HashSet<string>(_results.Select(r => r.Name), StringComparer.OrdinalIgnoreCase);
			foreach (var f in online)
				if (seen.Add(f.Name)) _results.Add(f);
		}
		catch (OperationCanceledException) { }
		catch { }
		finally
		{
			if (_searchCts == cts)
			{
				SetBusy(false);
				_searchCts = null;
			}
		}
	}

	private async void OnSearchButton(object? sender, EventArgs e)
	{
		var q = Search.Text?.Trim();
		if (string.IsNullOrWhiteSpace(q)) return;
		_searchCts?.Cancel();
		SetBusy(true);
		try
		{
			var online = await _off.SearchAsync(q);
			var seen = new HashSet<string>(_results.Select(r => r.Name), StringComparer.OrdinalIgnoreCase);
			foreach (var f in online)
				if (seen.Add(f.Name)) _results.Add(f);
			if (online.Count == 0 && _results.Count == 0)
				await DisplayAlert("Open Food Facts", "Nic nenalezeno (nebo nejsi online).", "OK");
		}
		finally { SetBusy(false); }
	}

	private async void OnResultTapped(object? sender, TappedEventArgs e)
	{
		if (sender is not BindableObject b || b.BindingContext is not FoodItem item)
			return;

		if (item.KcalPer100 <= 0 && item.ProteinPer100 <= 0 && item.CarbsPer100 <= 0 && item.FatPer100 <= 0)
		{
			var kcalRaw = await DisplayPromptAsync(item.Name,
				"Chybí výživové hodnoty. Kolik kcal na 100 g?", "Dál", "Zrušit", keyboard: Keyboard.Numeric);
			if (!TryNum(kcalRaw, out var kcal100) || kcal100 < 0) return;
			item.KcalPer100 = kcal100;
		}

		var gramsRaw = await DisplayPromptAsync(item.Name, "Kolik gramů?", "Přidat", "Zrušit",
			initialValue: "100", keyboard: Keyboard.Numeric);
		if (!TryNum(gramsRaw, out var grams) || grams <= 0) return;

		_basket.Add(new MealLine
		{
			Name = item.Name,
			Grams = grams,
			KcalPer100 = item.KcalPer100,
			ProteinPer100 = item.ProteinPer100,
			CarbsPer100 = item.CarbsPer100,
			FatPer100 = item.FatPer100
		});

		// Cache newly-seen online items locally for next time.
		if (item.Id == 0)
			await _db.AddFoodAsync(item);
	}

	private async void OnBasketTapped(object? sender, TappedEventArgs e)
	{
		if (sender is not BindableObject b || b.BindingContext is not MealLine line) return;
		var action = await DisplayActionSheet(line.Name, "Zpět", "Odebrat");
		if (action == "Odebrat")
			_basket.Remove(line);
	}

	private async void OnLoadTemplate(object? sender, EventArgs e)
	{
		var templates = await _db.GetMealTemplatesAsync();
		if (templates.Count == 0)
		{
			await DisplayAlert("Moje sestavy", "Zatím nemáš uloženou žádnou sestavu. Poskládej jídlo a dej „Uložit sestavu\".", "OK");
			return;
		}

		var names = templates.Select(t => t.Name).ToArray();
		var pick = await DisplayActionSheet("Načíst sestavu", "Zpět", null, names);
		if (string.IsNullOrWhiteSpace(pick) || pick == "Zpět") return;

		var template = templates.FirstOrDefault(t => t.Name == pick);
		if (template is null) return;

		var items = await _db.GetTemplateItemsAsync(template.Id);
		foreach (var it in items)
		{
			_basket.Add(new MealLine
			{
				Name = it.Name,
				Grams = it.Grams,
				KcalPer100 = it.KcalPer100,
				ProteinPer100 = it.ProteinPer100,
				CarbsPer100 = it.CarbsPer100,
				FatPer100 = it.FatPer100
			});
		}
	}

	private async void OnSaveTemplate(object? sender, EventArgs e)
	{
		if (_basket.Count == 0)
		{
			await DisplayAlert("Uložit sestavu", "Sestava je prázdná.", "OK");
			return;
		}

		var name = await DisplayPromptAsync("Uložit sestavu", "Název (např. Kuřecí s rýží):", "Uložit", "Zrušit");
		if (string.IsNullOrWhiteSpace(name)) return;

		var items = _basket.Select(l => new MealTemplateItem
		{
			Name = l.Name,
			Grams = l.Grams,
			KcalPer100 = l.KcalPer100,
			ProteinPer100 = l.ProteinPer100,
			CarbsPer100 = l.CarbsPer100,
			FatPer100 = l.FatPer100
		});
		await _db.SaveMealTemplateAsync(name, items);
		await DisplayAlert("Uložit sestavu", $"Sestava „{name.Trim()}\" uložena.", "OK");
	}

	private async void OnLogToDiary(object? sender, EventArgs e)
	{
		if (_basket.Count == 0)
		{
			await DisplayAlert("Přidat do deníku", "Sestava je prázdná.", "OK");
			return;
		}

		var day = DayPicker.Date.Date; // honour the date the user picked
		foreach (var l in _basket)
		{
			await _db.AddEntryAsync(new FoodEntry
			{
				Date = day,
				Meal = SelectedMeal,
				Name = l.Name,
				Grams = l.Grams,
				Kcal = l.Kcal,
				Protein = l.Protein,
				Carbs = l.Carbs,
				Fat = l.Fat
			});
		}

		await Shell.Current.GoToAsync("..");
	}

	private void UpdateTotal()
	{
		if (_basket.Count == 0)
		{
			TotalLabel.Text = "Sestava je prázdná";
			MacroLabel.Text = "";
			return;
		}
		double kcal = _basket.Sum(l => l.Kcal),
			   protein = _basket.Sum(l => l.Protein),
			   carbs = _basket.Sum(l => l.Carbs),
			   fat = _basket.Sum(l => l.Fat);
		TotalLabel.Text = $"{_basket.Count} položek · {kcal:0} kcal";
		MacroLabel.Text = $"B {protein:0} · S {carbs:0} · T {fat:0} g";
	}

	private static bool TryNum(string? raw, out double value)
	{
		value = 0;
		if (string.IsNullOrWhiteSpace(raw)) return false;
		raw = raw.Replace(',', '.');
		return double.TryParse(raw, NumberStyles.Any, CultureInfo.InvariantCulture, out value);
	}

	private void SetBusy(bool on)
	{
		Busy.IsRunning = on;
		Busy.IsVisible = on;
	}

	// One component of the meal being composed. Nutrition held per 100 g so it can be
	// rescaled and saved into a reusable template.
	public class MealLine
	{
		public string Name { get; set; } = "";
		public double Grams { get; set; }
		public double KcalPer100 { get; set; }
		public double ProteinPer100 { get; set; }
		public double CarbsPer100 { get; set; }
		public double FatPer100 { get; set; }

		public double Kcal => KcalPer100 * Grams / 100.0;
		public double Protein => ProteinPer100 * Grams / 100.0;
		public double Carbs => CarbsPer100 * Grams / 100.0;
		public double Fat => FatPer100 * Grams / 100.0;

		public string Display => $"{Grams:0} g · {Kcal:0} kcal";
	}
}
