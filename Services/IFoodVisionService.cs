#nullable enable

using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace KalorieApp.Services;

/// <summary>
/// Recognizes foods from a JPEG photo using an AI vision model.
/// </summary>
public interface IFoodVisionService
{
    /// <summary>
    /// Sends the JPEG image to the vision model and returns the recognized foods.
    /// </summary>
    /// <param name="jpegBytes">Raw JPEG bytes of the food photo.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>
    /// The recognized foods, or an empty list if no API key is configured or on any
    /// error. This method never throws.
    /// </returns>
    Task<IReadOnlyList<RecognizedFood>> RecognizeAsync(byte[] jpegBytes, CancellationToken ct = default);

    /// <summary>
    /// Returns <c>true</c> if an API key is stored in secure storage.
    /// </summary>
    Task<bool> HasApiKeyAsync();
}
