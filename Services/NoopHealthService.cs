using System;
using System.Threading.Tasks;

namespace KalorieApp.Services;

/// <summary>
/// No-op health service used on platforms without a supported health store
/// (Windows, Android, Mac Catalyst). It lets the app compile and run everywhere:
/// every read returns an empty value and every write is silently ignored.
/// </summary>
public sealed class NoopHealthService : IHealthService
{
    public bool IsSupported => false;

    public Task<bool> RequestAuthorizationAsync() => Task.FromResult(false);

    public Task<int> GetActiveEnergyAsync(DateTime day) => Task.FromResult(0);

    public Task<int> GetStepsAsync(DateTime day) => Task.FromResult(0);

    public Task<double?> GetLatestWeightAsync() => Task.FromResult<double?>(null);

    public Task WriteDietaryEnergyAsync(DateTime day, double kcal) => Task.CompletedTask;
}
