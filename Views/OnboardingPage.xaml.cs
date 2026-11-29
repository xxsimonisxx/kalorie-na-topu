using System.Globalization;
using KalorieApp.Models;
using KalorieApp.Services;

namespace KalorieApp.Views;

public partial class OnboardingPage : ContentPage
{
	private readonly Database _db;

	public OnboardingPage(Database db)
	{
		InitializeComponent();
		_db = db;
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
	}

	private async void OnStart(object? sender, EventArgs e)
	{
		var p = await _db.GetProfileAsync();
		p.Sex = (Sex)Math.Max(0, SexPicker.SelectedIndex);
		p.Goal = (Goal)Math.Max(0, GoalPicker.SelectedIndex);
		p.Activity = (ActivityLevel)Math.Max(0, ActivityPicker.SelectedIndex);
		p.BirthYear = ParseInt(BirthYearEntry.Text, p.BirthYear);
		p.HeightCm = ParseDouble(HeightEntry.Text, p.HeightCm);
		p.WeightKg = ParseDouble(WeightEntry.Text, p.WeightKg);
		p.GoalWeightKg = ParseDouble(GoalWeightEntry.Text, p.GoalWeightKg);
		p.OnboardingDone = true;
		await _db.SaveProfileAsync(p);

		await Shell.Current.GoToAsync("..");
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
