# Programovací tréner

Desktopová aplikácia na automatické overovanie riešení programovacích úloh z jazyka C#.
Zodpovedá architektúre z prezentácie: **Modul UI → Modul úloh → Modul spúšťania → Modul overovania**,
nad databázou **PostgreSQL + EF Core**.

## Štruktúra riešenia (kroskplatformová architektúra)

Projekt je rozdelený na zdieľanú logiku a dve UI vrstvy, aby bežal na Windows aj Linux/macOS:

| Projekt | Obsah | Platforma |
|---|---|---|
| **ProgramovaciTrener.Core** | Models, Data (EF Core), Services (kompilácia/porovnanie/hodnotenie), ViewModels | multiplatformné (.NET 8) |
| **ProgramovaciTrener.Wpf** | `App.xaml`, `MainWindow.xaml`, WPF converters | len Windows |
| **ProgramovaciTrener.Avalonia** | `App.axaml`, `MainWindow.axaml`, Avalonia converters | Windows / Linux / macOS |

Oba UI projekty referencujú `ProgramovaciTrener.Core` a zobrazujú tú istú `MainViewModel` —
logika overovania kódu je napísaná raz a nemusí sa udržiavať v dvoch kópiách.

## UI (Avalonia)

Avalonia rozhranie je navrhnuté podľa moderného dark-theme mockupu:

- **Sidebar** — logo CodeTrainer, navigácia (Zadania / Moje riešenia / Výsledky / Nastavenia), profil
- **Topbar** — breadcrumb aktuálnej úlohy + stav systému
- **Ľavý stĺpec** — panel zadania (tag ťažkosti/témy, popis, príklad vstupu/výstupu) + mriežka výsledkov testov so skóre a progress barom
- **Pravý stĺpec** — editor kódu (Program.cs) s tlačidlom „Overiť riešenie“
- Filtre jazyka / témy / náročnosti a tlačidlo „Nová úloha“

Všetky farby a layout vychádzajú z HTML mockupu (`untitled.html`).


## Požiadavky

- .NET 8 SDK (Windows, Linux alebo macOS)
- Visual Studio 2022 (voliteľné, pre WPF projekt workload ".NET desktop development")
- Nainštalovaný a spustený PostgreSQL server (lokálne alebo v Docker kontajneri)

## Nastavenie databázy

1. Vytvorte prázdnu databázu, napr. `programovaci_trener`:
   ```sql
   CREATE DATABASE programovaci_trener;
   ```
2. Upravte connection string v `ProgramovaciTrener.Core/Data/AppDbContext.cs` (trieda `AppConfig`)
   podľa vášho servera:
   ```csharp
   public const string ConnectionString =
       "Host=localhost;Port=5432;Database=programovaci_trener;Username=postgres;Password=postgres";
   ```

Aplikácia pri prvom spustení sama vytvorí tabuľky (`Database.EnsureCreated`) a naplní ich
tromi ukážkovými úlohami (`DbSeeder`), takže nie je potrebné spúšťať EF Core migrácie ručne.
Ak by ste chceli mať plnohodnotné migrácie (odporúčané pre samotnú prácu, keďže EF Core je
súčasťou zadania), v Package Manager Console spustite:

```
Add-Migration InitialCreate
Update-Database
```

a v `AppDbContext.OnConfiguring` môžete `EnsureCreated` nahradiť za `Database.Migrate()`.

## Spustenie

### Windows (WPF verzia)

1. Otvorte `ProgramovaciTrener.sln` vo Visual Studiu 2022.
2. Obnovte NuGet balíčky (Visual Studio to spraví automaticky pri builde).
3. Nastavte `ProgramovaciTrener.Wpf` ako Startup Project a stlačte F5.

### Windows / Linux / macOS (Avalonia verzia)

Vo Visual Studiu stačí nastaviť `ProgramovaciTrener.Avalonia` ako Startup Project a spustiť.
Z príkazového riadku (funguje rovnako na všetkých troch platformách):

```bash
cd ProgramovaciTrener.Avalonia
dotnet restore
dotnet run
```

Na Linuxe/macOS treba mať nainštalovaný .NET 8 SDK (`dotnet --version`) a PostgreSQL dostupný
podľa connection stringu — samotná aplikácia už nič Windows-špecifické nepoužíva (modul spúšťania
kódu volá `dotnet build` / `dotnet <dll>`, čo funguje identicky na všetkých troch OS).

## Ako aplikácia funguje (mapovanie na moduly zo zadania)

| Modul | Súbor / trieda | Projekt |
|---|---|---|
| 1. UI | `MainWindow.xaml` / `MainWindow.axaml` | Wpf / Avalonia |
| 2. Ukladanie úloh a testov v DB | `Data/AppDbContext.cs`, `Services/TaskRepository.cs` | Core |
| 3. Kompilácia a spustenie kódu | `Services/CodeExecutionService.cs` (kompiluje cez `dotnet build`, spúšťa cez `Process.Start`, odovzdáva stdin/stdout) | Core |
| 4. Porovnanie výstupu | `Services/OutputComparisonService.cs` | Core |
| 5. Hodnotenie a ukladanie výsledkov | `Services/EvaluationService.cs` (orchestruje celý beh a ukladá `VerificationResult`) | Core |

## Bezpečnostná poznámka

Kód používateľa sa v súčasnej podobe kompiluje a spúšťa priamo v systéme (cez `dotnet build`/`dotnet run`
v dočasnom priečinku), čo je v poriadku pre lokálnu/demo prevádzku, no pre produkčné nasadenie
(najmä ak by aplikáciu používalo viac ľudí súčasne alebo by bežala na serveri) sa odporúča spúšťanie
izolovať — napríklad v Docker kontajneri s obmedzenými právami, alebo použiť Roslyn scripting API
s nastaveným sandboxom. Toto je vhodné spomenúť aj v texte práce ako "možnosti ďalšieho rozšírenia".

## Možnosti ďalšieho rozšírenia (pre kapitolu "Budúca práca")

- Podpora ďalších jazykov (Python, Java) cez rovnaké rozhranie `CodeExecutionService`.
- Spúšťanie kódu v Docker kontajneri kvôli bezpečnosti a izolácii.
- História riešení a štatistiky pokroku používateľa.
- Mobilná/webová verzia UI nad tým istým `ProgramovaciTrener.Core` (napr. Avalonia už dnes
  umožňuje aj Android/iOS/WASM target, ak by bolo treba ísť ešte ďalej).
