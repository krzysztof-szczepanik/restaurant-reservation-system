using Microsoft.EntityFrameworkCore;
using RestaurantReservationSystem.Application.DTOs;
using RestaurantReservationSystem.Application.Interfaces;
using RestaurantReservationSystem.Application.OperationResults;
using RestaurantReservationSystem.Core.Enums;
using RestaurantReservationSystem.Core.Models;
using RestaurantReservationSystem.Infrastructure.Persistence;
using System.Text.RegularExpressions;

namespace RestaurantReservationSystem.Application.Services {

    /// <summary>
    /// Manages reservation queries, validation, table assignment, and status changes.
    /// </summary>
    public class ReservationService : IReservationService {

        // FIELDS:
        private readonly IDbContextFactory<AppDbContext> _contextFactory;
        private readonly IConfigurationService _configurationService;


        // CONSTRUCTORS:
        /// <summary>
        /// Initializes the service with access to reservations and their field configuration.
        /// </summary>
        /// <param name="contextFactory">The factory that creates database contexts for service operations.</param>
        /// <param name="configurationService">The service that supplies the initial configuration.</param>
        public ReservationService(IDbContextFactory<AppDbContext> contextFactory, IConfigurationService configurationService) {
            _contextFactory = contextFactory;
            _configurationService = configurationService;
        }


        // METHODS:
        /// <inheritdoc/>
        public async Task<Reservation?> GetByIdAsync(int reservationId) {
            await using var context = await _contextFactory.CreateDbContextAsync();

            return await context.Reservations
                .AsNoTracking()
                .Include(r => r.Tables)
                .FirstOrDefaultAsync(r => r.Id == reservationId);
        }

        /// <inheritdoc/>
        public async Task<IReadOnlyList<Reservation>> GetTodayAsync() {
            var today = DateOnly.FromDateTime(DateTime.Now);
            var config = await _configurationService.GetAsync();

            await using var context = await _contextFactory.CreateDbContextAsync();

            var reservations = await context.Reservations
                .AsNoTracking()
                .Include(r => r.Tables)
                .Where(r => r.Date == today)
                .ToListAsync();

            return SortReservations(reservations, config, true);
        }

        /// <inheritdoc/>
        public async Task<OperationResult> ValidateFiltersAsync(ReservationFilterCriteria criteria) {
            ArgumentNullException.ThrowIfNull(criteria);

            var errors = ValidateFilterCriteria(criteria, true);

            if (errors.Count > 0) {
                return OperationResult.Validation(errors);
            }

            var config = await _configurationService.GetAsync();

            if (config is null) {
                return OperationResult.Failure(OperationErrorCode.ConfigurationNotFound, "Initial configuration was not found.");
            }

            var selectionErrors = await ValidateFilterSelectionsAsync(criteria, config);

            if (selectionErrors.Count > 0) {
                return OperationResult.Validation(selectionErrors);
            }

            return OperationResult.Success();
        }

        /// <inheritdoc/>
        public async Task<OperationResult<IReadOnlyList<Reservation>>> GetFilteredAsync(ReservationFilterCriteria criteria) {
            ArgumentNullException.ThrowIfNull(criteria);

            var errors = ValidateFilterCriteria(criteria, false);

            if (errors.Count > 0) {
                return OperationResult<IReadOnlyList<Reservation>>.Validation(errors);
            }

            var config = await _configurationService.GetAsync();

            if (config is null) {
                return OperationResult<IReadOnlyList<Reservation>>.Failure(OperationErrorCode.ConfigurationNotFound, "Initial configuration was not found.");
            }

            var selectionErrors = await ValidateFilterSelectionsAsync(criteria, config);

            if (selectionErrors.Count > 0) {
                return OperationResult<IReadOnlyList<Reservation>>.Validation(selectionErrors);
            }

            var selectedZones = config.TableZoneVisible ? criteria.Zones
                    .Select(NormalizeZone)
                    .Distinct(StringComparer.OrdinalIgnoreCase)
                    .ToList() : [];

            var selectedTableIds = criteria.TableIds
                .Distinct()
                .ToList();

            await using var searchContext = await _contextFactory.CreateDbContextAsync();

            var query = searchContext.Reservations
                .AsNoTracking()
                .Include(r => r.Tables)
                .AsQueryable();

            // Date:
            if (criteria.Date.Mode == FilterValueMode.Exact) {
                if (criteria.Date.Exact.HasValue) {
                    query = query.Where(r => r.Date == criteria.Date.Exact.Value);
                }
            } else {
                if (criteria.Date.From.HasValue) {
                    query = query.Where(r => r.Date >= criteria.Date.From.Value);
                }

                if (criteria.Date.To.HasValue) {
                    query = query.Where(r => r.Date <= criteria.Date.To.Value);
                }
            }

            // Time:
            if (criteria.Time.Mode == FilterValueMode.Exact) {
                if (criteria.Time.Exact.HasValue) {
                    query = query.Where(r => r.Time == criteria.Time.Exact.Value);
                }
            } else {
                if (criteria.Time.From.HasValue) {
                    query = query.Where(r => r.Time >= criteria.Time.From.Value);
                }

                if (criteria.Time.To.HasValue) {
                    query = query.Where(r => r.Time <= criteria.Time.To.Value);
                }
            }

            // Guests:
            if (criteria.Guests.Mode == FilterValueMode.Exact) {
                if (criteria.Guests.Exact.HasValue) {
                    query = query.Where(r => r.Guests == criteria.Guests.Exact.Value);
                }
            } else {
                if (criteria.Guests.From.HasValue) {
                    query = query.Where(r => r.Guests >= criteria.Guests.From.Value);
                }

                if (criteria.Guests.To.HasValue) {
                    query = query.Where(r => r.Guests <= criteria.Guests.To.Value);
                }
            }

            var reservations = await query.ToListAsync();

            // Search:
            var phrases = (criteria.SearchText ?? "").Split(';', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);

            if (phrases.Length > 0) {
                reservations = reservations
                    .Where(r => phrases.All(p => MatchesSearch(r, p, config)))
                    .ToList();
            }

            // Zones:
            if (selectedZones.Count > 0) {
                reservations = reservations
                    .Where(r => {
                        var reservationZones = r.Tables
                            .Select(t => NormalizeZone(t.Zone))
                            .ToHashSet(StringComparer.OrdinalIgnoreCase);

                        return criteria.ZoneMatchMode == FilterMatchMode.And ? selectedZones.All(reservationZones.Contains) : selectedZones.Any(reservationZones.Contains);
                    })
                    .ToList();
            }

            // Tables:
            if (selectedTableIds.Count > 0) {
                reservations = reservations
                    .Where(r => {
                        var reservationTableIds = r.Tables
                            .Select(t => t.Id)
                            .ToHashSet();

                        return criteria.TableMatchMode == FilterMatchMode.And ? selectedTableIds.All(reservationTableIds.Contains) : selectedTableIds.Any(reservationTableIds.Contains);
                    })
                    .ToList();
            }

            var sorted = SortReservations(reservations, config, false);

            return OperationResult<IReadOnlyList<Reservation>>.Success(sorted);
        }

        /// <inheritdoc/>
        public async Task<OperationResult<Reservation>> AddAsync(Reservation reservation) {
            ArgumentNullException.ThrowIfNull(reservation);

            var config = await _configurationService.GetAsync();

            if (config is null) {
                return OperationResult<Reservation>.Failure(OperationErrorCode.ConfigurationNotFound, "Initial configuration was not found.");
            }

            NormalizeReservation(reservation, config);

            var validationErrors = ValidateReservationData(reservation, config);

            if (validationErrors.Count > 0) {
                return OperationResult<Reservation>.Validation(validationErrors);
            }

            await using var context = await _contextFactory.CreateDbContextAsync();

            var tablesResult = await GetAssignedTablesAsync(context, reservation);

            if (tablesResult.Errors.Count > 0) {
                return OperationResult<Reservation>.Validation(tablesResult.Errors);
            }

            var availabilityErrors = await CheckTableAvailabilityAsync(context, reservation.Date, reservation.Time, tablesResult.Tables);

            if (availabilityErrors.Count > 0) {
                return OperationResult<Reservation>.Validation(availabilityErrors);
            }

            var warnings = GetCapacityWarnings(reservation.Guests, tablesResult.Tables);

            reservation.Id = 0;
            reservation.CreatedAt = DateTime.Now;
            reservation.Status = ReservationStatus.Expected;
            reservation.Tables = tablesResult.Tables;

            context.Reservations.Add(reservation);
            await context.SaveChangesAsync();

            return OperationResult<Reservation>.Success(reservation, warnings);
        }

        /// <inheritdoc/>
        public async Task<OperationResult<Reservation>> UpdateAsync(Reservation reservation, bool unlockCancelledOrNoShow = false) {
            ArgumentNullException.ThrowIfNull(reservation);

            await using var context = await _contextFactory.CreateDbContextAsync();

            var existingReservation = await context.Reservations
                .Include(r => r.Tables)
                .FirstOrDefaultAsync(r => r.Id == reservation.Id);

            if (existingReservation is null) {
                return OperationResult<Reservation>.Failure(OperationErrorCode.ReservationNotFound, "Reservation was not found.");
            }

            var isLocked = existingReservation.Status is ReservationStatus.Cancelled or ReservationStatus.NoShow;

            if (isLocked && !unlockCancelledOrNoShow) {
                return OperationResult<Reservation>.Failure(OperationErrorCode.InvalidStatusTransition, "This reservation must be unlocked before editing.");
            }

            var config = await _configurationService.GetAsync();

            if (config is null) {
                return OperationResult<Reservation>.Failure(OperationErrorCode.ConfigurationNotFound, "Initial configuration was not found.");
            }

            NormalizeReservation(reservation, config);

            var validationErrors = ValidateReservationData(reservation, config);

            if (validationErrors.Count > 0) {
                return OperationResult<Reservation>.Validation(validationErrors);
            }

            var tablesResult = await GetAssignedTablesAsync(context, reservation);

            if (tablesResult.Errors.Count > 0) {
                return OperationResult<Reservation>.Validation(tablesResult.Errors);
            }

            var availabilityErrors = await CheckTableAvailabilityAsync(context, reservation.Date, reservation.Time, tablesResult.Tables, existingReservation.Id);

            if (availabilityErrors.Count > 0) {
                return OperationResult<Reservation>.Validation(availabilityErrors);
            }

            var warnings = GetCapacityWarnings(reservation.Guests, tablesResult.Tables);

            existingReservation.Date = reservation.Date;
            existingReservation.Time = reservation.Time;
            existingReservation.Guests = reservation.Guests;
            existingReservation.Note = reservation.Note;

            if (config.FirstNameVisible) existingReservation.FirstName = reservation.FirstName;
            if (config.LastNameVisible) existingReservation.LastName = reservation.LastName;
            if (config.PhoneNumberVisible) existingReservation.PhoneNumber = reservation.PhoneNumber;
            existingReservation.Tables = tablesResult.Tables;

            if (isLocked) {
                existingReservation.Status = ReservationStatus.Expected;
            }

            await context.SaveChangesAsync();

            return OperationResult<Reservation>.Success(existingReservation, warnings);
        }

        /// <inheritdoc/>
        public async Task<OperationResult> DeleteAsync(int reservationId) {
            await using var context = await _contextFactory.CreateDbContextAsync();

            var reservation = await context.Reservations.FindAsync(reservationId);

            if (reservation is null) {
                return OperationResult.Failure(OperationErrorCode.ReservationNotFound, "Reservation was not found.");
            }

            context.Reservations.Remove(reservation);
            await context.SaveChangesAsync();

            return OperationResult.Success();
        }

        /// <inheritdoc/>
        public async Task<OperationResult> ChangeStatusAsync(int reservationId, ReservationStatus status) {
            await using var context = await _contextFactory.CreateDbContextAsync();

            var reservation = await context.Reservations.FindAsync(reservationId);

            if (reservation is null) {
                return OperationResult.Failure(OperationErrorCode.ReservationNotFound, "Reservation was not found.");
            }

            if (reservation.Status == status) {
                return OperationResult.Success();
            }

            bool currentIsActive = reservation.Status is ReservationStatus.Expected or ReservationStatus.Late or ReservationStatus.Arrived;
            bool newIsActive = status is ReservationStatus.Expected or ReservationStatus.Late or ReservationStatus.Arrived;
            bool currentIsInactive = reservation.Status is ReservationStatus.Cancelled or ReservationStatus.NoShow;
            bool newIsInactive = status is ReservationStatus.Cancelled or ReservationStatus.NoShow;
            bool isValidTransition = (currentIsActive && (newIsActive || newIsInactive)) || (currentIsInactive && newIsInactive);

            if (!isValidTransition) {
                return OperationResult.Failure(OperationErrorCode.InvalidStatusTransition, "Invalid reservation status transition.");
            }

            reservation.Status = status;
            await context.SaveChangesAsync();

            return OperationResult.Success();
        }

        /// <inheritdoc/>
        public async Task RemovePastReservationsAsync() {
            await using var context = await _contextFactory.CreateDbContextAsync();

            var today = DateOnly.FromDateTime(DateTime.Now);

            var pastReservations = await context.Reservations
                .Where(r => r.Date < today)
                .ToListAsync();

            if (pastReservations.Count == 0) {
                return;
            }

            context.Reservations.RemoveRange(pastReservations);
            await context.SaveChangesAsync();
        }


        // HELPER METHODS:

        /// <summary>
        /// Normalizes customer information and the note in place before validation.
        /// </summary>
        /// <param name="reservation">The reservation whose customer information and note are to be normalized.</param>
        /// <param name="config">The configuration that controls field visibility and validation.</param>
        /// <remarks>
        /// Clears hidden customer fields on the supplied instance. Trims visible names and the note, converts blank values to <c>null</c>,
        /// and removes literal spaces from a nonblank visible phone number.
        /// </remarks>
        private void NormalizeReservation(Reservation reservation, InitialConfiguration config) {
            if (config.FirstNameVisible) {
                reservation.FirstName = NormalizeText(reservation.FirstName);
            } else {
                reservation.FirstName = null;
            }

            if (config.LastNameVisible) {
                reservation.LastName = NormalizeText(reservation.LastName);
            } else {
                reservation.LastName = null;
            }

            if (config.PhoneNumberVisible) {
                reservation.PhoneNumber = string.IsNullOrWhiteSpace(reservation.PhoneNumber) ? null : reservation.PhoneNumber.Replace(" ", "");
            } else {
                reservation.PhoneNumber = null;
            }

            reservation.Note = NormalizeText(reservation.Note);
        }

        private static string? NormalizeText(string? value) {
            return string.IsNullOrWhiteSpace(value) ? null : value.Trim();
        }

        /// <summary>
        /// Trims a zone name and collapses its whitespace runs to single spaces.
        /// </summary>
        /// <param name="value">The zone name to normalize, which may be absent.</param>
        /// <returns>The normalized zone, or <c>null</c> for blank input or the normalized text <c>No zone</c> regardless of case.</returns>
        private static string? NormalizeZone(string? value) {
            if (string.IsNullOrWhiteSpace(value)) {
                return null;
            }

            var zone = Regex.Replace(value.Trim(), @"\s+", " ");

            return zone.Equals("No zone", StringComparison.OrdinalIgnoreCase) ? null : zone;
        }

        /// <summary>
        /// Checks the scheduled time, guest count, requested tables, and visible customer fields.
        /// </summary>
        /// <param name="reservation">The normalized reservation details to validate.</param>
        /// <param name="config">The configuration that controls field visibility and validation.</param>
        /// <returns>The reservation validation errors, or an empty list when all checks pass.</returns>
        /// <remarks>
        /// Requires a time at or after the start of the current local minute, a positive guest count, and at least one requested table.
        /// Validates required visible fields, Latin name characters, and the nine-ASCII-digit phone pattern. A last name may contain
        /// single interior hyphens.
        /// </remarks>
        private List<ValidationError> ValidateReservationData(Reservation reservation, InitialConfiguration config) {
            var errors = new List<ValidationError>();

            // Date and Time:
            var now = DateTime.Now;
            var currentMinute = new DateTime(now.Year, now.Month, now.Day, now.Hour, now.Minute, 0);

            var reservationDateTime = reservation.Date.ToDateTime(reservation.Time);

            if (reservationDateTime < currentMinute) {
                errors.Add(new ValidationError(nameof(reservation.Date), "Reservation date and time cannot be in the past."));
            }

            // Guests:
            if (reservation.Guests <= 0) {
                errors.Add(new ValidationError(nameof(reservation.Guests), "The number of guests must be a positive integer."));
            }

            // Tables:
            if (reservation.Tables is null || reservation.Tables.Count == 0) {
                errors.Add(new ValidationError(nameof(reservation.Tables), "At least one table must be assigned to the reservation."));
            }

            // FirstName:
            if (config.FirstNameVisible) {
                if (config.FirstNameRequired && string.IsNullOrEmpty(reservation.FirstName)) {
                    errors.Add(new ValidationError(nameof(reservation.FirstName), "First name is required."));
                }

                if (!string.IsNullOrEmpty(reservation.FirstName) &&
                    !IsValidLatinName(reservation.FirstName, false)) {
                    errors.Add(new ValidationError(nameof(reservation.FirstName), "First name may contain only Latin letters."));
                }
            }

            // LastName:
            if (config.LastNameVisible) {
                if (config.LastNameRequired && string.IsNullOrEmpty(reservation.LastName)) {
                    errors.Add(new ValidationError(nameof(reservation.LastName), "Last name may contain only Latin letters and single hyphens between name parts."));
                }

                if (!string.IsNullOrEmpty(reservation.LastName) &&
                    !IsValidLatinName(reservation.LastName, true)) {
                    errors.Add(new ValidationError(nameof(reservation.LastName), "Last name may contain only Latin letters and single hyphens between name parts."));
                }
            }

            // PhoneNumber:
            if (config.PhoneNumberVisible) {
                if (config.PhoneNumberRequired && string.IsNullOrEmpty(reservation.PhoneNumber)) {
                    errors.Add(new ValidationError(nameof(reservation.PhoneNumber), "Phone number is required."));
                }

                if (!string.IsNullOrEmpty(reservation.PhoneNumber) &&
                    !Regex.IsMatch(reservation.PhoneNumber, @"^[0-9]{9}$")) {
                    errors.Add(new ValidationError(nameof(reservation.PhoneNumber), "Phone number must contain exactly 9 digits."));
                }
            }

            return errors;
        }

        /// <summary>
        /// Checks a nonempty name for letters from Basic Latin, Latin-1 Supplement, and Latin Extended-A and Extended-B.
        /// </summary>
        /// <param name="value">The name to validate.</param>
        /// <param name="allowHyphens">Whether a single hyphen may separate consecutive name parts.</param>
        /// <returns><c>True</c> when the name contains only accepted letters and any permitted interior hyphens.</returns>
        private static bool IsValidLatinName(string value, bool allowHyphens) {
            if (string.IsNullOrEmpty(value)) {
                return false;
            }

            var previousWasHyphen = false;

            for (var i = 0; i < value.Length; i++) {
                var character = value[i];

                if (character == '-' && allowHyphens) {
                    if (i == 0 || i == value.Length - 1 || previousWasHyphen) {
                        return false;
                    }

                    previousWasHyphen = true;
                    continue;
                }

                if (!char.IsLetter(character) ||
                    !Regex.IsMatch(character.ToString(), @"\p{IsBasicLatin}|\p{IsLatin-1Supplement}|\p{IsLatinExtended-A}|\p{IsLatinExtended-B}")) {
                    return false;
                }

                previousWasHyphen = false;
            }

            return true;
        }

        /// <summary>
        /// Checks range ordering, positive guest counts, positive table identifiers, and optionally past dates.
        /// </summary>
        /// <param name="criteria">The filter values and selections to validate.</param>
        /// <param name="validatePastDates">Whether to reject specified dates before the current local date.</param>
        /// <returns>The filter validation errors, or an empty list when all checks pass.</returns>
        /// <remarks>
        /// Range bounds are optional. Both supplied bounds must be in ascending order or equal.
        /// </remarks>
        private List<ValidationError> ValidateFilterCriteria(ReservationFilterCriteria criteria, bool validatePastDates) {

            var errors = new List<ValidationError>();
            var today = DateOnly.FromDateTime(DateTime.Now);

            // Date:
            if (criteria.Date.Mode == FilterValueMode.Range) {
                if (criteria.Date.From.HasValue && criteria.Date.To.HasValue &&
                    criteria.Date.From.Value > criteria.Date.To.Value) {

                    errors.Add(new ValidationError(nameof(criteria.Date), "Start date cannot be later than end date."));
                }
            }

            if (validatePastDates) {
                if (criteria.Date.Mode == FilterValueMode.Exact) {
                    if (criteria.Date.Exact.HasValue && criteria.Date.Exact.Value < today) {
                        errors.Add(new ValidationError(nameof(criteria.Date), "Selected date cannot be in the past."));
                    }
                } else {
                    if (criteria.Date.From.HasValue && criteria.Date.From.Value < today) {
                        errors.Add(new ValidationError(nameof(criteria.Date), "Start date cannot be in the past."));
                    }

                    if (criteria.Date.To.HasValue && criteria.Date.To.Value < today) {
                        errors.Add(new ValidationError(nameof(criteria.Date), "End date cannot be in the past."));
                    }
                }
            }

            // Time:
            if (criteria.Time.Mode == FilterValueMode.Range && criteria.Time.From.HasValue && criteria.Time.To.HasValue && criteria.Time.From.Value > criteria.Time.To.Value) {
                errors.Add(new ValidationError(nameof(criteria.Time), "Start time cannot be later than end time."));
            }

            // Guests:
            if (criteria.Guests.Mode == FilterValueMode.Exact) {
                if (criteria.Guests.Exact is <= 0) {
                    errors.Add(new ValidationError(nameof(criteria.Guests), "The number of guests must be positive."));
                }
            } else {
                if (criteria.Guests.From is <= 0 || criteria.Guests.To is <= 0) {
                    errors.Add(new ValidationError(nameof(criteria.Guests), "Guest range values must be positive."));
                }

                if (criteria.Guests.From.HasValue && criteria.Guests.To.HasValue && criteria.Guests.From.Value > criteria.Guests.To.Value) {
                    errors.Add(new ValidationError(nameof(criteria.Guests), "Minimum guests cannot exceed maximum guests."));
                }
            }

            // TableIds:
            if (criteria.TableIds.Any(id => id <= 0)) {
                errors.Add(new ValidationError(nameof(criteria.TableIds), "Selected table identifiers must be positive."));
            }

            return errors;
        }

        /// <summary>
        /// Checks selected table identifiers and visible zone selections against stored tables.
        /// </summary>
        /// <param name="criteria">The table and zone selections to validate.</param>
        /// <param name="config">The configuration that controls field visibility and validation.</param>
        /// <returns>A task containing any selection errors.</returns>
        /// <remarks>
        /// Deduplicates the selections, compares normalized zone names without regard to case, and rejects nonpositive table identifiers.
        /// </remarks>
        private async Task<List<ValidationError>> ValidateFilterSelectionsAsync(ReservationFilterCriteria criteria, InitialConfiguration config) {

            var errors = new List<ValidationError>();

            await using var searchContext = await _contextFactory.CreateDbContextAsync();

            // Zones:
            if (config.TableZoneVisible && criteria.Zones.Count > 0) {
                var selectedZones = criteria.Zones
                    .Select(NormalizeZone)
                    .Distinct(StringComparer.OrdinalIgnoreCase)
                    .ToList();

                var availableZones = await searchContext.Tables
                    .AsNoTracking()
                    .Select(t => t.Zone)
                    .ToListAsync();

                var normalizedZones = availableZones
                    .Select(NormalizeZone)
                    .ToHashSet(StringComparer.OrdinalIgnoreCase);

                if (selectedZones.Any(z => !normalizedZones.Contains(z))) {
                    errors.Add(new ValidationError(nameof(criteria.Zones), "One or more selected zones do not exist."));
                }
            }

            // Tables:
            if (criteria.TableIds.Count > 0) {
                var selectedTableIds = criteria.TableIds
                    .Distinct()
                    .ToList();

                if (selectedTableIds.Any(id => id <= 0)) {
                    errors.Add(new ValidationError(nameof(criteria.TableIds), "Selected table identifiers must be positive."));

                    return errors;
                }

                var existingIds = await searchContext.Tables
                    .AsNoTracking()
                    .Where(t => selectedTableIds.Contains(t.Id))
                    .Select(t => t.Id)
                    .ToListAsync();

                if (existingIds.Count != selectedTableIds.Count) {
                    errors.Add(new ValidationError(nameof(criteria.TableIds), "One or more selected tables do not exist."));
                }
            }

            return errors;
        }

        /// <summary>
        /// Resolves requested table identifiers to tracked entities for assignment.
        /// </summary>
        /// <param name="context">The database context that will track the assignment.</param>
        /// <param name="reservation">The reservation carrying the requested table identifiers.</param>
        /// <returns>A task containing the assigned tables and any errors.</returns>
        /// <remarks>
        /// An empty selection or any duplicate, nonpositive, or nonexistent identifier yields errors and an empty table list.
        /// </remarks>
        private async Task<(List<Table> Tables, List<ValidationError> Errors)> GetAssignedTablesAsync(AppDbContext context, Reservation reservation) {

            var errors = new List<ValidationError>();
            var requestedIds = reservation.Tables?
                .Select(t => t.Id)
                .ToList() ?? [];

            if (requestedIds.Count == 0) {
                errors.Add(new ValidationError(nameof(reservation.Tables), "At least one table must be assigned to the reservation."));

                return ([], errors);
            }

            if (requestedIds.Any(id => id <= 0) || requestedIds.Count != requestedIds.Distinct().Count()) {
                errors.Add(new ValidationError(nameof(reservation.Tables), "Assigned tables contain invalid or duplicate identifiers."));

                return ([], errors);
            }

            var tables = await context.Tables
                .Where(t => requestedIds.Contains(t.Id))
                .ToListAsync();

            if (tables.Count != requestedIds.Count) {
                errors.Add(new ValidationError(nameof(reservation.Tables), "One or more assigned tables do not exist."));

                return ([], errors);
            }

            return (tables, errors);
        }

        /// <summary>
        /// Finds requested tables already assigned to an Expected, Late, or Arrived reservation on the same date
        /// at or before the requested time.
        /// </summary>
        /// <param name="context">The database context used to look up reservations.</param>
        /// <param name="date">The requested reservation date.</param>
        /// <param name="time">The requested start time.</param>
        /// <param name="tables">The requested tables to check.</param>
        /// <param name="excludedReservationId">The identifier of the reservation being edited, or <c>null</c> to omit no reservation.</param>
        /// <returns>A task containing one validation error per conflicting table.</returns>
        /// <remarks>
        /// Cancelled and NoShow reservations do not block availability. Reservations that start later on the same date do not block it either.
        /// </remarks>
        private async Task<List<ValidationError>> CheckTableAvailabilityAsync(AppDbContext context, DateOnly date, TimeOnly time, IReadOnlyList<Table> tables, int? excludedReservationId = null) {

            var errors = new List<ValidationError>();
            var tableIds = tables.Select(t => t.Id).ToList();

            var conflictingTableIds = await context.Reservations
                .AsNoTracking()
                .Where(r => r.Date == date &&
                    r.Time <= time &&
                    r.Id != excludedReservationId &&
                    (r.Status == ReservationStatus.Expected ||
                     r.Status == ReservationStatus.Late ||
                     r.Status == ReservationStatus.Arrived))
                .SelectMany(r => r.Tables)
                .Where(t => tableIds.Contains(t.Id))
                .Select(t => t.Id)
                .Distinct()
                .ToListAsync();

            foreach (var tableId in conflictingTableIds) {
                errors.Add(new ValidationError(nameof(Reservation.Tables), $"Table (ID: {tableId}) is unavailable at the selected time."));
            }

            return errors;
        }

        /// <summary>
        /// Reports a nonblocking warning when the party exceeds the assigned tables' combined seating capacity.
        /// </summary>
        /// <param name="guests">The requested number of guests.</param>
        /// <param name="tables">The assigned tables whose seats contribute to capacity.</param>
        /// <returns>A list containing one warning when capacity is exceeded, or an empty list otherwise.</returns>
        private static List<ValidationError> GetCapacityWarnings(int guests, IReadOnlyList<Table> tables) {

            var warnings = new List<ValidationError>();
            var totalSeats = tables.Sum(t => t.Seats);

            if (guests > totalSeats) {
                warnings.Add(new ValidationError(nameof(Reservation.Guests), "The number of guests exceeds the total capacity of the assigned tables."));
            }

            return warnings;
        }

        /// <summary>
        /// Checks one search phrase against visible customer fields using case-insensitive prefix matching.
        /// </summary>
        /// <param name="reservation">The reservation to search.</param>
        /// <param name="phrase">A single nonempty search phrase.</param>
        /// <param name="config">The configuration that controls field visibility and validation.</param>
        /// <returns><c>True</c> if the phrase matches at least one visible field or the two-part name rule.</returns>
        /// <remarks>
        /// Removes literal spaces from the phrase for phone matching. When both name fields are visible, two letter-only tokens
        /// separated by spaces may match first and last name prefixes in that order.
        /// </remarks>
        private static bool MatchesSearch(Reservation reservation, string phrase, InitialConfiguration config) {

            var comparison = StringComparison.OrdinalIgnoreCase;

            if (config.FirstNameVisible && reservation.FirstName?.StartsWith(phrase, comparison) == true) {
                return true;
            }

            if (config.LastNameVisible && reservation.LastName?.StartsWith(phrase, comparison) == true) {
                return true;
            }

            if (config.PhoneNumberVisible && reservation.PhoneNumber is not null) {
                var phonePhrase = phrase.Replace(" ", "");

                if (phonePhrase.Length > 0 && reservation.PhoneNumber.StartsWith(phonePhrase, comparison)) {
                    return true;
                }
            }

            if (config.FirstNameVisible && config.LastNameVisible) {
                var parts = phrase.Split(' ', StringSplitOptions.RemoveEmptyEntries);

                if (parts.Length == 2 &&
                    Regex.IsMatch(parts[0], @"^\p{L}+$") &&
                    Regex.IsMatch(parts[1], @"^\p{L}+$") &&
                    reservation.FirstName?.StartsWith(parts[0], comparison) == true &&
                    reservation.LastName?.StartsWith(parts[1], comparison) == true) {

                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// Orders reservations by date and time, optionally grouping them by status first.
        /// </summary>
        /// <param name="reservations">The reservations to sort.</param>
        /// <param name="config">The configuration that controls name-based tie-breaking, or <c>null</c> to skip it.</param>
        /// <param name="includeStatus">Whether to group by status before date and time and break their ties by individual status.</param>
        /// <returns>The sorted reservations as a materialized list.</returns>
        /// <remarks>
        /// Status groups are Expected or Late, Arrived, Cancelled or NoShow, then unrecognized statuses. Within a group,
        /// equal date and time use Expected, Late, Arrived, Cancelled, then NoShow order. Further ties use visible first and last names
        /// with case ignored and nulls last, descending guest count, creation time, and finally identifier.
        /// </remarks>
        private static IReadOnlyList<Reservation> SortReservations(IEnumerable<Reservation> reservations, InitialConfiguration? config, bool includeStatus) {
            IOrderedEnumerable<Reservation> ordered;

            if (includeStatus) {
                ordered = reservations
                    .OrderBy(r => r.Status switch {
                        ReservationStatus.Expected or ReservationStatus.Late => 0,
                        ReservationStatus.Arrived => 1,
                        ReservationStatus.Cancelled or ReservationStatus.NoShow => 2,
                        _ => 3
                    })
                    .ThenBy(r => r.Date)
                    .ThenBy(r => r.Time)
                    .ThenBy(r => r.Status switch {
                        ReservationStatus.Expected => 0,
                        ReservationStatus.Late => 1,
                        ReservationStatus.Arrived => 2,
                        ReservationStatus.Cancelled => 3,
                        ReservationStatus.NoShow => 4,
                        _ => 5
                    });
            } else {
                ordered = reservations
                    .OrderBy(r => r.Date)
                    .ThenBy(r => r.Time);
            }

            if (config?.FirstNameVisible == true) {
                ordered = ordered
                    .ThenBy(r => r.FirstName is null)
                    .ThenBy(r => r.FirstName, StringComparer.OrdinalIgnoreCase);
            }

            if (config?.LastNameVisible == true) {
                ordered = ordered
                    .ThenBy(r => r.LastName is null)
                    .ThenBy(r => r.LastName, StringComparer.OrdinalIgnoreCase);
            }

            return ordered
                .ThenByDescending(r => r.Guests)
                .ThenBy(r => r.CreatedAt)
                .ThenBy(r => r.Id)
                .ToList();
        }
    }
}