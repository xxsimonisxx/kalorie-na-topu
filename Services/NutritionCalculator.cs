using KalorieApp.Models;

namespace KalorieApp.Services;

public class DailyTargets
{
	public int Calories { get; set; }
	public int ProteinG { get; set; }
	public int CarbsG { get; set; }
	public int FatG { get; set; }
}

// Mifflin-St Jeor BMR -> TDEE (activity factor) -> goal adjustment -> macro split.
public class NutritionCalculator
{
	public int Age(UserProfile p) => Math.Max(0, DateTime.Now.Year - p.BirthYear);

	public double Bmr(UserProfile p)
	{
		double s = p.Sex == Sex.Male ? 5 : -161;
		return 10 * p.WeightKg + 6.25 * p.HeightCm - 5 * Age(p) + s;
	}

	public double ActivityFactor(ActivityLevel a) => a switch
	{
		ActivityLevel.Sedentary => 1.2,
		ActivityLevel.Light => 1.375,
		ActivityLevel.Moderate => 1.55,
		ActivityLevel.Active => 1.725,
		ActivityLevel.VeryActive => 1.9,
		_ => 1.2
	};

	public double Tdee(UserProfile p) => Bmr(p) * ActivityFactor(p.Activity);

	public DailyTargets Targets(UserProfile p)
	{
		double cals;
		if (p.ManualCalorieGoal > 0)
		{
			cals = p.ManualCalorieGoal;
		}
		else
		{
			cals = Tdee(p) + p.Goal switch
			{
				Goal.Lose => -500,
				Goal.Gain => +350,
				_ => 0
			};
		}

		cals = Math.Max(1200, cals);

		// Macro split: protein 2 g/kg bodyweight, fat 25 % of energy, remainder carbs.
		double protein = 2.0 * p.WeightKg;
		double fat = cals * 0.25 / 9.0;
		double carbs = (cals - (protein * 4 + fat * 9)) / 4.0;
		if (carbs < 0) carbs = 0;

		return new DailyTargets
		{
			Calories = (int)Math.Round(cals),
			ProteinG = (int)Math.Round(protein),
			CarbsG = (int)Math.Round(carbs),
			FatG = (int)Math.Round(fat)
		};
	}
}
