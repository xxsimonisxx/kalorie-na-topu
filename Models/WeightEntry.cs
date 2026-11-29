using SQLite;

namespace KalorieApp.Models;

public class WeightEntry
{
	[PrimaryKey, AutoIncrement]
	public int Id { get; set; }

	[Indexed]
	public DateTime Date { get; set; }

	public double WeightKg { get; set; }

	public string Display => $"{Date:dd. MM. yyyy} — {WeightKg:0.0} kg";
}
