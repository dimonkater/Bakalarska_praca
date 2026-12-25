# Programovací trenažér (CodeTrainer)

Desktopová aplikácia na precvičovanie programovania a automatické overovanie riešení v jazykoch **C#**, **C**, **C++** a **Python**. Projekt je vytvorený ako súčasť bakalárskej práce v prostredí **.NET 8** a **Avalonia UI** s ukladaním úloh, riešení a výsledkov do **PostgreSQL** cez **Entity Framework Core**.

## Hlavné funkcie

- **Katalóg úloh a filtre:** výber programovacieho jazyka (`C#`, `C`, `C++`, `Python`), témy (`Všetky`, `Polia`, `Reťazce`, `Cykly`) a obtiažnosti (`Ľahká`, `Stredná`, `Ťažká`).
- **Terminálový editor kódu:** predvyplnené šablóny zadaní, podpora tabulátorov a priame odoslanie na overenie.
- **Lokálne spúšťanie a testy:** kompilácia alebo interpretácia kódu v samostatnom procese s presmerovaním `stdin`/`stdout`, časovým limitom 5 s a zobrazením výsledkov (`PREŠLO` / `NEPREŠLO`) vrátane skrytých testov.
- **História a štatistiky:** ukladanie odovzdaných riešení a výsledkov do PostgreSQL, prehľad úspešnosti, modálne okno náhľadu a načítanie staršieho riešenia späť do editora.
- **Kontrola nástrojov:** automatické overenie dostupnosti kompilátorov/interpretov v systéme (s možnosťou inštalácie cez `brew`, `apt` alebo `winget`).

## Technológie

- **.NET 8** (`net8.0`)
- **Avalonia UI 11.1.3** (desktopové rozhranie v tmavej terminálovej téme)
- **Entity Framework Core 8.0.4** + **Npgsql.EntityFrameworkCore.PostgreSQL**
- **PostgreSQL** (automatické vytvorenie schémy a naplnenie ukážkových úloh cez `DbSeeder`)

## Štruktúra repozitára

```text
├── ProgramovaciTrener.sln
├── ProgramovaciTrener.Core/
│   ├── Data/           # AppDbContext, AppConfig, DbSeeder
│   ├── Models/         # ProgrammingTask, TestCase, Solution, VerificationResult
│   ├── Services/       # CodeExecutionService, EvaluationService, OutputComparisonService, TaskRepository, ToolchainService
│   └── ViewModels/     # MainViewModel, RelayCommand
└── ProgramovaciTrener.Avalonia/
    ├── Assets/         # code.png, AppIcon.icns
    ├── MainWindow.axaml
    ├── MainWindow.axaml.cs
    ├── App.axaml
    └── Program.cs
```

## Požiadavky

- **PostgreSQL** (lokálne alebo vzdialene)
- Pre spúšťanie riešení používateľa podľa zvoleného jazyka:
  - **C#:** .NET 8 SDK (`dotnet`)
  - **C / C++:** `gcc` / `g++`
  - **Python:** `python3` (prípadne `python`)

## Konfigurácia databázy

Pripojenie sa číta z premennej prostredia `PROGTREENER_DB`. Ak nie je nastavená, použije sa predvolený reťazec v `AppConfig` (`Host=127.0.0.1;Port=5432;Database=programovaci_trener;Username=postgres;...`).

Príklad nastavenia vlastného pripojenia:

```bash
export PROGTREENER_DB="Host=127.0.0.1;Port=5432;Database=programovaci_trener;Username=postgres;Password=vas_heslo"
```

## Spustenie zo zdrojového kódu

```bash
dotnet restore ProgramovaciTrener.sln
dotnet build ProgramovaciTrener.sln -c Release
dotnet run --project ProgramovaciTrener.Avalonia -c Release
```

## Publikácia a distribúcia

### macOS Intel (`osx-x64`)

```bash
dotnet publish ProgramovaciTrener.Avalonia/ProgramovaciTrener.Avalonia.csproj \
  -c Release -r osx-x64 --self-contained true \
  -p:PublishSingleFile=false \
  -o ./publish/osx-x64
```

### Windows (`win-x64`)

```bash
dotnet publish ProgramovaciTrener.Avalonia/ProgramovaciTrener.Avalonia.csproj \
  -c Release -r win-x64 --self-contained true \
  -p:PublishSingleFile=true \
  -p:IncludeNativeLibrariesForSelfExtract=true \
  -o ./publish/win-x64
```

Hotové balíky (`.dmg`, `.zip`) je vhodné prikladať do sekcie **Releases** v repozitári.

## Bezpečnostná poznámka

Pred zverejnením repozitára odporúčame nahradiť predvolený lokálny reťazec pripojenia v `ProgramovaciTrener.Core/Data/AppDbContext.cs` tak, aby sa heslo nikdy neukladalo do histórie Gitu.