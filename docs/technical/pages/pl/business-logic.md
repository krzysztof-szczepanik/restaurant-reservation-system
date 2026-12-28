# Logika biznesowa {#business_logic}

Projekt Application egzekwuje reguły biznesowe niezależnie od interfejsu użytkownika. UI informuje o błędach walidacji, natomiast ostateczna decyzja o poprawności operacji należy do serwisów aplikacyjnych.

<br>

## Konfiguracja początkowa

- Co najmniej jedno pole danych klienta (imię, nazwisko lub numer telefonu) musi być widoczne i wymagane.
- Co najmniej jedno pole identyfikujące stolik (numer lub oznaczenie) musi być widoczne i wymagane.
- Należy wybrać prawidłową kolejność identyfikatorów stolika.

Konfiguracja jest zapisywana jednokrotnie. Ukryte pola nie podlegają walidacji wymagalności.

<br>

## Stoliki

- Liczba miejsc musi być dodatnia. Jeżeli podano numer stolika i jego pole jest widoczne, numer również musi być dodatni.
- Widoczne oznaczenia zawierają litery ASCII i są zamieniane na wielkie litery. Nazwy stref są normalizowane, a puste wartości i oznaczenie „No zone” traktuje się jako brak strefy.
- Kombinacja widocznego numeru, oznaczenia i strefy musi być unikatowa. Porównywanie tekstu nie uwzględnia wielkości liter.
- Nie można usunąć stolika przypisanego do dowolnej rezerwacji, niezależnie od jej daty i statusu.

<br>

## Rezerwacje

Rezerwacja musi mieć datę i godzinę nie wcześniejszą niż bieżąca minuta czasu lokalnego, dodatnią liczbę gości oraz co najmniej jeden prawidłowy stolik, bez powtórzeń. Widoczne pola danych klienta podlegają wymaganiom konfiguracji. Imiona i nazwiska mogą zawierać litery alfabetu łacińskiego, a nazwiska również pojedyncze łączniki wewnątrz wyrazu. Numer telefonu musi zawierać dziewięć cyfr po usunięciu spacji.

<br>

### Dostępność stolików

Stolik jest niedostępny, jeśli inna rezerwacja **w tym samym dniu**:

- obejmuje ten stolik;
- rozpoczyna się wcześniej lub o tej samej godzinie co planowana rezerwacja;
- ma status Expected, Late lub Arrived.

Edytowana rezerwacja jest pomijana. Rezerwacje o statusie Cancelled lub NoShow nie blokują dostępności stolików.

@note Dostępność zależy od godzin rozpoczęcia, a nie od czasu trwania rezerwacji. Późniejsza rezerwacja tego samego dnia nie blokuje wcześniejszej godziny rozpoczęcia.

Przekroczenie łącznej liczby miejsc przy wybranych stolikach powoduje wyświetlenie ostrzeżenia, a nie odrzucenie rezerwacji.

<br>

### Zmiany statusu

@image html reservation-status.svg "Dozwolone przejścia między statusami rezerwacji."

Nowe rezerwacje otrzymują status Expected. Status aktywnej rezerwacji można zmienić na dowolny zdefiniowany status. W przypadku zablokowanych rezerwacji o statusie Cancelled lub NoShow bezpośrednia zmiana jest możliwa tylko pomiędzy tymi dwoma statusami.

Ponowna aktywacja wymaga jawnego odblokowania i pomyślnego zapisania zmian, z uwzględnieniem dostępności stolików oraz walidacji pól. Status powraca wówczas do Expected.

<br>

## Wyszukiwanie i filtrowanie

- Wyszukiwanie dopasowuje początki wartości widocznych pól danych klienta, bez uwzględniania wielkości liter. Wszystkie frazy oddzielone średnikami muszą zostać dopasowane.
- Filtry daty, godziny i liczby gości obsługują dokładne wartości oraz zakresy domknięte.
- Strefy i stoliki obsługują niezależne tryby dopasowania OR (dowolny) oraz AND (wszystkie).
- Grupy filtrów są łączone operatorem AND; ukryte strefy są pomijane.

Widok Today wyświetla rezerwacje z bieżącego dnia, uporządkowane według statusu i godziny. Rejestr rezerwacji jest sortowany przede wszystkim według daty i godziny.

<br>

## Usuwanie danych

Rezerwacje z przeszłości można usunąć za pomocą operacji serwisu, jednak obecna wersja aplikacji nie wywołuje jej automatycznie.

Reset aplikacji usuwa rezerwacje, stoliki oraz konfigurację w ramach jednej transakcji. Po pomyślnym wykonaniu operacji UI powraca do konfiguracji początkowej.
