# Architecture {#architecture}

The solution consists of four production projects and a separate test project. The WPF application acts as the composition root.

<br>

@image html project-dependencies.svg "Direct project dependencies."

<br>

## Project structure

<div align="center">

| Project | Responsibility |
| --- | --- |
| Core | Domain entities and enumerations, independent of other projects. |
| Application | Service contracts, business rules, queries, and operation results. |
| Infrastructure | EF Core context, SQLite connection, and migrations. |
| UI | WPF views, dialogs, navigation, and service integration. |
| Tests | Database-backed service tests. |

</div>

All project names use the `RestaurantReservationSystem` prefix. Application references Infrastructure directly for database access.

<br>

## Application flow

The application uses dependency injection to connect the presentation
layer with application services.

During startup, the application checks its configuration and opens
either the initial setup or the Today view.

UI views invoke services through their interfaces. Services enforce
business rules, access the database using a context factory, and
return operation results.

See @ref database for persistence details.