namespace RestaurantReservationSystem.Application.Interfaces {

    /// <summary>
    /// Defines the operation that clears stored application data.
    /// </summary>
    public interface IApplicationResetService {

        /// <summary>
        /// Deletes all reservations, tables, and initial configuration records in one transaction.
        /// </summary>
        /// <returns>A task that completes after the transaction commits.</returns>
        /// <remarks>
        /// A deletion or commit failure triggers a rollback attempt before the failure propagates.
        /// </remarks>
        Task ResetAsync();
    }
}