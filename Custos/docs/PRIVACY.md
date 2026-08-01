# Prywatność i ochrona danych

Custos jest aplikacją lokalną. Nie wymaga konta internetowego, serwera, chmury ani
stałego połączenia z siecią. Projekt nie zawiera telemetrii ani automatycznego
wysyłania danych parafialnych.

## Jakie dane zapisuje program

Zależnie od sposobu użycia baza może zawierać:

- dane parafii i duchownych;
- dane osób, rodziców, chrzestnych, świadków i małżonków;
- daty i miejsca sakramentów;
- adnotacje oraz historię zmian;
- lokalne konta użytkowników i skróty haseł;
- historię wystawionych dokumentów.

## Gdzie znajdują się dane

- macOS: `~/Library/Application Support/RegistroParroquial/`;
- Windows: `%LOCALAPPDATA%\RegistroParroquial\`.

Baza, kopie i eksporty nie są obecnie szyfrowane przez Custos. Ochrona zależy
również od zabezpieczenia komputera i nośników kopii.

## Zalecenia dla parafii

- włącz FileVault na Macu lub BitLocker w Windows;
- używaj oddzielnych kont systemowych i silnych haseł;
- przydzielaj w Custos tylko potrzebne role;
- nie udostępniaj wspólnego hasła wielu osobom;
- przechowuj co najmniej jedną kopię na odłączanym, chronionym nośniku;
- regularnie sprawdzaj możliwość odtworzenia kopii;
- nie wysyłaj bazy zwykłym e-mailem;
- nie publikuj eksportów, certyfikatów ani zrzutów ekranu w Issues GitHuba;
- stosuj lokalne przepisy dotyczące ochrony danych oraz zasady diecezji.

## Repozytorium

Plik `.gitignore` wyklucza bazy, arkusze, dokumenty PDF, archiwa i typowe pliki
sekretów. Jest to dodatkowa bariera, a nie zastępstwo świadomej kontroli każdego
commitu przed jego wysłaniem.

