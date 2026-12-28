# Testing {#testing}

The Tests project uses xUnit to verify application services against an in-memory SQLite database. These are database-backed integration-style tests rather than isolated tests with mocked persistence.

<br>

## Test infrastructure

@ref RestaurantReservationSystem::Tests::Fixtures::DatabaseTestBase "DatabaseTestBase" creates a fresh database for each test, applies the EF Core migrations, and keeps a shared SQLite connection open across factory-created contexts. The database is discarded when the test ends.

<br>

## Test scope

The suite contains 17 tests:

- **ConfigurationServiceTests (6)** — configuration creation, retrieval, and validation.
- **ReservationServiceTests (10)** — creation, conflicts, filtering, updates, deletion, status changes, and past reservation removal.
- **ApplicationResetServiceTests (1)** — removal of application data and subsequent reconfiguration.

There are currently no dedicated table-service or automated WPF UI tests. The suite does not cover every business-rule combination.
