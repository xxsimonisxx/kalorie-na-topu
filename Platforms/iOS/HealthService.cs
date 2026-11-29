#if IOS
using System;
using System.Threading.Tasks;
using Foundation;
using HealthKit;

namespace KalorieApp.Services;

/// <summary>
/// iOS implementation of <see cref="IHealthService"/> backed by Apple HealthKit.
/// Every HealthKit / Foundation type is confined to this file, which is compiled only for the
/// iOS target (the whole file is guarded by <c>#if IOS</c>), so the shared app keeps building
/// for Windows / Android / Mac Catalyst, where <see cref="NoopHealthService"/> is used instead.
///
/// The native HealthKit APIs are completion-handler based; each call is wrapped in a
/// <see cref="TaskCompletionSource{TResult}"/> to expose a clean async surface.
/// </summary>
public sealed class HealthService : IHealthService
{
    private readonly HKHealthStore _store = new();

    public bool IsSupported => HKHealthStore.IsHealthDataAvailable;

    public Task<bool> RequestAuthorizationAsync()
    {
        if (!IsSupported)
            return Task.FromResult(false);

        // Read: active energy, steps, body mass.  Share (write): dietary energy.
        var toRead = new NSSet(
            QuantityType(HKQuantityTypeIdentifier.ActiveEnergyBurned),
            QuantityType(HKQuantityTypeIdentifier.StepCount),
            QuantityType(HKQuantityTypeIdentifier.BodyMass));

        var toShare = new NSSet(
            QuantityType(HKQuantityTypeIdentifier.DietaryEnergyConsumed));

        var tcs = new TaskCompletionSource<bool>();
        _store.RequestAuthorizationToShare(toShare, toRead, (success, error) =>
            tcs.TrySetResult(success && error is null));
        return tcs.Task;
    }

    public Task<int> GetActiveEnergyAsync(DateTime day)
    {
        if (!IsSupported)
            return Task.FromResult(0);

        return SumAsync(QuantityType(HKQuantityTypeIdentifier.ActiveEnergyBurned), Kilocalorie, day);
    }

    public Task<int> GetStepsAsync(DateTime day)
    {
        if (!IsSupported)
            return Task.FromResult(0);

        return SumAsync(QuantityType(HKQuantityTypeIdentifier.StepCount), CountUnit, day);
    }

    public Task<double?> GetLatestWeightAsync()
    {
        if (!IsSupported)
            return Task.FromResult<double?>(null);

        var tcs = new TaskCompletionSource<double?>();
        var type = QuantityType(HKQuantityTypeIdentifier.BodyMass);

        // Most recent sample first.
        var newestFirst = new NSSortDescriptor(HKSample.SortIdentifierEndDate, false);

        var query = new HKSampleQuery(type, null, (nuint)1, new[] { newestFirst },
            (_, results, error) =>
            {
                if (error is not null || results is null || results.Length == 0 ||
                    results[0] is not HKQuantitySample sample)
                {
                    tcs.TrySetResult(null);
                    return;
                }

                tcs.TrySetResult(sample.Quantity.GetDoubleValue(Kilogram));
            });

        _store.ExecuteQuery(query);
        return tcs.Task;
    }

    public Task WriteDietaryEnergyAsync(DateTime day, double kcal)
    {
        if (!IsSupported)
            return Task.CompletedTask;

        var type = QuantityType(HKQuantityTypeIdentifier.DietaryEnergyConsumed);
        var quantity = HKQuantity.FromQuantity(Kilocalorie, kcal);
        var when = ToNSDate(day);
        var sample = HKQuantitySample.FromType(type, quantity, when, when);

        var tcs = new TaskCompletionSource<bool>();
        _store.SaveObject(sample, (success, error) => tcs.TrySetResult(success && error is null));
        return tcs.Task;
    }

    // ----- helpers -------------------------------------------------------

    /// <summary>Runs a cumulative-sum statistics query over a single day and returns the rounded total.</summary>
    private Task<int> SumAsync(HKQuantityType type, HKUnit unit, DateTime day)
    {
        var tcs = new TaskCompletionSource<int>();
        var (start, end) = DayBounds(day);
        var predicate = HKQuery.GetPredicateForSamples(start, end, HKQueryOptions.StrictStartDate);

        var query = new HKStatisticsQuery(type, predicate, HKStatisticsOptions.CumulativeSum,
            (_, result, error) =>
            {
                var sum = error is null ? result?.SumQuantity() : null;
                var value = sum?.GetDoubleValue(unit) ?? 0d;
                tcs.TrySetResult((int)Math.Round(value));
            });

        _store.ExecuteQuery(query);
        return tcs.Task;
    }

    private static HKQuantityType QuantityType(HKQuantityTypeIdentifier id) =>
        HKQuantityType.Create(id) ?? throw new InvalidOperationException($"Unsupported HealthKit type: {id}");

    // Units built from their canonical HealthKit strings (avoids ambiguity across SDK versions).
    private static HKUnit Kilocalorie => HKUnit.FromString("kcal");
    private static HKUnit Kilogram => HKUnit.FromString("kg");
    private static HKUnit CountUnit => HKUnit.FromString("count");

    /// <summary>The local calendar day as the half-open NSDate range [00:00, +1 day).</summary>
    private static (NSDate Start, NSDate End) DayBounds(DateTime day)
    {
        var start = day.Date; // midnight of that calendar day
        return (ToNSDate(start), ToNSDate(start.AddDays(1)));
    }

    /// <summary>
    /// Converts a managed <see cref="DateTime"/> to an <see cref="NSDate"/>.
    /// NSDate's explicit cast requires a UTC kind, so an unspecified kind is treated as local first.
    /// </summary>
    private static NSDate ToNSDate(DateTime dt)
    {
        if (dt.Kind == DateTimeKind.Unspecified)
            dt = DateTime.SpecifyKind(dt, DateTimeKind.Local);
        return (NSDate)dt.ToUniversalTime();
    }
}
#endif
