using System.Globalization;
using System.Text.Json;
using KalorieApp.Models;
using KalorieApp.Services;
using Microsoft.Maui.ApplicationModel.DataTransfer;
using Microsoft.Maui.Storage;

namespace KalorieApp.Views;

public partial class SettingsPage : ContentPage
{
	private readonly Database _db;
	private readonly NutritionCalculator _calc;
	private readonly IHealthService _health;

	public SettingsPage(Database db, NutritionCalculator calc, IHealthService health)
	{
		InitializeComponent();
		_db = db;
		_calc = calc;
		_health = health;
	}

	protected override async void OnAppearing()
	{
		base.OnAppearing();
		var p = await _db.GetProfileAsync();

		SexPicker.SelectedIndex = (int)p.Sex;
		GoalPicker.SelectedIndex = (int)p.Goal;
		ActivityPicker.SelectedIndex = (int)p.Activity;
		BirthYearEntry.Text = p.BirthYear.ToString();
		HeightEntry.Text = p.HeightCm.ToString(CultureInfo.InvariantCulture);
		WeightEntry.Text = p.WeightKg.ToString(CultureInfo.InvariantCulture);
		GoalWeightEntry.Text = p.GoalWeightKg.ToString(CultureInfo.InvariantCulture);
		WaterTargetEntry.Text = p.WaterTargetMl.ToString();

		ShowTargets(p);
	}

	private async void OnSave(object? sender, EventArgs e)
	{
		var p = await _db.GetProfileAsync();

		p.Sex = (Sex)Math.Max(0, SexPicker.SelectedIndex);
		p.Goal = (Goal)Math.Max(0, GoalPicker.SelectedIndex);
		p.Activity = (ActivityLevel)Math.Max(0, ActivityPicker.SelectedIndex);
		p.BirthYear = ParseInt(BirthYearEntry.Text, p.BirthYear);
		p.HeightCm = ParseDouble(HeightEntry.Text, p.HeightCm);
		p.WeightKg = ParseDouble(WeightEntry.Text, p.WeightKg);
		p.GoalWeightKg = ParseDouble(GoalWeightEntry.Text, p.GoalWeightKg);
		p.WaterTargetMl = ParseInt(WaterTargetEntry.Text, p.WaterTargetMl);

		await _db.SaveProfileAsync(p);
		ShowTargets(p);
		await DisplayAlert("Uloženo", "Parametry uloženy. Přehled teď počítá s novým cílem.", "OK");
	}

	private async void OnSaveKey(object? sender, EventArgs e)
	{
		var key = AiKeyEntry.Text?.Trim();
		if (string.IsNullOrWhiteSpace(key))
		{
			await DisplayAlert("AI klíč", "Zadej klíč (sk-ant-…).", "OK");
			return;
		}
		try
		{
			await SecureStorage.Default.SetAsync("ai_api_key", key);
			AiKeyEntry.Text = "";
			await DisplayAlert("AI klíč", "Uloženo do Keychainu zařízení.", "OK");
		}
		catch
		{
			await DisplayAlert("AI klíč", "Uložení selhalo (SecureStorage není dostupné).", "OK");
		}
	}

	private async void OnConnectHealth(object? sender, EventArgs e)
	{
		if (!_health.IsSupported)
		{
			HealthStatus.Text = "Apple Health je dostupné jen na iPhonu.";
			return;
		}
		var ok = await _health.RequestAuthorizationAsync();
		HealthStatus.Text = ok
			? "Health: oprávnění vyžádáno (zkontroluj v appce Zdraví)."
			: "Health: oprávnění nebylo uděleno.";
	}

	private async void OnExport(object? sender, EventArgs e)
	{
		try
		{
			var backup = new
			{
				exportedAt = DateTime.Now,
				profile = await _db.GetProfileAsync(),
				entries = await _db.GetAllEntriesAsync(),
				weights = await _db.GetWeightsAsync(),
				foods = await _db.GetFoodsAsync()
			};
			var json = JsonSerializer.Serialize(backup, new JsonSerializerOptions { WriteIndented = true });
			var path = Path.Combine(FileSystem.CacheDirectory, $"kalorie-zaloha-{DateTime.Now:yyyyMMdd-HHmm}.json");
			await File.WriteAllTextAsync(path, json);

			await Share.Default.RequestAsync(new ShareFileRequest
			{
				Title = "Záloha Kalorie",
				File = new ShareFile(path)
			});
		}
		catch (Exception ex)
		{
			await DisplayAlert("Záloha", "Export selhal: " + ex.Message, "OK");
		}
	}

	private void ShowTargets(UserProfile p)
	{
		var t = _calc.Targets(p);
		TargetLabel.Text =
			$"{t.Calories} kcal/den\nBílkoviny {t.ProteinG} g · Sacharidy {t.CarbsG} g · Tuky {t.FatG} g\n" +
			$"(BMR {_calc.Bmr(p):0} kcal, TDEE {_calc.Tdee(p):0} kcal, věk {_calc.Age(p)})";
	}

	private static int ParseInt(string? s, int fallback)
		=> int.TryParse(s, out var v) ? v : fallback;

	private static double ParseDouble(string? s, double fallback)
	{
		if (string.IsNullOrWhiteSpace(s)) return fallback;
		s = s.Replace(',', '.');
		return double.TryParse(s, NumberStyles.Any, CultureInfo.InvariantCulture, out var v) ? v : fallback;
	}
}
