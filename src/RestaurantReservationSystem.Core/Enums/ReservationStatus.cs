namespace RestaurantReservationSystem.Core.Enums {

    /// <summary>
    /// Defines the statuses used to track guest arrival, cancellation, and no-shows for a reservation.
    /// </summary>
    public enum ReservationStatus {
        Expected,
        Late,
        Arrived,
        Cancelled,
        NoShow
    }
}