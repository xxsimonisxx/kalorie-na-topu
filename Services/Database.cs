using KalorieApp.Models;
using SQLite;

namespace KalorieApp.Services;

// Thin async wrapper over a local SQLite file. Lazily initialised on first use.
public class Database
{
	private SQLiteAsyncConnection? _db;

	private async Task InitAsync()
	{
		if (_db is not null) return;

		var path = Path.Combine(FileSystem.AppDataDirectory, "kalorie.db3");
		_db = new SQLiteAsyncConnection(path);

		await _db.CreateTableAsync<UserProfile>();
		await _db.CreateTableAsync<FoodItem>();
		await _db.CreateTableAsync<FoodEntry>();
		await _db.CreateTableAsync<WeightEntry>();
		await _db.CreateTableAsync<WaterLog>();
		await _db.CreateTableAsync<MealTemplate>();
		await _db.CreateTableAsync<MealTemplateItem>();

		await SeedAsync();
	}

	private async Task SeedAsync()
	{
		if (await _db!.Table<UserProfile>().CountAsync() == 0)
			await _db.InsertAsync(new UserProfile());

		if (await _db.Table<FoodItem>().CountAsync() == 0)
		{
			await _db.InsertAllAsync(new[]
			{
				new FoodItem { Name = "Ovesná kaše", KcalPer100 = 370, ProteinPer100 = 13, CarbsPer100 = 60, FatPer100 = 7, IsFavorite = true },
				new FoodItem { Name = "Kuřecí prso", KcalPer100 = 110, ProteinPer100 = 23, CarbsPer100 = 0, FatPer100 = 2, IsFavorite = true },
				new FoodItem { Name = "Rýže vařená", KcalPer100 = 130, ProteinPer100 = 2.7, CarbsPer100 = 28, FatPer100 = 0.3 },
				new FoodItem { Name = "Banán", KcalPer100 = 89, ProteinPer100 = 1.1, CarbsPer100 = 23, FatPer100 = 0.3 },
				new FoodItem { Name = "Vejce", KcalPer100 = 155, ProteinPer100 = 13, CarbsPer100 = 1.1, FatPer100 = 11 },
				new FoodItem { Name = "Tvaroh polotučný", KcalPer100 = 95, ProteinPer100 = 13, CarbsPer100 = 4, FatPer100 = 3 },
			});
		}
	}

	// ---- Profile ----
	public async Task<UserProfile> GetProfileAsync()
	{
		await InitAsync();
		return await _db!.FindAsync<UserProfile>(1) ?? new UserProfile();
	}

	public async Task SaveProfileAsync(UserProfile p)
	{
		await InitAsync();
		p.Id = 1;
		await _db!.InsertOrReplaceAsync(p);
	}

	// ---- Food entries (diary) ----
	public async Task<List<FoodEntry>> GetEntriesForDayAsync(DateTime day)
	{
		await InitAsync();
		var d = day.Date;
		return await _db!.Table<FoodEntry>().Where(e => e.Date == d).ToListAsync();
	}

	public async Task AddEntryAsync(FoodEntry e)
	{
		await InitAsync();
		e.Date = e.Date.Date;
		await _db!.InsertAsync(e);
	}

	public async Task<List<FoodEntry>> GetAllEntriesAsync()
	{
		await InitAsync();
		return await _db!.Table<FoodEntry>().OrderBy(e => e.Date).ToListAsync();
	}

	public async Task UpdateEntryAsync(FoodEntry e)
	{
		await InitAsync();
		await _db!.UpdateAsync(e);
	}

	public async Task DeleteEntryAsync(FoodEntry e)
	{
		await InitAsync();
		await _db!.DeleteAsync(e);
	}

	// ---- Water ----
	public async Task<double> GetWaterMlAsync(DateTime day)
	{
		await InitAsync();
		var row = await _db!.FindAsync<WaterLog>(WaterLog.KeyFor(day));
		return row?.Milliliters ?? 0;
	}

	public async Task AddWaterAsync(DateTime day, double deltaMl)
	{
		await InitAsync();
		var key = WaterLog.KeyFor(day);
		var row = await _db!.FindAsync<WaterLog>(key) ?? new WaterLog { DateKey = key };
		row.Milliliters = Math.Max(0, row.Milliliters + deltaMl);
		await _db.InsertOrReplaceAsync(row);
	}

	// ---- Food database ----
	public async Task<List<FoodItem>> GetFoodsAsync(string? query = null)
	{
		await InitAsync();
		var all = await _db!.Table<FoodItem>().ToListAsync();
		if (!string.IsNullOrWhiteSpace(query))
		{
			var q = query.Trim().ToLowerInvariant();
			all = all.Where(f => f.Name.ToLowerInvariant().Contains(q)).ToList();
		}
		return all.OrderByDescending(f => f.IsFavorite).ThenBy(f => f.Name).ToList();
	}

	public async Task AddFoodAsync(FoodItem f)
	{
		await InitAsync();
		await _db!.InsertAsync(f);
	}

	public async Task UpdateFoodAsync(FoodItem f)
	{
		await InitAsync();
		await _db!.UpdateAsync(f);
	}

	public async Task DeleteFoodAsync(FoodItem f)
	{
		await InitAsync();
		await _db!.DeleteAsync(f);
	}

	// ---- Meal templates ("sestavy": saved composite meals) ----
	public async Task<List<MealTemplate>> GetMealTemplatesAsync()
	{
		await InitAsync();
		return await _db!.Table<MealTemplate>().OrderBy(t => t.Name).ToListAsync();
	}

	public async Task<List<MealTemplateItem>> GetTemplateItemsAsync(int templateId)
	{
		await InitAsync();
		return await _db!.Table<MealTemplateItem>().Where(i => i.TemplateId == templateId).ToListAsync();
	}

	public async Task<int> SaveMealTemplateAsync(string name, IEnumerable<MealTemplateItem> items)
	{
		await InitAsync();
		var template = new MealTemplate { Name = name.Trim() };
		await _db!.InsertAsync(template);
		var list = items.ToList();
		foreach (var it in list)
			it.TemplateId = template.Id;
		if (list.Count > 0)
			await _db.InsertAllAsync(list);
		return template.Id;
	}

	public async Task DeleteMealTemplateAsync(MealTemplate t)
	{
		await InitAsync();
		var items = await GetTemplateItemsAsync(t.Id);
		foreach (var it in items)
			await _db!.DeleteAsync(it);
		await _db!.DeleteAsync(t);
	}

	// ---- Weight ----
	public async Task<List<WeightEntry>> GetWeightsAsync()
	{
		await InitAsync();
		return await _db!.Table<WeightEntry>().OrderBy(w => w.Date).ToListAsync();
	}

	public async Task AddWeightAsync(WeightEntry w)
	{
		await InitAsync();
		w.Date = w.Date.Date;
		await _db!.InsertAsync(w);
	}
}
