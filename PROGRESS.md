# Kalorie — stav vývoje

Osobní iOS kalorie tracker v .NET MAUI (C#). Staví se na Windows (VS 2026 + .NET 9),
na iPhone se dostane přes GitHub Actions (nepodepsaný `.ipa`) + AltStore/SideStore (free Apple ID).

Ověřování: každá změna se kompiluje na Windows targetu
(`dotnet build -f net9.0-windows10.0.19041.0`). iOS-specifické části (HealthKit) jsou za `#if IOS`.

## ✅ Hotovo
- **Kostra + navigace:** 4 taby (Přehled / Pokrok / Jídla / Víc), tmavé téma.
- **Data:** SQLite (sqlite-net-pcl) — profil, potraviny, deník, váha, voda. Seed 6 českých potravin.
- **Výpočty:** Mifflin-St Jeor → BMR → TDEE → cíl kcal + makra (bílkoviny 2 g/kg, tuky 25 %).
- **Dashboard:** kruh kalorií, snědeno/aktivita, rychlé akce, makra s pruhy, jídelníček po chodech.
- **Přidání jídla (AddFoodPage):** hledání v lokální DB + **Open Food Facts** (název i čárový kód),
  normalizace jednotek (kJ→kcal, na 100 g), **potvrzení přepočtených hodnot před uložením**,
  chybějící hodnoty se nedoplní jako „ověřená nula" (vyžádá se ruční zadání), cache do lokální DB.
- **Deník:** klepnutí na položku → **upravit gramáž / smazat** (snapshot hodnot zůstává, minulost se nepřepisuje).
- **Pitný režim:** karta na dashboardu, +2,5/+5 dl, cíl vody v nastavení.
- **Pokrok:** karta váhy, záznam váhy, historie.
- **Nastavení:** parametry → přepočet cíle; cíl vody; **AI klíč** (SecureStorage/Keychain); **Připojit Apple Health**.
- **AI foto (📷):** vyfotit → Anthropic vision → rozpoznané položky potvrdit a přidat. (Nutný AI klíč.)
- **HealthKit (iOS):** služba připravená (aktivní kcal, kroky, váha, zápis energie) za `#if IOS`; mimo iOS no-op.
  Aktivní kalorie se na iOS načtou do „Aktivita" na dashboardu (zobrazeno zvlášť, nepřičítá se k cíli).
- **Týdenní pruh dní** na dashboardu (Po–Ne), klepnutím se přepne den.
- **Onboarding** při prvním spuštění (profil → cíl), pak se už neukáže.
- **Zopakovat jídlo** (⟳ u každého chodu): zkopíruje jídlo z předchozího dne jako nové záznamy (dle Atry).
- **Oblíbené + rychlé přidání** ve stránce Jídla (klepnutím na potravinu: do deníku / oblíbené / smazat).
- **Grafy** na Pokroku: čára váhy (s cílem) + sloupce příjmu energie za 7 dní (vs cíl).
- **CI:** `.github/workflows/ios-build.yml` — nepodepsaný `.ipa` na macOS runneru. Návod `BUILD-iOS.md`.

## ⏳ Další na řadě (nápady)
- Živá čtečka čárových kódů (kamera, ZXing) — až na zařízení (zatím ruční zadání EAN).
- Per-jídlo ＋ na dashboardu pro přidání libovolné potraviny do konkrétního chodu.
- „Poslední použité" potraviny (podle času použití) vedle oblíbených.
- Export / záloha deníku (Atra: historie musí jít zálohovat).
- Výběr dne i při přidávání jídla (teď se přidává do dneška).
- Hlasový zápis.

## ⚠️ Neověřeno (nelze bez zařízení/Macu)
- iOS build a běh na iPhonu; HealthKit přes free Apple ID (možná nutný $99/rok účet).
- Nepodepsaný `.ipa` z CI (MSBuild přepínače ověřit prvním během) — viz `BUILD-iOS.md`.
- AI foto proti živému API (nutný klíč + fotka).
