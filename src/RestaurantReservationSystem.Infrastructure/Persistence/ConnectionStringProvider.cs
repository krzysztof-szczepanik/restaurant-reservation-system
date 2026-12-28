namespace RestaurantReservationSystem.Infrastructure.Persistence {

    /// <summary>
    /// Provides the SQLite connection string for the current user's local application data directory.
    /// </summary>
    public static class ConnectionStringProvider {

        /// <summary>
        /// Builds the SQLite connection string and creates the application's data directory if it is missing.
        /// </summary>
        /// <returns>The connection string for the <c>restaurant.db</c> database in the application's data directory.</returns>
        /// <exception cref="System.UnauthorizedAccessException">The caller lacks permission to create the directory.</exception>
        /// <exception cref="System.IO.IOException">The directory path already refers to a file or another I/O error prevents directory creation.</exception>
        public static string GetConnectionString() {
            string localAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            string directoryPath = Path.Combine(localAppData, "RestaurantReservationSystem");

            if (!Directory.Exists(directoryPath)) {
                Directory.CreateDirectory(directoryPath);
            }

            string dbPath = Path.Combine(directoryPath, "restaurant.db");
            return $"Data Source={dbPath}";
        }
    }
}