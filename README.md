# Programovací trenažér (CodeTrainer)

**Programovací trenažér** je desktopová aplikácia vytvorená ako súčasť bakalárskej práce. Slúži na interaktívne precvičovanie programovania a automatické vyhodnocovanie riešení v jazykoch **C#**, **C**, **C++** a **Python** v minimalistickom tmavom rozhraní inšpirovanom terminálom.

Aplikácia spája výber úloh podľa jazyka, témy a obtiažnosti, vstavaný editor kódu, lokálnu kompiláciu a spúšťanie programov nad pripravenými testovacími prípadmi a ukladanie kompletnej histórie riešení do databázy **PostgreSQL**.

---

## Ako aplikácia funguje

1. **Výber úlohy**
   Používateľ si zvolí programovací jazyk (`C#`, `C`, `C++`, `Python`), tému (`Polia`, `Reťazce`, `Cykly` alebo `Všetky`) a obtiažnosť (`Ľahká`, `Stredná`, `Ťažká`). Aplikácia načíta zodpovedajúce zadanie z databázy vrátane príkladu vstupu, očakávaného výstupu a predvyplneného štartovacieho kódu.

2. **Písanie riešenia**
   V pravej časti okna sa nachádza editor kódu s podporou tabulátorov a zobrazením aktívneho súboru a jazyka (napr. `Program.cs`, `solution.c`, `solution.cpp`, `solution.py`).

3. **Kompilácia, spustenie a vyhodnotenie**
   Po stlačení tlačidla **„overiť riešenie“** sa spustí lokálny proces:
   - pre **C#** sa vytvorí dočasný projekt a spustí `dotnet build` + beh skompilovaného `.dll`,
   - pre **C** a **C++** sa kód skompiluje cez `gcc` / `g++`,
   - pre **Python** sa skript spustí cez `python3` / `python`.
   
   Každý testovací prípad sa vykonáva izolovane s presmerovaním `stdin`/`stdout` a ochranou proti zacykleniu (časový limit **5 sekúnd**). Skutočný výstup sa normalizuje (konce riadkov a koncové biele znaky) a porovná s očakávaným výstupom.

4. **Zobrazenie výsledkov**
   Po overení sa zobrazí panel s kartami jednotlivých testov (`PREŠLO` / `NEPREŠLO`), detailmi vstupu a výstupu (pri skrytých testoch sú dáta zamaskované) a ukazovateľom celkovej úspešnosti v percentách.

5. **História a štatistiky**
   Každé odovzdané riešenie sa automaticky uloží do databázy spolu s výsledkom overenia. V sekcii **Riešenia a výsledky** si používateľ môže pozrieť celkový počet overení, počet 100 % úspešných riešení, priemernú úspešnosť, otvoriť detail riešenia v modálnom okne a prípadne ho načítať späť do editora.

---

## Architektúra projektu

Riešenie je rozdelené do dvoch projektov podľa oddelenia aplikačnej logiky od používateľského rozhrania (MVVM):

### `ProgramovaciTrener.Core`
Obsahuje biznis logiku, prístup k dátam a viewmodely:
- **Dátová vrstva (`Data/`):**
  - `AppDbContext` — konfigurácia tabuliek `Tasks`, `TestCases`, `Solutions` a `Results` v Entity Framework Core pre PostgreSQL.
  - `DbSeeder` — automatické naplnenie databázy ukážkovými úlohami pre všetky štyri podporované jazyky pri prvom spustení.
  - `AppConfig` — čítanie pripojovacieho reťazca z premennej prostredia `PROGTREENER_DB`.
- **Doménové modely (`Models/`):**
  - `ProgrammingTask` — definícia úlohy (názov, popis, téma, obtiažnosť, jazyk, štartovací kód).
  - `TestCase` — vstupné a očakávané dáta vrátane príznaku `IsHidden` pre skryté testy.
  - `Solution` — uložený zdrojový kód používateľa a väzba na úlohu a výsledok.
  - `VerificationResult` a `TestCaseResult` — súhrnné aj detailné výsledky testovania (úspešnosť, chyby kompilácie, štítky stavu `PREŠLO` / `NEPREŠLO`).
- **Služby (`Services/`):**
  - `CodeExecutionService` — vytváranie dočasného pracovného priečinka, kompilácia/spustenie a zachytenie `stdout`/`stderr` s časovým limitom.
  - `OutputComparisonService` — normalizácia a porovnávanie výstupov.
  - `EvaluationService` — orchestrácia celého procesu overenia (uloženie riešenia → spustenie testov → uloženie výsledkov).
  - `TaskRepository` — práca s úlohami, riešeniami a históriou v PostgreSQL.
  - `ToolchainService` — kontrola dostupnosti kompilátorov/interpretov v systéme (s podporou automatickej inštalácie cez `brew`, `apt` alebo `winget`).
- **ViewModely (`ViewModels/`):**
  - `MainViewModel` a `RelayCommand` — stav aplikácie, navigácia medzi sekciami, filtrovanie úloh a spracovanie príkazov z UI.

### `ProgramovaciTrener.Avalonia`
Multiplatformné desktopové rozhranie postavené na **Avalonia UI 11**:
- Terminálový vizuálny štýl (tmavé pozadie, zelené akcenty, monospace písmo).
- Výsuvné bočné menu (*Drawer*) na prepínanie medzi sekciami **Zadania**, **Riešenia a výsledky** a **Nastavenia**.
- Prepínateľný panel medzi kartou zadania a kartami výsledkov testov.
- Modálne okno pre náhľad zadania a odovzdaného kódu z histórie s možnosťou načítania späť do editora.
- Vlastná ikona aplikácie pre macOS (`AppIcon.icns`) a logo (`code.png`).

---

## Použité technológie

- **.NET 8** (`net8.0`)
- **Avalonia UI 11.1.3**
- **Entity Framework Core 8.0.4** + **Npgsql.EntityFrameworkCore.PostgreSQL**
- **PostgreSQL**

---

## Spustenie projektu

### Požiadavky
- Bežiaci server **PostgreSQL**
- Nainštalované nástroje podľa zvoleného jazyka úloh: `dotnet` (C#), `gcc` / `g++` (C / C++), `python3` (Python)

### Nastavenie databázy a spustenie
```bash
export PROGTREENER_DB="Host=127.0.0.1;Port=5432;Database=programovaci_trener;Username=postgres;Password=vase_heslo"

dotnet restore ProgramovaciTrener.sln
dotnet build ProgramovaciTrener.sln -c Release
dotnet run --project ProgramovaciTrener.Avalonia -c Release
```

Hotové spustiteľné verzie pre **macOS (Intel)** a **Windows (x64)** je možné distribuovať cez sekciu **Releases** na GitHube.