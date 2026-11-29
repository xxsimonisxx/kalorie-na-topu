using SQLite;

namespace KalorieApp.Models;

// Water intake per day. Keyed by the date (yyyy-MM-dd) so there is one row per day.
public class WaterLog
{
	[PrimaryKey]
	public string DateKey { get; set; } = "";

	public double Milliliters { get; set; }

	public static string KeyFor(DateTime day) => day.ToString("yyyy-MM-dd");
}
