# Znane ograniczenia wersji 0.8.0

Poniższe problemy zostały potwierdzone podczas testów na macOS Apple Silicon.

## Wyszukiwanie znaków Unicode

- `łucja` nie znajduje wpisu `Łucja`, mimo że wyszukiwanie ASCII nie rozróżnia
  wielkości liter;
- `Lucja` nie znajduje wpisu `Łucja`;
- analogiczny problem może dotyczyć innych znaków diakrytycznych.

## Układ PDF

Przy dłuższych danych lub kilku adnotacjach blok pieczęci może przejść na prawie
pustą drugą stronę świadectwa chrztu.

## Polskie brzmienie dwóch dokumentów

W świadectwach bierzmowania i małżeństwa wymagają poprawy formy gramatyczne nazw
ksiąg: `księga bierzmowań` i `księga małżeństw`.

## Excel

Eksport i ponowny import danych działają, ale niektóre długie nagłówki w arkuszach
bierzmowań i małżeństw mają zbyt małą szerokość.

Te ograniczenia nie powodują utraty danych. Powinny zostać poprawione przed
oznaczeniem programu jako wersji produkcyjnej.

