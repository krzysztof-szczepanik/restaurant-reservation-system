using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using RestaurantReservationSystem.Application.Interfaces;
using RestaurantReservationSystem.Application.Services;
using RestaurantReservationSystem.Infrastructure.Persistence;
using System.IO;
using System.Windows;
using System.Windows.Controls;

namespace RestaurantReservationSystem.UI {

    /// <summary>
    /// Configures application-wide services and prepares the local SQLite database during WPF startup.
    /// </summary>
    public partial class App : System.Windows.Application {

        // FIELDS:
        public static IServiceProvider ServiceProvider { get; private set; } = null!;


        // METHODS:

        /// <summary>
        /// Obtains the SQLite connection string and registers the database context factory and scoped services for configuration,
        /// tables, reservations, and reset.
        /// </summary>
        /// <param name="e">The WPF startup event data.</param>
        /// <remarks>
        /// Applies pending migrations when the database file exists. A connection-string or database initialization failure
        /// shows an error and shuts down with exit code <c>-1</c>. On success, registers a global handler that clears and
        /// refocuses the templated text box when its <c>ClearSearchButton</c> is clicked.
        /// </remarks>
        protected override void OnStartup(StartupEventArgs e) {
            string connectionString;

            try {
                connectionString = ConnectionStringProvider.GetConnectionString();
            } catch (Exception ex) {
                MessageBox.Show(
                    $"Failed to initialize the database.\n\n{ex.Message}",
                    "Database Error",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);

                Shutdown(-1);
                return;
            }

            var services = new ServiceCollection();

            // Database:
            services.AddDbContextFactory<AppDbContext>(options => options.UseSqlite(connectionString));

            // Services:
            services.AddScoped<IConfigurationService, ConfigurationService>();
            services.AddScoped<ITableService, TableService>();
            services.AddScoped<IReservationService, ReservationService>();
            services.AddScoped<IApplicationResetService, ApplicationResetService>();

            ServiceProvider = services.BuildServiceProvider();

            try {
                using var scope = ServiceProvider.CreateScope();
                var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();

                var databasePath = dbContext.Database.GetDbConnection().DataSource;

                if (File.Exists(databasePath)) {
                    dbContext.Database.Migrate();
                }
            } catch (Exception ex) {
                MessageBox.Show(
                    $"Failed to initialize the database.\n\n{ex.Message}",
                    "Database Initialization Error",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);

                Shutdown(-1);
                return;
            }
            EventManager.RegisterClassHandler(
                typeof(Button),
                Button.ClickEvent,
                new RoutedEventHandler((sender, _) => {
                    if (sender is Button { Name: "ClearSearchButton", TemplatedParent: TextBox textBox }) {
                        textBox.Clear();
                        textBox.Focus();
                    }
                }));
            base.OnStartup(e);
        }
    }
}