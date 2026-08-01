# Przygotowanie wydania GitHub

## 1. Aktualizacja wersji

Numer i datę należy sprawdzić w:

- `src/RegistroParroquial/RegistroParroquial.csproj`;
- `src/RegistroParroquial/Services/AppInfo.cs`;
- `packaging/macos/Info.plist`;
- nazwach plików w skryptach `packaging/`;
- `CHANGELOG.md`.

## 2. Kontrola danych

Przed publikacją sprawdź, że repozytorium i paczki nie zawierają plików `.db`,
`.xlsx`, `.csv`, `.pdf`, haseł, danych osobowych ani katalogu danych aplikacji.

## 3. Budowanie

```bash
dotnet restore RegistroParroquial.sln
dotnet build RegistroParroquial.sln -c Release --no-restore
DOTNET_BIN=/ścieżka/do/dotnet bash packaging/macos/build-m1.sh
DOTNET_BIN=/ścieżka/do/dotnet bash packaging/windows/build-windows-x64.sh
```

## 4. Pliki wydania

Do GitHub Release należy dodać:

- `Custos-macOS-Apple-Silicon-vX.Y.Z.dmg`;
- `Custos-macOS-Apple-Silicon-vX.Y.Z.zip`;
- `Custos-Windows-10-11-x64-vX.Y.Z.zip`;
- `SHA256SUMS.txt`;
- informacje o wydaniu.

Instalatorów i skompilowanych katalogów nie należy dodawać do zwykłych commitów.

## 5. Test po pobraniu

Pobierz pliki z utworzonego wydania jak zwykły użytkownik, sprawdź sumy SHA-256,
uruchom program na czystym profilu i wykonaj minimalną listę z `docs/TESTING.md`.
