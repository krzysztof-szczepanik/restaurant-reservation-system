# Baza danych {#database}

Projekt Infrastructure odpowiada za lokalne przechowywanie danych z wykorzystaniem Entity Framework Core i SQLite.

<br>

## Schemat bazy danych

Baza danych zawiera cztery tabele aplikacji: `Reservations`, `Tables`, `InitialConfigurations` oraz tabelę pośrednią `ReservationTables`.

Powiązania rezerwacji ze stolikami wykorzystują złożony klucz główny oraz klucze obce z kaskadowym usuwaniem rekordów powiązań. Usunięcie rezerwacji nie powoduje usunięcia przypisanych do niej stolików. Unikatowość identyfikatorów stolików i ich dostępność są kontrolowane przez serwisy aplikacyjne, a nie przez ograniczenia bazy danych.

Diagram powiązań encji znajduje się na stronie @ref data_models.

<br>

## Dostęp do danych

- @ref RestaurantReservationSystem::Infrastructure::Persistence::AppDbContext "AppDbContext" definiuje mapowanie encji i ich powiązania. Wartości typów wyliczeniowych są przechowywane jako tekst.
- `ConnectionStringProvider` wyznacza położenie lokalnej bazy SQLite bieżącego użytkownika i tworzy ciąg połączenia.
- `AppDbContextFactory` udostępnia kontekst SQLite narzędziom EF Core używanym na etapie projektowania.

W trakcie działania aplikacji serwisy uzyskują kontekst za pośrednictwem `IDbContextFactory<AppDbContext>`. Zapytania tylko do odczytu nie śledzą zmian encji. Operacje modyfikujące wykorzystują śledzone encje lub bezpośrednie operacje na bazie danych.

<br>

## Cykl życia bazy danych

Migracje istniejącej bazy danych są wykonywane przy uruchamianiu aplikacji. W przypadku nowej bazy migracje są wykonywane przed zapisaniem konfiguracji początkowej. Reset usuwa dane aplikacji w ramach transakcji, zachowując schemat bazy i historię migracji.
