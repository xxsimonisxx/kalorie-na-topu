using SQLite;

namespace KalorieApp.Models;

// One logged portion eaten on a given day/meal. Absolute values are stored
// so history stays correct even if the source FoodItem later changes.
public class FoodEntry
{
	[PrimaryKey, AutoIncrement]
	public int Id { get; set; }

	[Indexed]
	public DateTime Date { get; set; }

	public MealType Meal { get; set; }

	public string Name { get; set; } = "";
	public double Grams { get; set; }

	public double Kcal { get; set; }
	public double Protein { get; set; }
	public double Carbs { get; set; }
	public double Fat { get; set; }

	public string Display => $"{Grams:0} g · {Kcal:0} kcal";
}
