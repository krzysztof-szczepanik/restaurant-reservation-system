using Microsoft.EntityFrameworkCore;
using RestaurantReservationSystem.Core.Models;

namespace RestaurantReservationSystem.Infrastructure.Persistence {

    /// <summary>
    /// Manages Entity Framework Core persistence for reservations, tables, and application configuration.
    /// </summary>
    public class AppDbContext : DbContext {

        // CONSTRUCTORS:

        /// <summary>
        /// Initializes a new instance of the <see cref="AppDbContext"/> class.
        /// </summary>
        /// <param name="options">The Entity Framework Core options for the context.</param>
        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }


        // DB SETS:
        public DbSet<InitialConfiguration> InitialConfigurations => Set<InitialConfiguration>();
        public DbSet<Reservation> Reservations => Set<Reservation>();
        public DbSet<Table> Tables => Set<Table>();


        // METHODS:

        /// <summary>
        /// Configures the many-to-many relationship between reservations and tables through the <c>ReservationTables</c> join table.
        /// </summary>
        /// <param name="modelBuilder">The builder for the Entity Framework Core model.</param>
        /// <remarks>
        /// Stores reservation statuses and table identifier orders as strings and requires an explicit key for the initial configuration entity.
        /// </remarks>
        protected override void OnModelCreating(ModelBuilder modelBuilder) {
            base.OnModelCreating(modelBuilder);

            modelBuilder.Entity<Reservation>()
                .HasMany(r => r.Tables)
                .WithMany(t => t.Reservations)
                .UsingEntity(j => j.ToTable("ReservationTables"));

            modelBuilder.Entity<Reservation>()
                .Property(r => r.Status)
                .HasConversion<string>();

            modelBuilder.Entity<InitialConfiguration>()
                .Property(c => c.TableIdentifierOrder)
                .HasConversion<string>();

            modelBuilder.Entity<InitialConfiguration>()
                .Property(c => c.Id)
                .ValueGeneratedNever();
        }
    }
}