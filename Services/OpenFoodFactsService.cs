using System.Globalization;
using System.Text.Json;
using KalorieApp.Models;

namespace KalorieApp.Services;

// Looks up foods in the free Open Food Facts database:
//  - SearchAsync: by name — uses the new Search-a-licious API (search.openfoodfacts.org).
//    The legacy cgi/search.pl endpoint is overloaded and returns HTTP 503, which is why
//    name search used to silently find nothing and forced manual calorie entry.
//  - LookupBarcodeAsync: by EAN/barcode via the world.openfoodfacts.org v2 product API.
// Nutrition is normalised to per-100 g FoodItem. Network failures return empty/null (never throw).
public class OpenFoodFactsService
{
	private readonly HttpClient _http;

	public OpenFoodFactsService()
	{
		_http = new HttpClient { Timeout = TimeSpan.FromSeconds(20) };
		// Open Food Facts asks every client to identify itself.
		_http.DefaultRequestHeaders.UserAgent.ParseAdd("KalorieApp/0.2 (personal use)");
	}

	// v2 product API supports the localised product_name_cs field.
	private const string BarcodeFields = "code,product_name,product_name_cs,brands,nutriments";
	// Search-a-licious index fields (product_name_cs is not a valid index field there).
	private const string SearchFields = "code,product_name,brands,nutriments";

	public async Task<List<FoodItem>> SearchAsync(string query, CancellationToken ct = default)
	{
		var list = new List<FoodItem>();
		if (string.IsNullOrWhiteSpace(query)) return list;

		var url = "https://search.openfoodfacts.org/search?page_size=25"
				+ $"&fields={SearchFields}"
				+ $"&q={Uri.EscapeDataString(query.Trim())}";
		try
		{
			using var stream = await _http.GetStreamAsync(url, ct);
			using var doc = await JsonDocument.ParseAsync(stream, cancellationToken: ct);
			// Search-a-licious returns results under "hits".
			if (doc.RootElement.TryGetProperty("hits", out var hits) && hits.ValueKind == JsonValueKind.Array)
			{
				foreach (var p in hits.EnumerateArray())
				{
					var item = MapProduct(p);
					// A calorie tracker has no use for products with no energy value — skip them.
					if (item is not null && item.KcalPer100 > 0) list.Add(item);
				}
			}
		}
		catch
		{
			// swallow — caller shows "nic nenalezeno / offline"
		}
		return list;
	}

	public async Task<FoodItem?> LookupBarcodeAsync(string barcode, CancellationToken ct = default)
	{
		if (string.IsNullOrWhiteSpace(barcode)) return null;
		var code = new string(barcode.Where(char.IsDigit).ToArray());
		if (code.Length < 6) return null;

		var url = $"https://world.openfoodfacts.org/api/v2/product/{code}.json?fields={BarcodeFields}";
		try
		{
			using var stream = await _http.GetStreamAsync(url, ct);
			using var doc = await JsonDocument.ParseAsync(stream, cancellationToken: ct);
			var root = doc.RootElement;
			if (root.TryGetProperty("status", out var st) && st.ValueKind == JsonValueKind.Number
				&& st.GetInt32() == 1 && root.TryGetProperty("product", out var prod))
			{
				return MapProduct(prod, code);
			}
		}
		catch
		{
		}
		return null;
	}

	private static FoodItem? MapProduct(JsonElement p, string? fallbackBarcode = null)
	{
		var name = GetString(p, "product_name_cs") ?? GetString(p, "product_name") ?? "";
		var brands = GetString(p, "brands");
		if (string.IsNullOrWhiteSpace(name)) name = brands ?? "";
		name = name.Trim();
		if (string.IsNullOrWhiteSpace(name)) return null;

		if (!string.IsNullOrWhiteSpace(brands)
			&& !name.Contains(brands.Split(',')[0].Trim(), StringComparison.OrdinalIgnoreCase))
		{
			name = $"{name} · {brands.Split(',')[0].Trim()}";
		}

		double kcal = 0, protein = 0, carbs = 0, fat = 0;
		if (p.TryGetProperty("nutriments", out var n) && n.ValueKind == JsonValueKind.Object)
		{
			kcal = GetNum(n, "energy-kcal_100g");
			if (kcal <= 0)
			{
				var kj = GetNum(n, "energy_100g"); // frequently kJ
				if (kj > 0) kcal = kj / 4.184;
			}
			protein = GetNum(n, "proteins_100g");
			carbs = GetNum(n, "carbohydrates_100g");
			fat = GetNum(n, "fat_100g");
		}

		return new FoodItem
		{
			Name = name,
			Barcode = GetString(p, "code") ?? fallbackBarcode,
			KcalPer100 = Math.Round(kcal, 1),
			ProteinPer100 = Math.Round(protein, 1),
			CarbsPer100 = Math.Round(carbs, 1),
			FatPer100 = Math.Round(fat, 1)
		};
	}

	private static string? GetString(JsonElement e, string prop)
		=> e.TryGetProperty(prop, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() : null;

	private static double GetNum(JsonElement e, string prop)
	{
		if (!e.TryGetProperty(prop, out var v)) return 0;
		return v.ValueKind switch
		{
			JsonValueKind.Number => v.GetDouble(),
			JsonValueKind.String when double.TryParse(v.GetString(), NumberStyles.Any, CultureInfo.InvariantCulture, out var d) => d,
			_ => 0
		};
	}
}
