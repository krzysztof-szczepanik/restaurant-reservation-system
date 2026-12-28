using RestaurantReservationSystem.Application.OperationResults;
using RestaurantReservationSystem.Core.Models;

namespace RestaurantReservationSystem.Application.Interfaces {

    /// <summary>
    /// Defines operations for managing reservable tables.
    /// </summary>
    public interface ITableService {

        /// <summary>
        /// Retrieves all tables.
        /// </summary>
        /// <returns>A task containing the list of tables.</returns>
        Task<IReadOnlyList<Table>> GetAllAsync();

        /// <summary>
        /// Retrieves a table by its identifier.
        /// </summary>
        /// <param name="tableId">The identifier of the table to retrieve.</param>
        /// <returns>A task containing the table, or <c>null</c> if it does not exist.</returns>
        Task<Table?> GetByIdAsync(int tableId);

        /// <summary>
        /// Validates and adds a table under the initial configuration.
        /// </summary>
        /// <param name="table">The table details to normalize and save.</param>
        /// <returns>A task containing the saved table, validation errors, or a failure if configuration is unavailable.</returns>
        /// <remarks>
        /// Clears hidden identifier fields before saving. Uniqueness uses the combination of visible number, label, and zone fields. Label and zone comparisons ignore case.
        /// </remarks>
        /// <exception cref="ArgumentNullException">The table is <c>null</c>.</exception>
        Task<OperationResult<Table>> AddAsync(Table table);

        /// <summary>
        /// Validates and updates an existing table under the initial configuration.
        /// </summary>
        /// <param name="table">The table identifier and replacement details.</param>
        /// <returns>A task containing the updated table, validation errors, or a failure if the table or configuration is unavailable.</returns>
        /// <remarks>
        /// Preserves hidden identifier fields. Uniqueness uses the combination of visible number, label, and zone fields. Label and zone comparisons ignore case.
        /// </remarks>
        /// <exception cref="ArgumentNullException">The table is <c>null</c>.</exception>
        Task<OperationResult<Table>> UpdateAsync(Table table);

        /// <summary>
        /// Deletes a table if it has no associated reservations.
        /// </summary>
        /// <param name="tableId">The identifier of the table to delete.</param>
        /// <returns>A task containing success or a failure if the table is missing or has reservations.</returns>
        /// <remarks>
        /// Any associated reservation prevents deletion, regardless of its date or status.
        /// </remarks>
        Task<OperationResult> DeleteAsync(int tableId);
    }
}