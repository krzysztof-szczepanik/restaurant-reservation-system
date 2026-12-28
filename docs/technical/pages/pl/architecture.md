# Architektura {#architecture}

Rozwiązanie składa się z czterech projektów aplikacji oraz osobnego projektu testowego. Aplikacja WPF odpowiada za konfigurację zależności i połączenie komponentów systemu (composition root).

<br>

@image html project-dependencies.svg "Bezpośrednie zależności między projektami."

<br>

## Struktura projektów

<div align="center">

| Projekt | Odpowiedzialność |
| --- | --- |
| Core | Encje domenowe i typy wyliczeniowe, niezależne od pozostałych projektów. |
| Application | Kontrakty serwisów, reguły biznesowe, zapytania i wyniki operacji. |
| Infrastructure | Kontekst EF Core, połączenie z SQLite i migracje. |
| UI | Widoki WPF, okna dialogowe, nawigacja i integracja z serwisami. |
| Tests | Testy serwisów z wykorzystaniem bazy danych. |

</div>

Wszystkie nazwy projektów mają przedrostek `RestaurantReservationSystem`. Projekt Application bezpośrednio odwołuje się do Infrastructure w celu uzyskania dostępu do bazy danych.

<br>

## Przepływ działania aplikacji

Aplikacja wykorzystuje wstrzykiwanie zależności do połączenia warstwy prezentacji z serwisami aplikacyjnymi.

Podczas uruchamiania aplikacja sprawdza zapisaną konfigurację i wyświetla okno konfiguracji początkowej lub widok Today.

Widoki UI wywołują serwisy za pośrednictwem ich interfejsów. Serwisy egzekwują reguły biznesowe, uzyskują dostęp do bazy danych za pomocą fabryki kontekstu i zwracają wyniki operacji.

Szczegóły przechowywania danych opisano na stronie @ref database.
