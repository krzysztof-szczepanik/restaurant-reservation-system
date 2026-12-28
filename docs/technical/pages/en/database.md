# Database {#database}

The Infrastructure project implements local persistence using Entity Framework Core and SQLite.

<br>

## Schema

The database contains four application tables: `Reservations`, `Tables`, `InitialConfigurations`, and the `ReservationTables` junction table.

Reservation and table associations use a composite primary key and foreign keys with cascade deletion of the association rows. Deleting a reservation does not delete the assigned tables. Table identifier uniqueness and availability are enforced by application services, not by database constraints.

See @ref data_models for the entity relationship diagram.

<br>

## Persistence

- @ref RestaurantReservationSystem::Infrastructure::Persistence::AppDbContext "AppDbContext" defines the entity mappings and relationships. Enumerations are stored as strings.
- `ConnectionStringProvider` resolves the local SQLite database for the current user.
- `AppDbContextFactory` provides a SQLite context for EF Core design-time tools.

At runtime, services obtain a context through `IDbContextFactory<AppDbContext>`. Read-only queries use no-tracking access; mutations use tracked entities or explicit database operations.

<br>

## Database lifecycle

Existing databases are migrated at application startup. Initial configuration applies migrations before saving the configuration for a new database. Reset clears application data transactionally while preserving the database schema and migration history.
