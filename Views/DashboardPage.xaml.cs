using KalorieApp.Drawables;
using KalorieApp.Models;
using KalorieApp.Services;
using KalorieApp.ViewModels;

namespace KalorieApp.Views;

public partial class DashboardPage : ContentPage
{
	private readonly DashboardViewModel _vm;
	private readonly Database _db;
	private readonly IFoodVisionService _vision;
	private readonly CalorieRingDrawable _ring = new();

	public DashboardPage(DashboardViewModel vm, Database db, IFoodVisionService vision)
	{
		InitializeComponent();
		_vm = vm;
		_db = db;
		_vision = vision;
		BindingContext = vm;

		RingView.Drawable = _ring;
		_vm.Reloaded += OnReloaded;
	}

	private void OnReloaded()
	{
		_ring.Progress = (float)_vm.CalorieProgress;
		RingView.Invalidate();
	}

	private bool _onboardingChecked;

	protected override async void OnAppearing()
	{
		base.OnAppearing();
		await _vm.LoadAsync();

		if (!_onboardingChecked)
		{
			_onboardingChecked = true;
			var profile = await _db.GetProfileAsync();
			if (!profile.OnboardingDone)
				await Shell.Current.GoToAsync("onboarding");
		}
	}

	private async void OnPrevDay(object? sender, EventArgs e)
	{
		_vm.PrevDay();
		await _vm.LoadAsync();
	}

	private async void OnNextDay(object? sender, EventArgs e)
	{
		_vm.NextDay();
		await _vm.LoadAsync();
	}

	private async void OnToday(object? sender, EventArgs e)
	{
		_vm.GoToday();
		await _vm.LoadAsync();
	}

	private async void OnDayTapped(object? sender, TappedEventArgs e)
	{
		if (sender is BindableObject bo && bo.BindingContext is DayCell cell)
		{
			_vm.SelectedDate = cell.Date;
			await _vm.LoadAsync();
		}
	}

	private async void OnRepeatMeal(object? sender, EventArgs e)
	{
		if (sender is not BindableObject bo || bo.BindingContext is not MealGroup mg)
			return;

		var prev = _vm.SelectedDate.AddDays(-1);
		var ok = await DisplayAlert("Zopakovat jídlo",
			$"Zkopírovat „{mg.Title}\" z {prev:dd. MM.} do {_vm.SelectedDate:dd. MM.}?",
			"Zkopírovat", "Zrušit");
		if (!ok)
			return;

		var n = await _vm.RepeatMealFromPreviousDayAsync(mg.Type);
		if (n == 0)
			await DisplayAlert("Zopakovat jídlo", $"Předchozí den v „{mg.Title}\" nic nemá.", "OK");
	}

	private async void OnAddFood(object? sender, EventArgs e)
	{
		// Open the full add-food screen (search + Open Food Facts + barcode).
		await Shell.Current.GoToAsync($"addfood?meal={(int)MealType.Breakfast}&date={_vm.SelectedDate:yyyy-MM-dd}");
	}

	private async void OnComposeMeal(object? sender, EventArgs e)
	{
		// Build a whole meal (main + side) and log it at once, for the viewed day.
		await Shell.Current.GoToAsync($"mealbuilder?meal={(int)MealType.Lunch}&date={_vm.SelectedDate:yyyy-MM-dd}");
	}

	private async void OnQuickAction(object? sender, EventArgs e)
	{
		await DisplayAlert("Zatím TODO",
			"Hlasový zápis přijde v další fázi.", "OK");
	}

	private async void OnPhoto(object? sender, EventArgs e)
	{
		if (!await _vision.HasApiKeyAsync())
		{
			await DisplayAlert("AI z fotky", "Nejdřív nastav AI klíč v záložce Víc.", "OK");
			return;
		}

		FileResult? photo = null;
		try { photo = await MediaPicker.Default.CapturePhotoAsync(); }
		catch { }
		if (photo is null)
		{
			try { photo = await MediaPicker.Default.PickPhotoAsync(); }
			catch { }
		}
		if (photo is null)
			return;

		byte[] bytes;
		using (var stream = await photo.OpenReadAsync())
		using (var ms = new MemoryStream())
		{
			await stream.CopyToAsync(ms);
			bytes = ms.ToArray();
		}

		IReadOnlyList<RecognizedFood> items;
		try
		{
			items = await _vision.RecognizeAsync(bytes);
		}
		catch
		{
			await DisplayAlert("AI z fotky", "Rozpoznání selhalo.", "OK");
			return;
		}

		if (items.Count == 0)
		{
			await DisplayAlert("AI z fotky", "Nic jsem nerozpoznal.", "OK");
			return;
		}

		int added = 0;
		foreach (var r in items)
		{
			var ok = await DisplayAlert("Rozpoznáno (uprav gramáž potvrzením)",
				$"{r.Name}\n{r.Grams:0} g · {r.Kcal:0} kcal\nB {r.Protein:0} / S {r.Carbs:0} / T {r.Fat:0} g",
				"Přidat do snídaně", "Přeskočit");
			if (!ok)
				continue;

			await _db.AddEntryAsync(new FoodEntry
			{
				Date = _vm.SelectedDate,
				Meal = MealType.Breakfast,
				Name = r.Name,
				Grams = r.Grams,
				Kcal = r.Kcal,
				Protein = r.Protein,
				Carbs = r.Carbs,
				Fat = r.Fat
			});
			added++;
		}

		if (added > 0)
			await _vm.LoadAsync();
	}

	private async void OnAddWater(object? sender, EventArgs e)
	{
		if (sender is Button b && b.CommandParameter is string s
			&& double.TryParse(s, out var ml))
		{
			await _vm.AddWaterAsync(ml);
		}
	}

	private async void OnEntryTapped(object? sender, TappedEventArgs e)
	{
		if (sender is not BindableObject bo || bo.BindingContext is not FoodEntry entry)
			return;

		var action = await DisplayActionSheet(entry.Name, "Zrušit", "Smazat", "Upravit gramáž");
		if (action == "Smazat")
		{
			await _vm.DeleteAsync(entry);
		}
		else if (action == "Upravit gramáž")
		{
			var raw = await DisplayPromptAsync(entry.Name, "Nová gramáž (g):", "Uložit", "Zrušit",
				initialValue: entry.Grams.ToString("0"), keyboard: Keyboard.Numeric);
			if (string.IsNullOrWhiteSpace(raw))
				return;
			raw = raw.Replace(',', '.');
			if (double.TryParse(raw, System.Globalization.NumberStyles.Any,
					System.Globalization.CultureInfo.InvariantCulture, out var g) && g > 0)
			{
				await _vm.EditGramsAsync(entry, g);
			}
		}
	}
}
