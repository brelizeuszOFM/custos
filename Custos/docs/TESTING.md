# Testowanie Custos

Wszystkie testy muszą używać wyłącznie danych fikcyjnych i osobnego katalogu bazy.

## Kompilacja

```bash
dotnet restore RegistroParroquial.sln
dotnet build RegistroParroquial.sln -c Release --no-restore
```

## Test dymny

macOS lub Linux:

```bash
TEST_DATA_DIR="$(mktemp -d)"
REGISTRO_PARROQUIAL_DATA_DIR="$TEST_DATA_DIR" \
  dotnet run --project tests/RegistroParroquial.Smoke/RegistroParroquial.Smoke.csproj \
  -c Release
```

PowerShell:

```powershell
$env:REGISTRO_PARROQUIAL_DATA_DIR = Join-Path $env:TEMP "custos-smoke"
dotnet run --project tests/RegistroParroquial.Smoke/RegistroParroquial.Smoke.csproj -c Release
```

Test tworzy parafię fikcyjną, użytkowników, trzy rodzaje aktów, Excel, PDF i kopię
bazy. Zaliczenie kończy się komunikatem rozpoczynającym się od `OK|`.

## Rozszerzony test akceptacyjny 3 × 30

Projekt `tests/Custos.MacAcceptance` tworzy:

- 30 chrztów;
- 30 bierzmowań;
- 30 małżeństw;
- powiązane osoby i adnotacje;
- eksport Excel, kopię bezpieczeństwa i seryjne dokumenty PDF.

Przykład uruchomienia:

```bash
TEST_ROOT="$(mktemp -d)"
mkdir -p "$TEST_ROOT/data" "$TEST_ROOT/results"
REGISTRO_PARROQUIAL_DATA_DIR="$TEST_ROOT/data" \
CUSTOS_ACCEPTANCE_OUTPUT_DIR="$TEST_ROOT/results" \
  dotnet run --project tests/Custos.MacAcceptance/Custos.MacAcceptance.csproj \
  -c Release -- seed
```

## Minimalna lista kontroli ręcznej przed wydaniem

1. Pierwsze uruchomienie na czystym profilu.
2. Logowanie, wylogowanie i zmiana języka.
3. Dodanie i otwarcie każdego rodzaju aktu.
4. Wyszukiwanie oraz otwarcie wyniku.
5. Wygenerowanie dokumentu w czterech językach.
6. Podgląd i próbny wydruk na papierze Letter.
7. Eksport do Excela i import do pustej bazy.
8. Utworzenie i odtworzenie kopii bezpieczeństwa.
9. Sprawdzenie, że paczka instalacyjna nie zawiera żadnej bazy `.db`.

