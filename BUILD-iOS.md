# KalorieApp — sestavení a instalace na iPhone bez Macu

Tento návod popisuje, jak dostat appku **KalorieApp** (.NET MAUI 9) na vlastní
iPhone, **i když nemáš žádný Mac** a používáš jen **bezplatné Apple ID**.

Postup v kostce:

1. GitHub Actions na **cloudovém Macu zdarma** zkompiluje **nepodepsaný** `.ipa`.
2. Ten `.ipa` si stáhneš do Windows.
3. **AltStore** nebo **SideStore** ho při instalaci **podepíše tvým Apple ID**
   přímo na telefonu.

---

## Proč není potřeba Mac

iOS appky jde zkompilovat jen pomocí nástrojů od Applu, které běží výhradně na
macOS. My si ale „půjčíme" **macOS runner v GitHub Actions** (na veřejných
repozitářích zdarma, bez limitu minut). Build poběží v cloudu a nám stačí
Windows a iPhone.

Výsledný `.ipa` je **záměrně nepodepsaný**. Podpis (resign) proběhne až na
telefonu — zařídí ho AltStore/SideStore pomocí certifikátu, který si samy
vytvoří z tvého bezplatného Apple ID. Proto k ničemu nepotřebuješ placený
účet Apple Developer (99 USD/rok) — s jednou výjimkou, viz sekce o HealthKitu.

---

## Co budeš potřebovat (předpoklady)

- **GitHub repozitář** s projektem (složka `KalorieApp/` v kořeni, uvnitř
  `KalorieApp.csproj`) a s workflow souborem `.github/workflows/ios-build.yml`
  (ten je součástí tohoto balíčku).
- **Windows PC** (kvůli AltServeru), **USB kabel** k iPhonu a **stejná Wi-Fi**
  pro PC i telefon.
- **Bezplatné Apple ID** (klidně si na to založ nové, vyhrazené jen pro
  sideloading — kdyby ho náhodou Apple omezil, nepřijdeš o hlavní účet).
- iPhone s **iOS 16 nebo novějším** (kvůli Developer Mode).

---

## Krok 1 — Spustit build a stáhnout `.ipa`

1. Nahraj (push) projekt do `main` větve na GitHubu. Workflow se spustí
   automaticky při každém pushi do `main`.
   - Alternativně ho spustíš ručně: záložka **Actions → Build unsigned iOS IPA
     → Run workflow**.
2. Počkej, až build doběhne (zelená fajfka). Trvá to řádově **10–20 minut**.
3. Otevři dokončený běh a dole v sekci **Artifacts** stáhni
   **`KalorieApp-unsigned-ipa`**. Je to `.zip`.
4. Rozbal ho — uvnitř je **`KalorieApp-unsigned.ipa`**. Ten přenes do Windows,
   odkud ho budeš instalovat.

> Pozn.: `.ipa` **nejde** nainstalovat pouhým přetažením nebo přes iTunes.
> Musí projít přes AltStore/SideStore, protože je nepodepsaný.

---

## Krok 2A — AltStore (přes AltServer na Windows)

AltStore je nejrozšířenější cesta. Na PC běží pomocný program **AltServer**,
který appku nainstaluje a pak ji drží „živou".

### Instalace AltServeru na Windows

1. Nainstaluj **iTunes** a **iCloud** — **stažené přímo z webu Apple**, NE verze
   z Microsoft Store. (AltServer potřebuje jejich ovladače „Apple Mobile Device
   Support" ke komunikaci s iPhonem.)
2. Stáhni **AltServer** z [altstore.io](https://altstore.io) a spusť ho
   (objeví se ikonka v systémové liště vedle hodin).
3. Připoj iPhone kabelem, odemkni ho a v dialogu dej **Trust / Důvěřovat**.
   V iTunes zapni **Wi-Fi synchronizaci** (umožní pozdější bezdrátový refresh).

### Instalace appky AltStore na iPhone

1. Klikni na ikonu **AltServeru** v liště → **Install AltStore** → vyber svůj
   iPhone → přihlas se **bezplatným Apple ID**.
2. Na iPhonu jdi do **Nastavení → Obecné → Správa VPN a zařízení**
   (*VPN & Device Management*) a **důvěřuj** svému vývojářskému profilu.
3. Zapni **Developer Mode**: **Nastavení → Soukromí a zabezpečení →
   Režim pro vývojáře** → zapnout → restart telefonu. (Položka se objeví až po
   první instalaci přes AltStore.)

### Instalace samotné KalorieApp

1. Přenes `KalorieApp-unsigned.ipa` do telefonu (např. přes aplikaci **Soubory**,
   iCloud Drive, nebo z PC pomocí AltServeru).
2. Otevři `.ipa` v appce **Soubory** → tlačítko **Sdílet** → vyber **AltStore**.
   (Nebo v AltStore na záložce **My Apps** klepni na **+** a `.ipa` vyber.)
3. AltStore appku **podepíše a nainstaluje**. Hotovo — ikona se objeví na ploše.

---

## Krok 2B — SideStore (alternativa bez stále běžícího PC)

**SideStore** je fork AltStore. Výhoda: po **jednorázovém** nastavení z počítače
(vytvoří se tzv. *pairing file* a nainstaluje se appka SideStore) umí appky
**obnovovat přímo v telefonu** přes lokální VPN — **nepotřebuješ pak mít stále
zapnuté PC** na stejné síti.

Hrubý postup (detaily a aktuální instalátor viz [sidestore.io](https://sidestore.io)):

1. Jednorázově z PC: vytvoř *pairing file* a nainstaluj **SideStore** na iPhone.
2. V SideStore se přihlas **bezplatným Apple ID**.
3. Nainstaluj `.ipa` stejně jako v AltStore (přes tlačítko **+** / **Sdílet →
   SideStore**).
4. Obnovu (refresh) pak zvládne telefon sám přes zabudovanou VPN.

Omezení bezplatného Apple ID (7 dní, 3 appky) platí u SideStore **úplně stejně**
jako u AltStore — jsou to limity Applu, ne těch nástrojů.

> Kterou zvolit? **AltStore**, když ti nevadí občas zapnout PC na stejné Wi-Fi.
> **SideStore**, když chceš appky obnovovat bez počítače. Potřebuješ jen jednu
> z nich, ne obě.

---

## Omezení bezplatného Apple ID

Tohle jsou **pravidla Applu** pro free účty, nedají se obejít nastavením:

- **Platnost 7 dní.** Podpis vyprší po týdnu a appka pak přestane jít spustit.
  Musíš ji včas **obnovit (refresh)**:
  - **AltStore:** nech běžet AltServer na PC a měj iPhone na **stejné Wi-Fi**
    (nebo připojený kabelem) — obnova proběhne na pozadí. Ručně: v appce
    **My Apps → Refresh All**.
  - **SideStore:** obnova běží na pozadí přímo v telefonu.
  - Tip: appku si otevři alespoň jednou za 7 dní, ať má nástroj šanci ji obnovit.
- **Maximálně 3 sideloadnuté appky** najednou na zařízení. Samotný
  AltStore/SideStore se do toho limitu **počítá**, takže reálně zbývají ~2 sloty.
  AltStore umí appku **deaktivovat** (uschová data a uvolní slot) a později zase
  aktivovat.
- Chceš pryč od těchto limitů? **Apple Developer Program za 99 USD/rok** —
  podpis pak platí **celý rok** a limit 3 appek padá.

---

## ⚠️ Důležité upozornění: HealthKit

KalorieApp pravděpodobně používá **HealthKit** (čtení/zápis do aplikace Zdraví).
HealthKit vyžaduje speciální *entitlement* (oprávnění).

**Zda HealthKit funguje přes bezplatné Apple ID + sideloading, je NEOVĚŘENÉ.**
Bezplatný „Personal Team" podpis historicky tato speciální oprávnění (jako
HealthKit) **neuděluje** — bývají vázaná na placený účet Apple Developer
(99 USD/rok). Při resignu přes AltStore/SideStore tak může nastat jedno z:

- appka se nainstaluje, ale **HealthKit zůstane „tichý"** (dotazy na data selžou),
- instalace/spuštění **selže** kvůli nepodporovanému entitlementu.

**Co s tím:**

1. **Nejdřív to vyzkoušej** — nainstaluj, spusť appku a zkontroluj, jestli se
   objeví žádost o přístup ke Zdraví a jestli data reálně tečou.
2. Pokud HealthKit nefunguje, počítej s tím, že budeš nejspíš potřebovat
   **placený účet Apple Developer (99 USD/rok)**.
3. **Doporučení do appky:** udělej ji odolnou — když HealthKit není dostupný,
   ať jde kalorie zadávat **ručně** a appka nespadne. Ušetří ti to zklamání,
   dokud si HealthKit neověříš.

---

## Řešení problémů (troubleshooting)

- **„Could not find profile" / instalace selže na limitu:** máš plné 3 sloty,
  nebo vypršel 7denní certifikát. Deaktivuj/odinstaluj jinou sideloadnutou
  appku a zkus to znovu.
- **Appka po pár dnech nejde spustit:** vypršel podpis. Obnov ji — AltStore
  (s běžícím AltServerem na stejné Wi-Fi), nebo otevři SideStore.
- **AltServer „nevidí" iPhone:** zkontroluj kabel a *Trust*, stejnou Wi-Fi,
  nainstalovaný **iTunes + iCloud z webu Apple** (ne z Microsoft Store),
  zapnutou Wi-Fi synchronizaci a firewall na Windows.
- **Chybí přepínač „Developer Mode":** objeví se až **po první** instalaci přes
  AltStore/SideStore; pak restartuj telefon (iOS 16+).
- **Přihlášení Apple ID selhává / dvoufázové ověření:** máš-li zapnuté 2FA,
  vytvoř si **app-specific password** na [account.apple.com](https://account.apple.com)
  a použij ho místo běžného hesla.
- **V Actions není žádný artefakt:** otevři běh workflow a ověř, že skončil
  zeleně. Když build spadl, mrkni do logu kroku *Publish unsigned .app* nebo
  *Package Payload* (nejčastěji chybí/špatná cesta `CSPROJ`, nebo starý Xcode —
  to řeší krok *Select latest stable Xcode*).
- **`.ipa` „není platná aplikace":** musí mít strukturu `Payload/<App>.app` —
  o to se stará workflow automaticky; neinstaluj `.zip`, ale `.ipa`.
- **Po aktualizaci iOS** může být potřeba znovu *důvěřovat* profilu a případně
  znovu zapnout Developer Mode.

---

### Shrnutí

| Krok | Kde | Co |
|------|-----|----|
| 1 | GitHub Actions | push do `main` → stáhni `KalorieApp-unsigned.ipa` z Artifacts |
| 2 | Windows + iPhone | AltStore/SideStore podepíše a nainstaluje `.ipa` |
| 3 | iPhone | každých max 7 dní obnovit; max 3 appky; HealthKit předem otestovat |
