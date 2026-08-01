# Współpraca przy projekcie Custos

Dziękujemy za zainteresowanie projektem. Najważniejszą zasadą jest ochrona danych
osobowych zapisanych w księgach parafialnych.

## Zanim zgłosisz problem

- sprawdź, czy problem nie znajduje się już w `docs/KNOWN_ISSUES.md`;
- upewnij się, że korzystasz z najnowszej wersji testowej;
- przygotuj opis pozwalający odtworzyć problem na danych fikcyjnych.

## Czego nie wolno publikować

W Issues, Pull Requests, Discussions ani załącznikach nie wolno umieszczać:

- prawdziwych baz `.db`, `.sqlite` ani ich kopii;
- imion, nazwisk, dat lub adresów rzeczywistych parafian;
- prawdziwych certyfikatów, indeksów i eksportów Excel;
- haseł, kluczy podpisu, danych logowania i prywatnych danych parafii;
- zrzutów ekranu zawierających dane osobowe.

Do przykładów należy używać wyłącznie wyraźnie fikcyjnych danych.

## Proponowany przebieg zmiany

1. Utwórz osobną gałąź.
2. Wprowadź jedną spójną zmianę.
3. Zbuduj rozwiązanie w konfiguracji Release.
4. Uruchom test dymny.
5. Opisz zachowanie przed zmianą i po zmianie.
6. Otwórz Pull Request i wypełnij listę kontrolną.

## Standard kodu

- C# z włączonymi typami nullable;
- czytelne nazwy i małe, tematyczne zmiany;
- komunikaty interfejsu dodawane przez warstwę lokalizacji;
- nowa funkcja widoczna dla użytkownika powinna uwzględniać PL, ES, EN i FR;
- migracje bazy muszą zachowywać istniejące dane i tworzyć kopię przed zmianą;
- kod nie może dodawać telemetrii ani komunikacji sieciowej bez jawnej decyzji projektu.

## Testowanie

Instrukcje znajdują się w [docs/TESTING.md](docs/TESTING.md). Pull Request nie
powinien zawierać plików wygenerowanych przez testy.

## Prawa do zmian

Projekt nie ma obecnie licencji open source. Przyjęcie zgłoszenia lub Pull Request
nie zmienia praw autorskich projektu. Przed włączeniem większej zewnętrznej zmiany
autor może poprosić o osobne potwierdzenie warunków wykorzystania wkładu.

