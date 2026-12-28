# Testowanie {#testing}

Projekt Tests wykorzystuje xUnit do weryfikacji serwisów aplikacyjnych przy użyciu bazy SQLite działającej w pamięci. Są to testy o charakterze integracyjnym, wykorzystujące rzeczywistą bazę danych, a nie izolowane testy z atrapami warstwy dostępu do danych.

<br>

## Infrastruktura testowa

@ref RestaurantReservationSystem::Tests::Fixtures::DatabaseTestBase "DatabaseTestBase" tworzy nową bazę danych dla każdego testu, wykonuje migracje EF Core i utrzymuje otwarte współdzielone połączenie SQLite dla kontekstów tworzonych przez fabrykę. Po zakończeniu testu baza jest usuwana.

<br>

## Zakres testów

Zestaw obejmuje 17 testów:

- **ConfigurationServiceTests (6)** - tworzenie, odczyt i walidacja konfiguracji.
- **ReservationServiceTests (10)** - tworzenie rezerwacji, konflikty, filtrowanie, aktualizacja, usuwanie, zmiana statusu i usuwanie rezerwacji z przeszłości.
- **ApplicationResetServiceTests (1)** - usuwanie danych aplikacji i ponowna konfiguracja.

Obecnie nie ma osobnych testów serwisu stolików ani automatycznych testów interfejsu WPF. Zestaw nie obejmuje wszystkich kombinacji reguł biznesowych.
