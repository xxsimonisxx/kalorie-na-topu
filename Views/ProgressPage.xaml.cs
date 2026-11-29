using KalorieApp.Drawables;
using KalorieApp.Models;
using KalorieApp.Services;

namespace KalorieApp.Views;

public partial class ProgressPage : ContentPage
{
	private readonly Database _db;
	private readonly NutritionCalculator _calc;
	private readonly MiniChartDrawable _weightChart = new();
	private readonly MiniChartDrawable _energyChart = new() { Bars = true, Accent = Microsoft.Maui.Graphics.Color.FromArgb("#7FBF3F") };

	public ProgressPage(Database db, NutritionCalculator calc)
	{
		InitializeComponent();
		_db = db;
		_calc = calc;
		WeightChart.Drawable = _weightChart;
		EnergyChart.Drawable = _energyChart;
	}

	protected override async void OnAppearing()
	{
		base.OnAppearing();
		await RefreshAsync();
	}

	private async Task RefreshAsync()
	{
		var profile = await _db.GetProfileAsync();
		var weights = await _db.GetWeightsAsync(); // chronological

		var latest = weights.Count > 0 ? weights[^1].WeightKg : profile.WeightKg;
		CurrentWeightLabel.Text = $"{latest:0.0} kg";
		GoalWeightLabel.Text = $"cíl {profile.GoalWeightKg:0.0} kg";

		// Weight chart
		_weightChart.Values = weights.Select(w => w.WeightKg).ToList();
		_weightChart.Labels = weights.Select(w => w.Date.ToString("d.M.")).ToList();
		_weightChart.GoalLine = profile.GoalWeightKg;
		WeightChart.Invalidate();

		// Energy chart — last 7 days intake vs goal
		var targets = _calc.Targets(profile);
		var values = new List<double>();
		var labels = new List<string>();
		for (int i = 6; i >= 0; i--)
		{
			var day = DateTime.Today.AddDays(-i);
			var entries = await _db.GetEntriesForDayAsync(day);
			values.Add(entries.Sum(e => e.Kcal));
			labels.Add(day.ToString("d.M."));
		}
		_energyChart.Values = values;
		_energyChart.Labels = labels;
		_energyChart.GoalLine = targets.Calories;
		EnergyChart.Invalidate();

		// History list (newest first)
		var list = weights.ToList();
		list.Reverse();
		WeightList.ItemsSource = list;
	}

	private async void OnRecordWeight(object? sender, EventArgs e)
	{
		var result = await DisplayPromptAsync("Zaznamenat váhu", "Zadej aktuální váhu v kg:",
			accept: "Uložit", cancel: "Zrušit", keyboard: Keyboard.Numeric);

		if (string.IsNullOrWhiteSpace(result))
			return;

		result = result.Replace(',', '.');
		if (!double.TryParse(result, System.Globalization.NumberStyles.Any,
				System.Globalization.CultureInfo.InvariantCulture, out var kg) || kg <= 0)
		{
			await DisplayAlert("Chyba", "Neplatná hodnota.", "OK");
			return;
		}

		await _db.AddWeightAsync(new WeightEntry { Date = DateTime.Today, WeightKg = kg });
		await RefreshAsync();
	}
}
