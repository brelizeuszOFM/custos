# Instalacja Custos

## macOS — Apple Silicon

Wymagania: Mac z procesorem Apple M1 lub nowszym oraz macOS 12 albo nowszy.

1. Pobierz `Custos-macOS-Apple-Silicon-v0.8.0.dmg` z sekcji Releases.
2. Otwórz obraz DMG.
3. Przeciągnij `Custos.app` do folderu `Applications`.
4. Przy pierwszym uruchomieniu kliknij aplikację prawym przyciskiem, wybierz
   **Otwórz**, a następnie potwierdź uruchomienie.
5. W kreatorze wybierz język, wpisz dane parafii i utwórz administratora.

Paczka jest podpisana podpisem ad hoc przeznaczonym do testów. Nie jest jeszcze
notaryzowana przez Apple, dlatego system może wyświetlić dodatkowe ostrzeżenie.

## Windows 10/11 — x64

1. Pobierz `Custos-Windows-10-11-x64-v0.8.0.zip` z sekcji Releases.
2. Rozpakuj cały folder `Custos` na dysku.
3. Uruchom `Custos.exe`.
4. Jeśli pojawi się Microsoft Defender SmartScreen, sprawdź nazwę pobranego pliku,
   wybierz **Więcej informacji**, a następnie **Uruchom mimo to**.
5. W kreatorze wybierz język, wpisz dane parafii i utwórz administratora.

Nie należy przenosić samego `Custos.exe`. Pozostałe pliki w folderze są wymagane.

## Dane i przenoszenie między komputerami

Program zapisuje dane w:

- macOS: `~/Library/Application Support/RegistroParroquial/`;
- Windows: `%LOCALAPPDATA%\RegistroParroquial\`.

Do przenoszenia danych należy używać funkcji tworzenia i odtwarzania kopii w
programie. Kopie macOS i Windows korzystają z tego samego formatu SQLite.

## Aktualizacja

1. Zaloguj się jako administrator.
2. Utwórz ręczną kopię bezpieczeństwa i przenieś ją na inny nośnik.
3. Zamknij Custos.
4. Zainstaluj lub rozpakuj nową wersję programu.
5. Uruchom ją i sprawdź liczbę ksiąg oraz ostatnie wpisy.

Nie należy usuwać katalogu `RegistroParroquial`, ponieważ zawiera bazę danych.

## Odinstalowanie

Usunięcie aplikacji nie usuwa automatycznie bazy. Przed ręcznym usunięciem katalogu
danych należy wykonać kopię i upewnić się, że nie jest już potrzebna.

