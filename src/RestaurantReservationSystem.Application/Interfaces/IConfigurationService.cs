using RestaurantReservationSystem.Application.OperationResults;
using RestaurantReservationSystem.Core.Models;

namespace RestaurantReservationSystem.Application.Interfaces {

    /// <summary>
    /// Defines operations for reading and creating the initial application configuration.
    /// </summary>
    public interface IConfigurationService {

        /// <summary>
        /// Retrieves the initial application configuration.
        /// </summary>
        /// <returns>A task containing the configuration, or <c>null</c> if it is absent or the database cannot be reached.</returns>
        Task<InitialConfiguration?> GetAsync();

        /// <summary>
        /// Creates the initial application configuration once.
        /// </summary>
        /// <param name="configuration">The field visibility, required field, and table identifier settings to save.</param>
        /// <returns>A task containing the saved configuration, validation errors, or a failure if the configuration already exists.</returns>
        /// <remarks>
        /// At least one customer field and at least one of the table number or label must each be both visible and required.
        /// The table identifier order must be a defined enum value.
        /// The service applies pending migrations before saving the configuration with its fixed identifier.
        /// </remarks>
        /// <exception cref="ArgumentNullException">The configuration is <c>null</c>.</exception>
        Task<OperationResult<InitialConfiguration>> SaveInitialAsync(InitialConfiguration configuration);
    }
}