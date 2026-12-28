namespace RestaurantReservationSystem.Application.OperationResults {

    /// <summary>
    /// Identifies why an operation failed independently of field validation.
    /// </summary>
    public enum OperationErrorCode {
        TableHasReservations,
        ReservationNotFound,
        TableNotFound,
        InvalidStatusTransition,
        ConfigurationAlreadyExists,
        ConfigurationNotFound
    }
}