using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using RestaurantReservationSystem.Infrastructure.Persistence;

namespace RestaurantReservationSystem.Tests.Fixtures {

    /// <summary>
    /// Provides each test instance with a migrated in-memory SQLite database.
    /// </summary>
    /// <remarks>
    /// The fixture keeps a single SQLite connection open so its primary context and factory-created contexts share the same database.
    /// </remarks>
    public abstract class DatabaseTestBase : IDisposable {

        // FIELDS:
        private readonly SqliteConnection _connection;
        protected readonly AppDbContext _context;
        protected readonly IDbContextFactory<AppDbContext> _contextFactory;


        // CONSTRUCTORS:

        /// <summary>
        /// Opens the in-memory SQLite connection, configures the context factory to use it, and applies migrations through the primary context.
        /// </summary>
        protected DatabaseTestBase() {
            _connection = new SqliteConnection("DataSource=:memory:");
            _connection.Open();

            var options = new DbContextOptionsBuilder<AppDbContext>()
                .UseSqlite(_connection)
                .Options;

            _contextFactory = new TestDbContextFactory(options);
            _context = _contextFactory.CreateDbContext();

            _context.Database.Migrate();
        }


        // METHODS:

        /// <summary>
        /// Disposes the primary context, then disposes the shared connection that keeps the in-memory database alive.
        /// </summary>
        public void Dispose() {
            _context.Dispose();
            _connection.Dispose();
            GC.SuppressFinalize(this);
        }


        // HELPER CLASSES:

        /// <summary>
        /// Creates separate <see cref="AppDbContext"/> instances that share the fixture's open SQLite connection.
        /// </summary>
        private sealed class TestDbContextFactory : IDbContextFactory<AppDbContext> {

            private readonly DbContextOptions<AppDbContext> _options;

            /// <summary>
            /// Stores the context options for reuse across the fixture's contexts.
            /// </summary>
            /// <param name="options">The options configured with the fixture's open SQLite connection.</param>
            public TestDbContextFactory(DbContextOptions<AppDbContext> options) {
                _options = options;
            }

            /// <summary>
            /// Creates a new context using the options for the shared in-memory database.
            /// </summary>
            /// <returns>A new <see cref="AppDbContext"/> that the caller is responsible for disposing.</returns>
            public AppDbContext CreateDbContext() {
                return new AppDbContext(_options);
            }
        }
    }
}