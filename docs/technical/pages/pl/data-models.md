# Modele danych {#data_models}

Projekt Core definiuje encje domenowe niezależne od WPF i Entity Framework Core.

<br>

## Encje

- @ref RestaurantReservationSystem::Core::Models::Reservation "Reservation" - data i godzina rezerwacji, dane klienta, liczba gości, notatka, status oraz przypisane stoliki.
- @ref RestaurantReservationSystem::Core::Models::Table "Table" - stolik z opcjonalnym numerem, oznaczeniem i strefą oraz wymaganą liczbą miejsc.
- @ref RestaurantReservationSystem::Core::Models::InitialConfiguration "InitialConfiguration" - globalne ustawienia widoczności i wymagalności pól oraz kolejność identyfikatorów stolika.

<br>

## Powiązania

@image html data-model.svg "Powiązania encji oraz relacja między rezerwacjami a stolikami."

Rezerwacje i stoliki pozostają w relacji wiele do wielu, realizowanej przez tabelę pośrednią `ReservationTables`. Strefa jest opcjonalnym atrybutem stolika, a nie osobną encją. Konfiguracja początkowa jest niezależna od powiązań rezerwacji i stolików.

<br>

## Typy wyliczeniowe i modele zapytań

- `ReservationStatus` określa cykl życia rezerwacji: Expected, Late, Arrived, Cancelled oraz NoShow.
- `TableIdentifierOrder` określa, czy jako pierwszy wyświetlany jest numer, czy oznaczenie stolika.
- @ref RestaurantReservationSystem::Application::DTOs::ReservationFilterCriteria "ReservationFilterCriteria" określa parametry wyszukiwania i filtrowania w projekcie Application; nie jest encją zapisywaną w bazie danych.

Ograniczenia i zachowanie modeli opisano na stronie @ref business_logic.
