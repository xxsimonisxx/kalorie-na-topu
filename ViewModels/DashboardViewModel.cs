using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using KalorieApp.Models;
using KalorieApp.Services;

namespace KalorieApp.ViewModels;

// A meal section (Breakfast, Lunch, ...) with its logged entries.
public class MealGroup
{
	public MealType Type { get; set; }
	public string Title { get; set; } = "";
	public string Emoji { get; set; } = "";
	public ObservableCollection<FoodEntry> Entries { get; set; } = new();
	public double Kcal => Entries.Sum(e => e.Kcal);
	public string KcalLabel => $"{Kcal:0} kcal";
}

// One day in the week strip at the top of the dashboard.
public class DayCell
{
	public DateTime Date { get; set; }
	public string DayName { get; set; } = "";
	public int DayNum { get; set; }
	public bool IsSelected { get; set; }
}

public partial class DashboardViewModel : ObservableObject
{
	private readonly Database _db;
	private readonly NutritionCalculator _calc;
	private readonly IHealthService _health;

	public DashboardViewModel(Database db, NutritionCalculator calc, IHealthService health)
	{
		_db = db;
		_calc = calc;
		_health = health;
	}

	// Fired whenever data is (re)loaded so the page can repaint the ring.
	public event Action? Reloaded;

	[ObservableProperty] private DateTime selectedDate = DateTime.Today;
	[ObservableProperty] private int eatenKcal;
	[ObservableProperty] private int goalKcal = 2000;
	[ObservableProperty] private int activityKcal; // placeholder until HealthKit
	[ObservableProperty] private double proteinG;
	[ObservableProperty] private double carbsG;
	[ObservableProperty] private double fatG;
	[ObservableProperty] private double waterMl;
	[ObservableProperty] private int waterTargetMl = 2200;

	private DailyTargets _targets = new();

	public ObservableCollection<MealGroup> Meals { get; } = new();
	public ObservableCollection<DayCell> WeekDays { get; } = new();

	public double CalorieProgress => GoalKcal <= 0 ? 0 : Math.Clamp((double)EatenKcal / GoalKcal, 0, 1);
	public int RemainingKcal => Math.Max(0, GoalKcal - EatenKcal);
	public int PercentEaten => GoalKcal <= 0 ? 0 : (int)Math.Round(100.0 * EatenKcal / GoalKcal);
	public string GoalLabel => $"/ {GoalKcal} kcal";
	public string DateLabel => SelectedDate.ToString("dd. MM.");
	public bool IsToday => SelectedDate.Date == DateTime.Today;

	public double ProteinProgress => _targets.ProteinG <= 0 ? 0 : Math.Clamp(ProteinG / _targets.ProteinG, 0, 1);
	public double CarbsProgress => _targets.CarbsG <= 0 ? 0 : Math.Clamp(CarbsG / _targets.CarbsG, 0, 1);
	public double FatProgress => _targets.FatG <= 0 ? 0 : Math.Clamp(FatG / _targets.FatG, 0, 1);

	public string ProteinLabel => $"{ProteinG:0} / {_targets.ProteinG} g";
	public string CarbsLabel => $"{CarbsG:0} / {_targets.CarbsG} g";
	public string FatLabel => $"{FatG:0} / {_targets.FatG} g";

	public double WaterProgress => WaterTargetMl <= 0 ? 0 : Math.Clamp(WaterMl / WaterTargetMl, 0, 1);
	public string WaterLabel => $"{WaterMl / 1000.0:0.00} / {WaterTargetMl / 1000.0:0.0} l";

	public async Task LoadAsync()
	{
		var profile = await _db.GetProfileAsync();
		_targets = _calc.Targets(profile);
		GoalKcal = _targets.Calories;
		WaterTargetMl = profile.WaterTargetMl;

		var entries = await _db.GetEntriesForDayAsync(SelectedDate);
		EatenKcal = (int)Math.Round(entries.Sum(e => e.Kcal));
		ProteinG = entries.Sum(e => e.Protein);
		CarbsG = entries.Sum(e => e.Carbs);
		FatG = entries.Sum(e => e.Fat);
		WaterMl = await _db.GetWaterMlAsync(SelectedDate);

		// Active energy from Apple Health (iOS). No-op elsewhere → 0. Shown separately,
		// not added to the calorie goal (avoids double-counting activity).
		try { ActivityKcal = await _health.GetActiveEnergyAsync(SelectedDate); }
		catch { ActivityKcal = 0; }

		BuildMeals(entries);
		BuildWeek();
		NotifyComputed();
		Reloaded?.Invoke();
	}

	private void BuildWeek()
	{
		WeekDays.Clear();
		// Monday as the first day of the week.
		int offset = ((int)SelectedDate.DayOfWeek + 6) % 7;
		var monday = SelectedDate.Date.AddDays(-offset);
		string[] names = { "Po", "Út", "St", "Čt", "Pá", "So", "Ne" };
		for (int i = 0; i < 7; i++)
		{
			var d = monday.AddDays(i);
			WeekDays.Add(new DayCell
			{
				Date = d,
				DayName = names[i],
				DayNum = d.Day,
				IsSelected = d.Date == SelectedDate.Date
			});
		}
	}

	private void BuildMeals(List<FoodEntry> entries)
	{
		Meals.Clear();
		var defs = new (MealType t, string title, string emoji)[]
		{
			(MealType.Breakfast, "Snídaně", "🥣"),
			(MealType.MorningSnack, "Dopolední svačina", "🥪"),
			(MealType.Lunch, "Oběd", "🍚"),
			(MealType.AfternoonSnack, "Odpolední svačina", "🍎"),
			(MealType.Dinner, "Večeře", "🍽"),
			(MealType.SecondDinner, "Druhá večeře", "🌙"),
		};

		foreach (var d in defs)
		{
			var g = new MealGroup { Type = d.t, Title = d.title, Emoji = d.emoji };
			foreach (var e in entries.Where(x => x.Meal == d.t))
				g.Entries.Add(e);
			Meals.Add(g);
		}
	}

	private void NotifyComputed()
	{
		OnPropertyChanged(nameof(CalorieProgress));
		OnPropertyChanged(nameof(RemainingKcal));
		OnPropertyChanged(nameof(PercentEaten));
		OnPropertyChanged(nameof(GoalLabel));
		OnPropertyChanged(nameof(DateLabel));
		OnPropertyChanged(nameof(IsToday));
		OnPropertyChanged(nameof(ProteinProgress));
		OnPropertyChanged(nameof(CarbsProgress));
		OnPropertyChanged(nameof(FatProgress));
		OnPropertyChanged(nameof(ProteinLabel));
		OnPropertyChanged(nameof(CarbsLabel));
		OnPropertyChanged(nameof(FatLabel));
		OnPropertyChanged(nameof(WaterProgress));
		OnPropertyChanged(nameof(WaterLabel));
	}

	public async Task AddWaterAsync(double deltaMl)
	{
		await _db.AddWaterAsync(SelectedDate, deltaMl);
		await LoadAsync();
	}

	public async Task DeleteAsync(FoodEntry entry)
	{
		await _db.DeleteEntryAsync(entry);
		await LoadAsync();
	}

	public async Task EditGramsAsync(FoodEntry entry, double newGrams)
	{
		if (entry.Grams <= 0 || newGrams <= 0) return;
		double f = newGrams / entry.Grams;
		entry.Kcal *= f;
		entry.Protein *= f;
		entry.Carbs *= f;
		entry.Fat *= f;
		entry.Grams = newGrams;
		await _db.UpdateEntryAsync(entry);
		await LoadAsync();
	}

	public Task<List<FoodItem>> GetFoodsAsync() => _db.GetFoodsAsync();

	public async Task AddQuickAsync(FoodItem f, double grams, MealType meal)
	{
		double factor = grams / 100.0;
		await _db.AddEntryAsync(new FoodEntry
		{
			Date = SelectedDate,
			Meal = meal,
			Name = f.Name,
			Grams = grams,
			Kcal = f.KcalPer100 * factor,
			Protein = f.ProteinPer100 * factor,
			Carbs = f.CarbsPer100 * factor,
			Fat = f.FatPer100 * factor
		});
		await LoadAsync();
	}

	[RelayCommand]
	private async Task DeleteEntry(FoodEntry entry)
	{
		await _db.DeleteEntryAsync(entry);
		await LoadAsync();
	}

	// Copy one meal from the previous day into the currently shown day as new, independent
	// entries (Atra's recommendation: specific meal, not the whole day; snapshot values, new IDs).
	public async Task<int> RepeatMealFromPreviousDayAsync(MealType meal)
	{
		var prev = SelectedDate.AddDays(-1);
		var source = (await _db.GetEntriesForDayAsync(prev)).Where(e => e.Meal == meal).ToList();
		foreach (var e in source)
		{
			await _db.AddEntryAsync(new FoodEntry
			{
				Date = SelectedDate,
				Meal = meal,
				Name = e.Name,
				Grams = e.Grams,
				Kcal = e.Kcal,
				Protein = e.Protein,
				Carbs = e.Carbs,
				Fat = e.Fat
			});
		}
		if (source.Count > 0)
			await LoadAsync();
		return source.Count;
	}

	public void PrevDay() => SelectedDate = SelectedDate.AddDays(-1);
	public void NextDay() => SelectedDate = SelectedDate.AddDays(1);
	public void GoToday() => SelectedDate = DateTime.Today;
}
