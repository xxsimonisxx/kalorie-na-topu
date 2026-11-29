# AI Food Vision – setup notes

`KalorieApp.Services.FoodVisionService` recognizes foods from a JPEG photo by calling the
Anthropic Claude vision API **directly from the device**. No backend server is required.

## 1. One-time: store the API key

The service reads the key from secure storage under the name `ai_api_key`. Set it once —
ideally from a text field on a Settings page:

```csharp
await SecureStorage.Default.SetAsync("ai_api_key", "sk-ant-...");
```

To clear it:

```csharp
SecureStorage.Default.Remove("ai_api_key");
```

`SecureStorage` keeps the value in the platform secret store — the **iOS Keychain** on
iPhone (Keystore on Android, DPAPI on Windows, Keychain on Mac Catalyst). Because the key
never leaves the device's secure store and the app talks to Anthropic directly,
**a personal app needs no backend** to keep the key safe.

> Create a key at <https://console.anthropic.com> → *API Keys*.

## 2. Dependency injection

Register the service in `MauiProgram.cs`, inside `CreateMauiApp()` on `builder.Services`:

```csharp
builder.Services.AddSingleton<IFoodVisionService, FoodVisionService>();
```

Then inject `IFoodVisionService` into a page/viewmodel and call it:

```csharp
IReadOnlyList<RecognizedFood> foods = await _vision.RecognizeAsync(jpegBytes);
```

`RecognizeAsync` **never throws**: on a missing key, a network error, or an unparseable
response it returns an empty list. Call `HasApiKeyAsync()` to decide whether to show a
"set your API key" hint in the UI.

## 3. API details used

| | |
|---|---|
| Endpoint | `POST https://api.anthropic.com/v1/messages` |
| Model | `claude-sonnet-5-5` — `FoodVisionService.Model`; change this `const` to switch models |
| Version header | `anthropic-version: 2023-06-01` |
| Auth header | `x-api-key: <your key>` |
| Content type | `application/json` |
| Body | one `user` message = an `image` block (base64 JPEG) **then** a Czech `text` prompt |
| `max_tokens` | 1024 |

The model is asked to return **only** a JSON array of
`{name, grams, kcal, protein, carbs, fat, confidence}` (numbers, for the shown portion).
The service strips any markdown fences / surrounding prose, takes the substring from the
first `[` to the last `]`, and deserializes it into `RecognizedFood` records
(case-insensitive, tolerant of numbers sent as strings).

## 4. Cost caveat

Claude Sonnet 5.5 is billed about **$2 / 1M input tokens** and **$10 / 1M output tokens**.
A single food photo is roughly ~1–2k input tokens (image + prompt) plus a few hundred
output tokens, i.e. on the order of **a few haléře (hellers) per photo** — negligible for
personal use, but it is a paid API, so each recognition costs real money. Swapping
`FoodVisionService.Model` to `claude-haiku-5-5` is cheaper; `claude-opus-5-5` is more
accurate and more expensive.

## 5. No NuGet packages

The service uses only **built-in** pieces that ship with .NET 9 / MAUI:

- `System.Net.Http` — a single static `HttpClient`
- `System.Text.Json` — request/response (de)serialization
- `Microsoft.Maui.Storage.SecureStorage` — the API key

It therefore compiles for every target the project declares:
`net9.0-ios`, `net9.0-android`, `net9.0-maccatalyst`, `net9.0-windows10.0.19041.0`.
