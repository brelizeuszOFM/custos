# Historia zmian

Wszystkie istotne zmiany w projekcie będą zapisywane w tym pliku. Projekt stosuje
numery wersji w formacie `MAJOR.MINOR.PATCH`.

## [0.8.0] — 2026-07-30

### Dodano

- zarządzanie profilami użytkowników: tworzenie, edycja, role, reset hasła,
  blokowanie i bezpieczne usuwanie;
- księgi chrztów, bierzmowań i małżeństw;
- wspólną kartotekę osób i powiązania sakramentów;
- cztery języki interfejsu i dokumentów: polski, hiszpański, angielski i francuski;
- certyfikaty PDF Letter i rejestr dokumentów wydanych;
- import i eksport Excel dla wszystkich trzech rodzajów ksiąg;
- statystyki roczne, indeksy ksiąg i kontrolę jakości danych;
- stronę „O programie” z danymi autora;
- automatyczne adnotacje i zawiadomienia do innych parafii.

### Zmieniono

- nazwę aplikacji na Custos;
- ikonę i identyfikację wizualną;
- menu główne na chowany panel boczny;
- kontrast przycisków, stany najechania oraz widoczność poleceń zapisu i wylogowania;
- tłumaczenia komunikatów dynamicznych, list i adnotacji.

### Bezpieczeństwo danych

- dodano role i kontrolę aktywności kont;
- hasła są przechowywane jako skróty PBKDF2-SHA256 z indywidualną solą;
- kopie bazy przechodzą kontrolę integralności SQLite.

### Znane ograniczenia

Zobacz [docs/KNOWN_ISSUES.md](docs/KNOWN_ISSUES.md).

## Starsze kompilacje testowe

Przed wersją 0.8.0 powstawały robocze kompilacje 0.7.x. Nie prowadzono dla nich
pełnego, formalnego dziennika zmian.
