# Data Models {#data_models}

The Core project defines the domain entities without dependencies on WPF or Entity Framework Core.

<br>

## Entities

- @ref RestaurantReservationSystem::Core::Models::Reservation "Reservation" - scheduled date and time, customer details, guest count, note, status, and assigned tables.
- @ref RestaurantReservationSystem::Core::Models::Table "Table" - reservable seating resource with an optional number, label, and zone, and a required seating capacity.
- @ref RestaurantReservationSystem::Core::Models::InitialConfiguration "InitialConfiguration" - global field visibility, required-field settings, and table identifier order.

<br>

## Relationships

@image html data-model.svg "Entity relationships and the reservation-table association."

Reservations and tables have a many-to-many relationship, implemented through the `ReservationTables` junction table. A zone is a nullable table attribute rather than a separate entity. Initial configuration is independent of the reservation and table relationships.

<br>

## Enumerations and query models

- `ReservationStatus` defines the booking lifecycle: Expected, Late, Arrived, Cancelled, and NoShow.
- `TableIdentifierOrder` determines whether the number or label appears first.
- @ref RestaurantReservationSystem::Application::DTOs::ReservationFilterCriteria "ReservationFilterCriteria" describes search and filter parameters in the Application project; it is not a persisted entity.

The constraints and behavior of these models are described in @ref business_logic.
