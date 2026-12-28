using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace RestaurantReservationSystem.Infrastructure.Persistence {

    /// <summary>
    /// Provides a SQLite-backed <see cref="AppDbContext"/> for Entity Framework Core design-time tools.
    /// </summary>
    public class AppDbContextFactory : IDesignTimeDbContextFactory<AppDbContext> {

        /// <summary>
        /// Creates a context configured to use the current user's local SQLite database.
        /// </summary>
        /// <param name="args">The design-time tool arguments, which this factory ignores.</param>
        /// <returns>A new <see cref="AppDbContext"/> configured for SQLite.</returns>
        public AppDbContext CreateDbContext(string[] args) {
            var optionsBuilder = new DbContextOptionsBuilder<AppDbContext>();
            optionsBuilder.UseSqlite(ConnectionStringProvider.GetConnectionString());

            return new AppDbContext(optionsBuilder.Options);
        }
    }
}
