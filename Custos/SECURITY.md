# Bezpieczeństwo

Custos przetwarza dane, które mogą być wrażliwe. Zgłoszenia dotyczące możliwości
odczytu cudzych danych, obejścia logowania, utraty aktów, uszkodzenia kopii lub
ujawnienia haseł należy traktować jako poufne.

## Obsługiwane wersje

Poprawki bezpieczeństwa są przygotowywane dla najnowszej wersji testowej z linii
0.8.x. Starsze kompilacje 0.7.x nie są już obsługiwane.

## Prywatne zgłoszenie podatności

Nie opisuj podatności bezpieczeństwa w publicznym Issue. Wyślij wiadomość na:

**br.elizeusz@gmail.com**

W wiadomości podaj:

- wersję Custos i system operacyjny;
- krótki opis ryzyka;
- kroki odtworzenia z użyciem danych fikcyjnych;
- informację, czy istnieje ryzyko utraty lub ujawnienia danych.

Nie dołączaj prawdziwej bazy parafialnej ani dokumentów zawierających dane
osobowe. Otrzymanie zgłoszenia zostanie potwierdzone przed jego publicznym opisem.

## Granice obecnego zabezpieczenia

- hasła użytkowników są skracane przez PBKDF2-SHA256 z indywidualną solą;
- baza i jej kopie są plikami lokalnymi;
- kopie SQLite są sprawdzane pod kątem integralności;
- baza i kopie nie są obecnie szyfrowane przez samą aplikację.

Komputer powinien mieć szyfrowanie dysku, silne hasło systemowe, aktualizacje
bezpieczeństwa i ograniczony dostęp fizyczny. Zobacz także
[docs/PRIVACY.md](docs/PRIVACY.md).

