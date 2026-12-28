using RestaurantReservationSystem.Application.DTOs;
using RestaurantReservationSystem.Application.OperationResults;
using RestaurantReservationSystem.Core.Enums;
using RestaurantReservationSystem.Core.Models;

namespace RestaurantReservationSystem.Application.Interfaces {

    /// <summary>
    /// Defines operations for querying, validating, and managing restaurant reservations.
    /// </summary>
    public interface IReservationService {

        /// <summary>
        /// Retrieves a reservation with its assigned tables.
        /// </summary>
        /// <param name="reservationId">The identifier of the reservation to retrieve.</param>
        /// <returns>A task containing the reservation, or <c>null</c> if it does not exist.</returns>
        Task<Reservation?> GetByIdAsync(int reservationId);

        /// <summary>
        /// Retrieves all reservations for the current local date, including assigned tables.
        /// </summary>
        /// <returns>A task containing the reservations ordered by status group and then by date and time.</returns>
        /// <remarks>
        /// Expected and Late reservations are grouped first, followed by Arrived, Cancelled and NoShow, and any unrecognized statuses.
        /// </remarks>
        Task<IReadOnlyList<Reservation>> GetTodayAsync();

        /// <summary>
        /// Validates reservation filters for selection, including checks against the current local date.
        /// </summary>
        /// <param name="criteria">The filter criteria to validate.</param>
        /// <returns>A task containing success, validation errors, or a failure if configuration is unavailable.</returns>
        /// <remarks>
        /// Specified dates before today are rejected. Table selections and visible zone selections must refer to existing tables and zones.
        /// <see cref="GetFilteredAsync"/> also validates criteria but permits past dates.
        /// </remarks>
        /// <exception cref="ArgumentNullException">The filter criteria argument is <c>null</c>.</exception>
        Task<OperationResult> ValidateFiltersAsync(ReservationFilterCriteria criteria);

        /// <summary>
        /// Retrieves matching reservations with assigned tables, ordered by date and time.
        /// </summary>
        /// <param name="criteria">The date, time, guest count, search, zone, and table criteria to apply.</param>
        /// <returns>A task containing the matching reservations, validation errors, or a failure if configuration is unavailable.</returns>
        /// <remarks>
        /// Specified range bounds are inclusive, and past dates are allowed. Each nonempty semicolon-separated search phrase must match
        /// visible customer information. Each zone or table selection uses its own any-or-all match mode. Hidden zones are ignored.
        /// Search uses case-insensitive prefixes of visible first names, last names, and phone numbers.
        /// When both names are visible, two letter-only tokens can match first and last name prefixes in that order.
        /// </remarks>
        /// <exception cref="ArgumentNullException">The filter criteria argument is <c>null</c>.</exception>
        Task<OperationResult<IReadOnlyList<Reservation>>> GetFilteredAsync(ReservationFilterCriteria criteria);

        /// <summary>
        /// Validates and saves a new reservation with Expected status.
        /// </summary>
        /// <param name="reservation">The reservation details and requested tables to normalize and save.</param>
        /// <returns>A task containing the saved reservation with any capacity warning, validation errors, or a failure if configuration is unavailable.</returns>
        /// <remarks>
        /// A table is unavailable if an Expected, Late, or Arrived reservation uses it on the same date
        /// at or before the requested time.
        /// Exceeding the combined seating capacity produces a warning and still allows the reservation to be saved.
        /// </remarks>
        /// <exception cref="ArgumentNullException">The reservation is <c>null</c>.</exception>
        Task<OperationResult<Reservation>> AddAsync(Reservation reservation);

        /// <summary>
        /// Validates and updates an existing reservation, optionally reopening a Cancelled or NoShow reservation.
        /// </summary>
        /// <param name="reservation">The reservation identifier, replacement details, and requested tables.</param>
        /// <param name="unlockCancelledOrNoShow">Whether to allow editing a Cancelled or NoShow reservation and reset its status to Expected on save.</param>
        /// <returns>A task containing the updated reservation with any capacity warning, validation errors, or an operation failure.</returns>
        /// <remarks>
        /// The reservation being edited is excluded from availability checks.
        /// A table is unavailable if an Expected, Late, or Arrived reservation uses it on the same date at or before the requested time.
        /// Hidden customer fields remain as stored. Exceeding seating capacity produces a warning. A missing reservation, missing
        /// configuration, or a locked reservation without permission to reopen it produces a failure.
        /// </remarks>
        /// <exception cref="ArgumentNullException">The reservation is <c>null</c>.</exception>
        Task<OperationResult<Reservation>> UpdateAsync(Reservation reservation, bool unlockCancelledOrNoShow = false);

        /// <summary>
        /// Deletes an existing reservation regardless of its status.
        /// </summary>
        /// <param name="reservationId">The identifier of the reservation to delete.</param>
        /// <returns>A task containing success or a failure if the reservation does not exist.</returns>
        Task<OperationResult> DeleteAsync(int reservationId);

        /// <summary>
        /// Changes a reservation's status if the transition is allowed.
        /// </summary>
        /// <param name="reservationId">The identifier of the reservation to change.</param>
        /// <param name="status">The requested reservation status.</param>
        /// <returns>A task containing success or a failure if the reservation is missing or the transition is invalid.</returns>
        /// <remarks>
        /// Requesting the current status succeeds without changing it. Expected, Late, and Arrived may change to any defined status.
        /// Cancelled and NoShow may only change to each other through this operation. This operation skips availability checks.
        /// </remarks>
        Task<OperationResult> ChangeStatusAsync(int reservationId, ReservationStatus status);

        /// <summary>
        /// Deletes reservations dated before the current local date, regardless of status.
        /// </summary>
        /// <returns>A task that completes when the deletion is saved or there are no past reservations.</returns>
        Task RemovePastReservationsAsync();
    }
}