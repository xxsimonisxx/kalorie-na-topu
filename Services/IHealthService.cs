using System;
using System.Threading.Tasks;

namespace KalorieApp.Services;

/// <summary>
/// Abstraction over the platform health store (Apple HealthKit on iOS).
/// Implemented by <c>HealthService</c> on iOS and <see cref="NoopHealthService"/> everywhere else,
/// so the rest of the app can depend on this interface without any platform #ifdefs.
/// </summary>
public interface IHealthService
{
    /// <summary>True when a health store is actually available on the current platform/device.</summary>
    bool IsSupported { get; }

    /// <summary>
    /// Prompts the user for the required read/share permissions.
    /// Returns false when health data is unavailable or the request failed.
    /// Note: by Apple's privacy design a true result means the prompt completed, not that read access was granted.
    /// </summary>
    Task<bool> RequestAuthorizationAsync();

    /// <summary>Total active energy burned (kcal) for the given calendar day.</summary>
    Task<int> GetActiveEnergyAsync(DateTime day);

    /// <summary>Total step count for the given calendar day.</summary>
    Task<int> GetStepsAsync(DateTime day);

    /// <summary>Most recent body-mass sample in kilograms, or null if none recorded.</summary>
    Task<double?> GetLatestWeightAsync();

    /// <summary>Writes a dietary-energy (kcal) sample dated at the given day.</summary>
    Task WriteDietaryEnergyAsync(DateTime day, double kcal);
}
