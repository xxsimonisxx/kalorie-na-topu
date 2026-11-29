#nullable enable

using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Maui.Storage;

namespace KalorieApp.Services;

/// <summary>
/// Food-photo recognition backed by the Anthropic Claude vision API.
/// </summary>
/// <remarks>
/// The API key is read from <see cref="SecureStorage"/> (iOS Keychain), so a personal
/// app needs no backend. Every failure mode (missing key, network error, bad response)
/// yields an empty list instead of an exception. See <c>NOTES.md</c> for setup and the
/// one-time key registration.
/// </remarks>
public sealed class FoodVisionService : IFoodVisionService
{
    /// <summary>
    /// Claude model used for recognition. Change this constant to switch models
    /// (e.g. <c>"claude-opus-5-5"</c> for higher accuracy, <c>"claude-haiku-5-5"</c>
    /// for lower cost). All current Claude models accept image input.
    /// </summary>
    public const string Model = "claude-sonnet-5-5";

    private const string ApiUrl = "https://api.anthropic.com/v1/messages";
    private const string AnthropicVersion = "2023-06-01";
    private const string ApiKeyName = "ai_api_key";
    private const int MaxTokens = 1024;

    /// <summary>
    /// Czech prompt: identify each food in the photo and return ONLY a JSON array of
    /// <c>{name, grams, kcal, protein, carbs, fat, confidence}</c> for the shown portion.
    /// </summary>
    private const string Prompt =
        "Jsi odborník na výživu a na analýzu jídla z fotografií. Prohlédni si přiloženou " +
        "fotografii a identifikuj každé jídlo nebo potravinu, kterou na ní vidíš.\n\n" +
        "Pro každou položku urči:\n" +
        "- \"name\": název jídla v češtině,\n" +
        "- \"grams\": odhadovaná hmotnost zobrazené porce v gramech,\n" +
        "- \"kcal\": energetická hodnota zobrazené porce v kaloriích,\n" +
        "- \"protein\": bílkoviny v gramech pro zobrazenou porci,\n" +
        "- \"carbs\": sacharidy v gramech pro zobrazenou porci,\n" +
        "- \"fat\": tuky v gramech pro zobrazenou porci,\n" +
        "- \"confidence\": tvoje jistota určení jako číslo od 0 do 1.\n\n" +
        "Odpověz POUZE validním JSON polem (JSON array) objektů, bez jakéhokoliv dalšího " +
        "textu, vysvětlení nebo markdown formátování. Všechny číselné hodnoty musí být " +
        "čísla, nikoli řetězce. Pokud na fotografii není žádné jídlo, vrať prázdné pole [].\n\n" +
        "Formát: [{\"name\":\"...\",\"grams\":0,\"kcal\":0,\"protein\":0,\"carbs\":0,\"fat\":0,\"confidence\":0}]";

    // A single shared HttpClient, as recommended for the .NET HttpClient lifecycle.
    private static readonly HttpClient Http = new()
    {
        Timeout = TimeSpan.FromSeconds(100),
    };

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        NumberHandling = JsonNumberHandling.AllowReadingFromString,
        ReadCommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true,
    };

    /// <inheritdoc />
    public async Task<bool> HasApiKeyAsync()
    {
        try
        {
            string? key = await GetApiKeyAsync().ConfigureAwait(false);
            return !string.IsNullOrWhiteSpace(key);
        }
        catch
        {
            return false;
        }
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<RecognizedFood>> RecognizeAsync(byte[] jpegBytes, CancellationToken ct = default)
    {
        try
        {
            if (jpegBytes is null || jpegBytes.Length == 0)
                return Array.Empty<RecognizedFood>();

            string? apiKey = await GetApiKeyAsync().ConfigureAwait(false);
            if (string.IsNullOrWhiteSpace(apiKey))
                return Array.Empty<RecognizedFood>();

            string requestJson = BuildRequestJson(jpegBytes);

            using var request = new HttpRequestMessage(HttpMethod.Post, ApiUrl)
            {
                Content = new StringContent(requestJson, Encoding.UTF8, "application/json"),
            };
            request.Headers.Add("x-api-key", apiKey);
            request.Headers.Add("anthropic-version", AnthropicVersion);

            using var response = await Http.SendAsync(request, ct).ConfigureAwait(false);
            string responseJson = await response.Content.ReadAsStringAsync(ct).ConfigureAwait(false);

            if (!response.IsSuccessStatusCode)
                return Array.Empty<RecognizedFood>();

            return ParseRecognizedFoods(responseJson);
        }
        catch
        {
            // Robustness contract: never throw out of RecognizeAsync.
            return Array.Empty<RecognizedFood>();
        }
    }

    private static Task<string?> GetApiKeyAsync() => SecureStorage.Default.GetAsync(ApiKeyName);

    /// <summary>
    /// Builds the Anthropic Messages API request body: one user message whose content
    /// is an <c>image</c> block (base64 JPEG) followed by the Czech <c>text</c> prompt.
    /// </summary>
    private static string BuildRequestJson(byte[] jpegBytes)
    {
        string base64 = Convert.ToBase64String(jpegBytes);

        var payload = new
        {
            model = Model,
            max_tokens = MaxTokens,
            messages = new[]
            {
                new
                {
                    role = "user",
                    content = new object[]
                    {
                        new
                        {
                            type = "image",
                            source = new
                            {
                                type = "base64",
                                media_type = "image/jpeg",
                                data = base64,
                            },
                        },
                        new
                        {
                            type = "text",
                            text = Prompt,
                        },
                    },
                },
            },
        };

        return JsonSerializer.Serialize(payload);
    }

    private static IReadOnlyList<RecognizedFood> ParseRecognizedFoods(string responseJson)
    {
        try
        {
            string text = ExtractResponseText(responseJson);
            string arrayJson = ExtractJsonArray(text);

            List<RecognizedFood>? foods = JsonSerializer.Deserialize<List<RecognizedFood>>(arrayJson, JsonOptions);
            if (foods is null)
                return Array.Empty<RecognizedFood>();

            return foods;
        }
        catch
        {
            return Array.Empty<RecognizedFood>();
        }
    }

    /// <summary>
    /// Concatenates the text of every <c>text</c> content block in an Anthropic Messages
    /// API response of the form <c>{ "content": [ { "type": "text", "text": "..." } ] }</c>.
    /// Returns an empty string if the shape is unexpected (e.g. an error payload).
    /// </summary>
    private static string ExtractResponseText(string responseJson)
    {
        using var doc = JsonDocument.Parse(responseJson);

        if (!doc.RootElement.TryGetProperty("content", out JsonElement content)
            || content.ValueKind != JsonValueKind.Array)
        {
            return string.Empty;
        }

        var sb = new StringBuilder();
        foreach (JsonElement block in content.EnumerateArray())
        {
            if (block.ValueKind != JsonValueKind.Object)
                continue;

            if (block.TryGetProperty("type", out JsonElement type)
                && type.ValueKind == JsonValueKind.String
                && type.GetString() == "text"
                && block.TryGetProperty("text", out JsonElement textEl)
                && textEl.ValueKind == JsonValueKind.String)
            {
                sb.Append(textEl.GetString());
            }
        }

        return sb.ToString();
    }

    /// <summary>
    /// Extracts the JSON array substring from model text that may be wrapped in prose or
    /// markdown code fences, by taking everything from the first '[' to the last ']'.
    /// Returns "[]" when no array can be found.
    /// </summary>
    private static string ExtractJsonArray(string text)
    {
        if (string.IsNullOrWhiteSpace(text))
            return "[]";

        int start = text.IndexOf('[');
        int end = text.LastIndexOf(']');
        if (start >= 0 && end > start)
            return text.Substring(start, end - start + 1);

        return "[]";
    }
}
