using SQLite;

namespace KalorieApp.Models;

// A saved composite meal ("sestava") — e.g. a usual lunch of a main dish + a side.
// Reusable: load it into the meal builder and log the whole thing at once.
public class MealTemplate
{
	[PrimaryKey, AutoIncrement]
	public int Id { get; set; }

	public string Name { get; set; } = "";
}

// One component of a saved meal. Nutrition is stored per 100 g together with the
// chosen grams, so a loaded template can be rescaled or re-costed correctly.
public class MealTemplateItem
{
	[PrimaryKey, AutoIncrement]
	public int Id { get; set; }

	[Indexed]
	public int TemplateId { get; set; }

	public string Name { get; set; } = "";
	public double Grams { get; set; }

	public double KcalPer100 { get; set; }
	public double ProteinPer100 { get; set; }
	public double CarbsPer100 { get; set; }
	public double FatPer100 { get; set; }
}
