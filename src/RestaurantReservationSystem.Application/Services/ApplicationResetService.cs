using Microsoft.EntityFrameworkCore;
using RestaurantReservationSystem.Application.Interfaces;
using RestaurantReservationSystem.Infrastructure.Persistence;

namespace RestaurantReservationSystem.Application.Services {

    /// <summary>
    /// Clears persisted application data in a single transaction.
    /// </summary>
    public class ApplicationResetService : IApplicationResetService {

        // FIELDS:
        private readonly IDbContextFactory<AppDbContext> _contextFactory;


        // CONSTRUCTORS:

        /// <summary>
        /// Initializes the service with access to the application database.
        /// </summary>
        /// <param name="contextFactory">The factory that creates database contexts for service operations.</param>
        public ApplicationResetService(IDbContextFactory<AppDbContext> contextFactory) {
            _contextFactory = contextFactory;
        }


        // METHODS:

        /// <inheritdoc/>
        public async Task ResetAsync() {
            await using var context = await _contextFactory.CreateDbContextAsync();
            await using var transaction = await context.Database.BeginTransactionAsync();

            try {
                await context.Reservations.ExecuteDeleteAsync();
                await context.Tables.ExecuteDeleteAsync();
                await context.InitialConfigurations.ExecuteDeleteAsync();

                await transaction.CommitAsync();
            } catch {
                await transaction.RollbackAsync();
                throw;
            }
        }
    }
}