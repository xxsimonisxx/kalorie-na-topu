#nullable enable

namespace KalorieApp.Services;

/// <summary>
/// Lightweight result of AI food-photo recognition: a single food detected in a
/// photo together with the estimated macros for the <b>shown portion</b>.
/// </summary>
/// <remarks>
/// This is intentionally separate from <c>KalorieApp.Models.FoodItem</c>, which stores
/// macros per 100 g. Here the numbers are for the portion visible in the photo, so you
/// can log it directly or convert it to a <c>FoodItem</c> (per-100 g) if you divide by
/// <see cref="Grams"/>. Defaults are chosen so a missing field deserializes to a safe,
/// non-null value rather than throwing.
/// </remarks>
public record RecognizedFood
{
    /// <summary>Name of the recognized food (in Czech).</summary>
    public string Name { get; init; } = string.Empty;

    /// <summary>Estimated weight of the shown portion, in grams.</summary>
    public double Grams { get; init; }

    /// <summary>Energy of the shown portion, in kcal.</summary>
    public double Kcal { get; init; }

    /// <summary>Protein in the shown portion, in grams.</summary>
    public double Protein { get; init; }

    /// <summary>Carbohydrates in the shown portion, in grams.</summary>
    public double Carbs { get; init; }

    /// <summary>Fat in the shown portion, in grams.</summary>
    public double Fat { get; init; }

    /// <summary>Model confidence for this item, from 0 (unsure) to 1 (certain).</summary>
    public double Confidence { get; init; }
}
