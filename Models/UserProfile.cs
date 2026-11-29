using SQLite;

namespace KalorieApp.Models;

// Single-row table (Id is always 1) holding the user's parameters and goal.
public class UserProfile
{
	[PrimaryKey]
	public int Id { get; set; } = 1;

	public Sex Sex { get; set; } = Sex.Male;
	public int BirthYear { get; set; } = 1995;
	public double HeightCm { get; set; } = 178;
	public double WeightKg { get; set; } = 75;
	public double GoalWeightKg { get; set; } = 72;
	public Goal Goal { get; set; } = Goal.Maintain;
	public ActivityLevel Activity { get; set; } = ActivityLevel.Light;

	// Optional manual override for the daily calorie goal. 0 = compute automatically.
	public int ManualCalorieGoal { get; set; } = 0;

	// Daily water target in millilitres.
	public int WaterTargetMl { get; set; } = 2200;

	// Set to true once the first-run onboarding has been completed.
	public bool OnboardingDone { get; set; } = false;
}
