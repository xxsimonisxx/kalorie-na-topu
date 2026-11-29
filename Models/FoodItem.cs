using SQLite;

namespace KalorieApp.Models;

// A food in the local database (nutrition stated per 100 g).
// Later filled from Open Food Facts (by barcode), AI recognition, or manual entry.
public class FoodItem
{
	[PrimaryKey, AutoIncrement]
	public int Id { get; set; }

	public string Name { get; set; } = "";
	public string? Barcode { get; set; }

	public double KcalPer100 { get; set; }
	public double ProteinPer100 { get; set; }
	public double CarbsPer100 { get; set; }
	public double FatPer100 { get; set; }

	public bool IsFavorite { get; set; }

	public string Summary => $"{KcalPer100:0} kcal / 100 g";
}
