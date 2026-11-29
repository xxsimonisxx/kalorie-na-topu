# HealthKit integration — setup notes

This adds an Apple HealthKit integration behind an `IHealthService` abstraction:

- `Services/IHealthService.cs` — shared interface (plain .NET, no platform types).
- `Services/NoopHealthService.cs` — default no-op used on Windows / Android / Mac Catalyst.
- `Platforms/iOS/HealthService.cs` — the real HealthKit implementation. The **entire file** is
  wrapped in `#if IOS ... #endif`, so none of the HealthKit/Foundation types leak into the
  `net9.0-windows…` / Android / Mac Catalyst builds.

Uses only the iOS SDK (`HealthKit`, `Foundation`) — no NuGet packages.

---

## 1. Info.plist keys (Platforms/iOS/Info.plist)

Add these two keys inside the top-level `<dict>`. iOS shows these strings on the Health
permission sheet. **Both are mandatory** — a HealthKit app with a missing usage description is
rejected by App Store review and will crash at runtime the moment it touches the store.

```xml
<key>NSHealthShareUsageDescription</key>
<string>KalorieApp čte z aplikace Zdraví vaši aktivní spálenou energii, počet kroků a hmotnost, aby mohl zobrazit vaši denní energetickou bilanci.</string>
<key>NSHealthUpdateUsageDescription</key>
<string>KalorieApp ukládá do aplikace Zdraví kalorie, které si zapíšete, jako přijatou energii.</string>
```

- `NSHealthShareUsageDescription` → justifies **reading** (active energy, steps, body mass).
- `NSHealthUpdateUsageDescription` → justifies **writing** (dietary energy).

---

## 2. Entitlements.plist (Platforms/iOS/Entitlements.plist)

Add the HealthKit entitlement:

```xml
<key>com.apple.developer.healthkit</key>
<true/>
<key>com.apple.developer.healthkit.access</key>
<array/>
```

- `com.apple.developer.healthkit` must be `true`.
- `com.apple.developer.healthkit.access` is only for **clinical record** types; leave the array
  empty for this app (it is optional and can be omitted entirely).

Make sure the iOS build actually signs with that entitlements file. In the `.csproj`:

```xml
<PropertyGroup Condition="$(TargetFramework.Contains('-ios'))">
  <CodesignEntitlements>Platforms/iOS/Entitlements.plist</CodesignEntitlements>
</PropertyGroup>
```

You also have to enable the **HealthKit** capability on the App ID / provisioning profile in the
Apple Developer portal, otherwise codesigning with this entitlement fails.

---

## 3. DI registration (MauiProgram.cs)

Add the namespace import near the top of the file:

```csharp
using KalorieApp.Services;
```

…and register the service inside `CreateMauiApp()`, before `builder.Build()`:

```csharp
#if IOS
builder.Services.AddSingleton<IHealthService, HealthService>();
#else
builder.Services.AddSingleton<IHealthService, NoopHealthService>();
#endif
```

Then inject `IHealthService` into your pages / view-models. Call `RequestAuthorizationAsync()`
once (e.g. on first use) before reading, and gate any Health UI on `IsSupported`.

---

## 4. Honest note on free-Apple-ID sideloading

This code builds correctly and the HealthKit calls are right, but **whether HealthKit actually
works when the app is sideloaded with a *free* Apple ID (AltStore / SideStore) is unverified and,
in practice, unreliable.** HealthKit is a *restricted entitlement*, and free (7-day) provisioning
profiles generally do **not** carry `com.apple.developer.healthkit`. The entitlement may be
stripped at install time, so the authorization prompt may never appear or every read returns
empty. Treat full HealthKit support as something that realistically requires the paid **Apple
Developer Program** membership ($99/year) with a provisioning profile that includes the HealthKit
capability. The app degrades gracefully regardless: on any platform or device where the store is
unavailable, `IsSupported` is `false` and the no-op service is used, so nothing crashes — you just
get zeros / no data.
