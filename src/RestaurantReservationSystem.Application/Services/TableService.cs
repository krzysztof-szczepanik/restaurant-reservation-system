using Microsoft.EntityFrameworkCore;
using RestaurantReservationSystem.Application.Interfaces;
using RestaurantReservationSystem.Application.OperationResults;
using RestaurantReservationSystem.Core.Models;
using RestaurantReservationSystem.Infrastructure.Persistence;
using System.Text.RegularExpressions;

namespace RestaurantReservationSystem.Application.Services {

    /// <summary>
    /// Manages stored restaurant tables and enforces configuration-dependent validation and deletion rules.
    /// </summary>
    public class TableService : ITableService {

        // FIELDS:
        private readonly IDbContextFactory<AppDbContext> _contextFactory;
        private readonly IConfigurationService _configurationService;


        // CONSTRUCTORS:

        /// <summary>
        /// Initializes the service with access to tables and their field configuration.
        /// </summary>
        /// <param name="contextFactory">The factory that creates database contexts for service operations.</param>
        /// <param name="configurationService">The service that supplies the initial configuration.</param>
        public TableService(IDbContextFactory<AppDbContext> contextFactory, IConfigurationService configurationService) {
            _contextFactory = contextFactory;
            _configurationService = configurationService;
        }


        // METHODS:

        /// <inheritdoc/>
        public async Task<IReadOnlyList<Table>> GetAllAsync() {
            await using var context = await _contextFactory.CreateDbContextAsync();

            return await context.Tables
                .AsNoTracking()
                .ToListAsync();
        }

        /// <inheritdoc/>
        public async Task<Table?> GetByIdAsync(int tableId) {
            await using var context = await _contextFactory.CreateDbContextAsync();

            return await context.Tables
                .AsNoTracking()
                .FirstOrDefaultAsync(t => t.Id == tableId);
        }

        /// <inheritdoc/>
        public async Task<OperationResult<Table>> AddAsync(Table table) {
            ArgumentNullException.ThrowIfNull(table);

            var config = await _configurationService.GetAsync();

            if (config is null) {
                return OperationResult<Table>.Failure(OperationErrorCode.ConfigurationNotFound, "Initial configuration was not found.");
            }

            NormalizeTable(table, config);

            // Clear hidden fields:
            if (!config.TableNumberVisible) table.Number = null;
            if (!config.TableLabelVisible) table.Label = null;
            if (!config.TableZoneVisible) table.Zone = null;

            var validationErrors = ValidateTable(table, config);

            if (validationErrors.Any()) {
                return OperationResult<Table>.Validation(validationErrors);
            }

            await using var context = await _contextFactory.CreateDbContextAsync();

            if (!await IsTableUniqueAsync(context, table, config)) {
                return OperationResult<Table>.Validation([ new ValidationError("TableIdentifier", "A table with the same identifier already exists.") ]);
            }

            context.Tables.Add(table);
            await context.SaveChangesAsync();

            return OperationResult<Table>.Success(table);
        }

        /// <inheritdoc/>
        public async Task<OperationResult<Table>> UpdateAsync(Table table) {
            ArgumentNullException.ThrowIfNull(table);

            await using var context = await _contextFactory.CreateDbContextAsync();

            var existingTable = await context.Tables.FindAsync(table.Id);

            if (existingTable is null) {
                return OperationResult<Table>.Failure(OperationErrorCode.TableNotFound, "Table was not found.");
            }

            var config = await _configurationService.GetAsync();

            if (config is null) {
                return OperationResult<Table>.Failure(OperationErrorCode.ConfigurationNotFound, "Initial configuration was not found.");
            }

            NormalizeTable(table, config);

            var validationErrors = ValidateTable(table, config);

            if (validationErrors.Any()) {
                return OperationResult<Table>.Validation(validationErrors);
            }

            if (!await IsTableUniqueAsync(context, table, config)) {
                return OperationResult<Table>.Validation([ new ValidationError("TableIdentifier", "A table with the same identifier already exists.") ]);
            }

            if (config.TableNumberVisible) existingTable.Number = table.Number;
            if (config.TableLabelVisible) existingTable.Label = table.Label;
            if (config.TableZoneVisible) existingTable.Zone = table.Zone;
            existingTable.Seats = table.Seats;

            await context.SaveChangesAsync();

            return OperationResult<Table>.Success(existingTable);
        }

        /// <inheritdoc/>
        public async Task<OperationResult> DeleteAsync(int tableId) {
            await using var context = await _contextFactory.CreateDbContextAsync();

            var table = await context.Tables.FindAsync(tableId);

            if (table is null) {
                return OperationResult.Failure(OperationErrorCode.TableNotFound, "Table was not found.");
            }

            var hasReservations = await context.Reservations
                .AnyAsync(r => r.Tables.Any(t => t.Id == tableId));

            if (hasReservations) {
                return OperationResult.Failure(OperationErrorCode.TableHasReservations, "Cannot delete a table associated with reservations.");
            }

            context.Tables.Remove(table);
            await context.SaveChangesAsync();

            return OperationResult.Success();
        }


        // HELPER METHODS:

        /// <summary>
        /// Normalizes visible labels and zones in place.
        /// </summary>
        /// <param name="table">The table whose visible label and zone are to be normalized.</param>
        /// <param name="config">The configuration that controls field visibility and validation.</param>
        /// <remarks>
        /// Trims labels and converts them to invariant uppercase. Trims zones and collapses whitespace runs to single spaces.
        /// Blank labels and zones become <c>null</c>, as does the zone text <c>No zone</c> regardless of case.
        /// </remarks>
        private void NormalizeTable(Table table, InitialConfiguration config) {

            // Label:
            if (config.TableLabelVisible) {
                if (!string.IsNullOrWhiteSpace(table.Label)) {
                    table.Label = table.Label.Trim().ToUpperInvariant();
                } else {
                    table.Label = null;
                }
            }

            // Zone:
            if (config.TableZoneVisible) {
                if (!string.IsNullOrWhiteSpace(table.Zone)) {
                    var zone = table.Zone.Trim();
                    zone = Regex.Replace(zone, @"\s+", " ");

                    if (zone.Equals("No zone", StringComparison.OrdinalIgnoreCase)) {
                        table.Zone = null;
                    } else {
                        table.Zone = zone;
                    }
                } else {
                    table.Zone = null;
                }
            }
        }

        /// <summary>
        /// Checks positive seating capacity, visible field requirements, and the formats of visible numbers and labels.
        /// </summary>
        /// <param name="table">The normalized table details to validate.</param>
        /// <param name="config">The configuration that controls field visibility and validation.</param>
        /// <returns>The table validation errors, or an empty list when all checks pass.</returns>
        /// <remarks>
        /// A supplied visible number must be positive, and a supplied visible label must consist of ASCII letters.
        /// A visible zone is checked for presence when required.
        /// </remarks>
        private List<ValidationError> ValidateTable(Table table, InitialConfiguration config) {
            var errors = new List<ValidationError>();

            // Seats:
            if (table.Seats <= 0) {
                errors.Add(new ValidationError(nameof(table.Seats), "The number of seats must be a positive integer."));
            }

            // Number:
            if (config.TableNumberVisible) {
                if (config.TableNumberRequired && table.Number is null) {
                    errors.Add(new ValidationError(nameof(table.Number), "Table number is required."));
                }

                if (table.Number is <= 0) {
                    errors.Add(new ValidationError(nameof(table.Number), "Table number must be a positive integer."));
                }
            }

            // Label:
            if (config.TableLabelVisible) {
                if (config.TableLabelRequired && string.IsNullOrEmpty(table.Label)) {
                    errors.Add(new ValidationError(nameof(table.Label), "Table label is required."));
                }

                if (!string.IsNullOrEmpty(table.Label) &&
                    !Regex.IsMatch(table.Label, @"^[A-Za-z]+$")) {

                    errors.Add(new ValidationError(nameof(table.Label), "Table label may contain only Latin letters."));
                }
            }

            // Zone:
            if (config.TableZoneVisible) {
                if (config.TableZoneRequired && string.IsNullOrEmpty(table.Zone)) {
                    errors.Add(new ValidationError(nameof(table.Zone), "Table zone is required."));
                }
            }

            return errors;
        }

        /// <summary>
        /// Checks whether another table shares the same combination of visible number, label, and zone.
        /// </summary>
        /// <param name="context">The database context used to read existing tables.</param>
        /// <param name="table">The candidate table, whose own identifier is excluded from comparison.</param>
        /// <param name="config">The configuration that controls field visibility and validation.</param>
        /// <returns>A task containing <c>true</c> when no other table matches all visible identifier fields.</returns>
        /// <remarks>
        /// Label and zone comparisons ignore case. Hidden fields do not affect the comparison.
        /// </remarks>
        private async Task<bool> IsTableUniqueAsync(AppDbContext context, Table table, InitialConfiguration config) {
            var otherTables = await context.Tables
                .AsNoTracking()
                .Where(t => t.Id != table.Id)
                .ToListAsync();

            foreach (var existing in otherTables) {
                bool numberMatches = !config.TableNumberVisible || existing.Number == table.Number;
                bool labelMatches = !config.TableLabelVisible || string.Equals(existing.Label, table.Label, StringComparison.OrdinalIgnoreCase);
                bool zoneMatches = !config.TableZoneVisible || string.Equals(existing.Zone, table.Zone, StringComparison.OrdinalIgnoreCase);

                if (numberMatches && labelMatches && zoneMatches) {
                    return false;
                }
            }

            return true;
        }
    }
}