<p align="center">
  <img src="src/RegistroParroquial/Assets/custos-icon-1024.png" alt="Ikona Custos" width="128">
</p>

# Custos

**Lokalna, wielojęzyczna kancelaria parafialna dla macOS i Windows.**

Custos służy do prowadzenia ksiąg chrztów, bierzmowań i małżeństw. Program działa
bez serwera i bez stałego połączenia z internetem. Dane parafialne są zapisywane
lokalnie w bazie SQLite na komputerze użytkownika.

> Status: wersja testowa 0.8.0. Nie należy jeszcze wprowadzać prawdziwych danych
> osobowych bez wcześniejszego wykonania oceny bezpieczeństwa, kopii zapasowej i
> próbnego wdrożenia w parafii.

## Najważniejsze funkcje

- księgi chrztów, bierzmowań i małżeństw;
- wspólna kartoteka osób łącząca sakramenty;
- szkice, zatwierdzanie i anulowanie aktów;
- historia zmian i obowiązkowy powód korekty;
- adnotacje o małżeństwie, ślubach zakonnych i święceniach;
- zawiadomienia do innych parafii;
- certyfikaty i zaświadczenia PDF w formacie Letter;
- import, walidacja i eksport Excel;
- statystyki roczne i indeksy ksiąg;
- lokalne konta użytkowników z rolami i blokowaniem dostępu;
- kopie bezpieczeństwa i kontrola integralności bazy;
- interfejs po polsku, hiszpańsku, angielsku i francusku;
- działanie offline, bez chmury i bez telemetrii.

## Obsługiwane systemy

| System | Architektura | Minimalna wersja |
|---|---|---|
| macOS | Apple Silicon / ARM64 | macOS 12 |
| Windows | x64 | Windows 10 lub 11 |

Gotowe paczki programu są publikowane jako pliki wydania w sekcji **Releases**.
Instalowanie środowiska .NET nie jest wymagane do uruchomienia gotowej paczki.

Szczegółowe instrukcje znajdują się w [dokumentacji instalacji](docs/INSTALLATION.md).

## Pierwsze uruchomienie

Podczas pierwszego uruchomienia program poprosi o:

1. wybór języka;
2. dane parafii;
3. utworzenie lokalnego konta administratora.

Program nie zawiera przykładowych kont ani bazy produkcyjnej.

## Gdzie zapisywane są dane

- macOS: `~/Library/Application Support/RegistroParroquial/`
- Windows: `%LOCALAPPDATA%\RegistroParroquial\`

Nie wolno dodawać baz `.db`, kopii, arkuszy z danymi ani wygenerowanych
certyfikatów do repozytorium. Więcej informacji zawiera dokument
[Prywatność i dane](docs/PRIVACY.md).

## Kompilacja ze źródeł

Wymagany jest .NET 10 SDK.

```bash
dotnet restore RegistroParroquial.sln
dotnet build RegistroParroquial.sln -c Release --no-restore
```

Pakiet macOS Apple Silicon:

```bash
DOTNET_BIN=/ścieżka/do/dotnet bash packaging/macos/build-m1.sh
```

Pakiet Windows 10/11 x64:

```bash
DOTNET_BIN=/ścieżka/do/dotnet bash packaging/windows/build-windows-x64.sh
```

## Testy

Repozytorium zawiera test dymny oraz rozszerzony zestaw akceptacyjny tworzący
wyłącznie dane fikcyjne. Instrukcje znajdują się w [docs/TESTING.md](docs/TESTING.md).

Znane ograniczenia bieżącego wydania są opisane w
[docs/KNOWN_ISSUES.md](docs/KNOWN_ISSUES.md).

## Zgłaszanie błędów

Do zgłoszenia należy użyć szablonu **Bug report** w zakładce Issues. Ze względu na
ochronę danych nigdy nie należy dołączać prawdziwej bazy parafialnej, certyfikatu,
zrzutu z danymi osoby ani hasła.

Zasady współpracy: [CONTRIBUTING.md](CONTRIBUTING.md)  
Zgłoszenia bezpieczeństwa: [SECURITY.md](SECURITY.md)  
Historia wersji: [CHANGELOG.md](CHANGELOG.md)

## Autor

fr. Elizeusz K. Czwerenko OFM  
[www.elizeusz.com](https://www.elizeusz.com)  
[br.elizeusz@gmail.com](mailto:br.elizeusz@gmail.com)

## Licencja

Copyright © 2026 fr. Elizeusz K. Czwerenko OFM. Wszelkie prawa zastrzeżone.
Repozytorium nie jest obecnie udostępniane na licencji open source. Szczegóły:
[LICENSE](LICENSE). Zależności zewnętrzne i ich odrębne warunki opisuje
[THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md).
