namespace RestaurantReservationSystem.Application.DTOs {

    /// <summary>
    /// Defines whether a reservation filter tests an exact value or a range.
    /// </summary>
    public enum FilterValueMode {
        Exact,
        Range
    }

    /// <summary>
    /// Defines whether a reservation must match any or all selected zones or tables.
    /// </summary>
    public enum FilterMatchMode {
        Or,
        And
    }

    /// <summary>
    /// Represents an exact value or an inclusive range whose bounds may be omitted.
    /// </summary>
    /// <typeparam name="T">The value type to filter.</typeparam>
    public sealed class ValueFilter<T> where T : struct {
        public FilterValueMode Mode { get; init; } = FilterValueMode.Exact;
        public T? Exact { get; init; }
        public T? From { get; init; }
        public T? To { get; init; }
    }

    /// <summary>
    /// Combines customer search text, guest count, date, time, zone, and table criteria for querying reservations.
    /// </summary>
    public sealed class ReservationFilterCriteria {
        public string? SearchText { get; init; }
        public ValueFilter<int> Guests { get; init; } = new();
        public ValueFilter<DateOnly> Date { get; init; } = new();
        public ValueFilter<TimeOnly> Time { get; init; } = new();
        public IReadOnlyList<string?> Zones { get; init; } = [];
        public FilterMatchMode ZoneMatchMode { get; init; } = FilterMatchMode.Or;
        public IReadOnlyList<int> TableIds { get; init; } = [];
        public FilterMatchMode TableMatchMode { get; init; } = FilterMatchMode.Or;
    }
}