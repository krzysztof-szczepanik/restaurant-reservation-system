# Business Logic {#business_logic}

The Application project enforces business rules independently of the user interface. The UI provides validation feedback, while the final decision is made by application services.

<br>

## Initial configuration

- At least one customer field (first name, last name, or phone number) must be visible and required.
- At least one table identifier field (number or label) must be visible and required.
- A valid table identifier order must be selected.

The configuration is saved once. Hidden fields do not participate in required-field validation.

<br>

## Tables

- Seating capacity must be positive; a visible table number must also be positive when supplied.
- Visible labels contain ASCII letters and are normalized to uppercase. Zones are normalized, with blank values and the "No zone" placeholder treated as absent.
- The combination of visible number, label, and zone must be unique. Text comparisons ignore case.
- A table cannot be deleted while any reservation references it, regardless of its date or status.

<br>

## Reservations

A reservation must have a date and time no earlier than the current local minute, a positive guest count, and at least one valid, distinct table. Visible customer fields follow the configured requirements; supplied names accept Latin letters (with interior single hyphens permitted in surnames), and phone numbers must contain nine digits after spaces are removed.

<br>

### Table availability

A requested table is unavailable if another reservation on the **same date**:

- uses that table;
- has a start time earlier than or equal to the requested time;
- has status Expected, Late, or Arrived.

The reservation being edited is excluded. Cancelled and NoShow reservations do not block availability.

@note Availability is based on start times, not reservation durations. A later reservation on the same day does not block an earlier requested start time.

Exceeding the combined seating capacity of selected tables produces a warning rather than rejecting the booking.

<br>

### Status transitions

@image html reservation-status.svg "Allowed reservation status transitions."

New reservations start as Expected. Active reservations may transition to any defined status. Cancelled and NoShow reservations can transition directly only between those two locked statuses.

Reactivation requires the explicit unlock flow and a successful update, including availability and field validation. The status then returns to Expected.

<br>

## Search and filtering

- Search uses case-insensitive prefixes of visible customer fields. Semicolon-separated phrases must all match.
- Date, time, and guest-count filters support exact values and inclusive ranges.
- Zones and tables support independent OR (any) and AND (all) matching modes.
- Filter groups are combined with AND; hidden zones are ignored.

The Today view displays current-day reservations ordered by status and time. The reservation register is ordered primarily by date and time.

<br>

## Data removal

Past reservations can be removed through the service operation, but the current application does not invoke it automatically.

Application reset removes reservations, tables, and configuration in a single transaction. After success, the UI returns to initial setup.
