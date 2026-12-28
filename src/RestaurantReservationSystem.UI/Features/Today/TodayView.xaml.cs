using Microsoft.Extensions.DependencyInjection;
using RestaurantReservationSystem.Application.DTOs;
using RestaurantReservationSystem.Application.Interfaces;
using RestaurantReservationSystem.Core.Enums;
using RestaurantReservationSystem.Core.Models;
using RestaurantReservationSystem.UI.Features.Reservations.Dialogs;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;

namespace RestaurantReservationSystem.UI.Features.Today {

    /// <summary>
    /// Presents reservations for the current local day and coordinates day rollover, status changes, and unlocking.
    /// </summary>
    public partial class TodayView : UserControl {

        // VIEW MODELS:

        /// <summary>
        /// Represents a status option or unlock action with display text and styling for the reservation row.
        /// </summary>
        public sealed class StatusOptionItem {

            public required string Label { get; init; }
            public ReservationStatus? TargetStatus { get; init; }
            public bool IsUnlockAction { get; init; }
            public bool ShowSeparatorBefore { get; init; }
            public string Background { get; init; } = "Transparent";
            public string Foreground { get; init; } = "#0F172A";

            /// <summary>
            /// Compares status choices by label, target status, and whether they represent unlocking. Styling and separators are ignored.
            /// </summary>
            /// <param name="obj">The object to compare with this option.</param>
            /// <returns>True when the other object is a status option with the same label, target status, and unlock flag.</returns>
            public override bool Equals(object? obj) =>
                obj is StatusOptionItem other &&
                Label == other.Label &&
                TargetStatus == other.TargetStatus &&
                IsUnlockAction == other.IsUnlockAction;

            /// <summary>
            /// Computes the hash from the same label, target status, and unlock flag used for equality.
            /// </summary>
            /// <returns>The hash code for the option's equality fields.</returns>
            public override int GetHashCode() => HashCode.Combine(Label, TargetStatus, IsUnlockAction);
        }

        /// <summary>
        /// Wraps a reservation with formatted grid values and available status actions.
        /// Cancelled and NoShow rows offer those two statuses and an unlock action.
        /// </summary>
        public sealed class TodayReservationRow {

            private static readonly IReadOnlyList<StatusOptionItem> ActiveStatusOptions =
            [
                new StatusOptionItem { Label = "Expected", TargetStatus = ReservationStatus.Expected, Background = "#EFF6FF", Foreground = "#2563EB" },
                new StatusOptionItem { Label = "Late", TargetStatus = ReservationStatus.Late, Background = "#FFFBEB", Foreground = "#B45309" },
                new StatusOptionItem { Label = "Arrived", TargetStatus = ReservationStatus.Arrived, Background = "#F0FDF4", Foreground = "#15803D" },
                new StatusOptionItem { Label = "Cancelled", TargetStatus = ReservationStatus.Cancelled, Background = "#F1F5F9", Foreground = "#64748B" },
                new StatusOptionItem { Label = "No-show", TargetStatus = ReservationStatus.NoShow, Background = "#FEF2F2", Foreground = "#B91C1C" }
            ];

            private static readonly IReadOnlyList<StatusOptionItem> InactiveStatusOptions =
            [
                new StatusOptionItem { Label = "Cancelled", TargetStatus = ReservationStatus.Cancelled, Background = "#F1F5F9", Foreground = "#64748B" },
                new StatusOptionItem { Label = "No-show", TargetStatus = ReservationStatus.NoShow, Background = "#FEF2F2", Foreground = "#B91C1C" },
                new StatusOptionItem { Label = "Unlock", TargetStatus = null, IsUnlockAction = true, ShowSeparatorBefore = true, Background = "Transparent", Foreground = "#0F172A" }
            ];

            public required Reservation Source { get; init; }
            public int Id => Source.Id;
            public string DateDisplay => Source.Date.ToString("dd.MM.yyyy", CultureInfo.InvariantCulture);
            public string TimeDisplay => Source.Time.ToString("HH:mm", CultureInfo.InvariantCulture);
            public string? FirstName => Source.FirstName;
            public string? LastName => Source.LastName;
            public string PhoneDisplay { get; init; } = string.Empty;
            public int Guests => Source.Guests;
            public string TablesDisplay { get; init; } = string.Empty;
            public string? TablesTooltip { get; init; }
            public string NoteDisplay { get; init; } = string.Empty;
            public string? NoteTooltip => string.IsNullOrWhiteSpace(Source.Note) ? null : Source.Note;
            public ReservationStatus Status => Source.Status;

            public IReadOnlyList<StatusOptionItem> StatusOptions =>
                Status is ReservationStatus.Cancelled or ReservationStatus.NoShow
                    ? InactiveStatusOptions
                    : ActiveStatusOptions;

            public StatusOptionItem? SelectedOption {
                get => StatusOptions.FirstOrDefault(o => !o.IsUnlockAction && o.TargetStatus == Status);
                set { }
            }

            public string StatusBackground => Status switch {
                ReservationStatus.Expected => "#EFF6FF",
                ReservationStatus.Late => "#FFFBEB",
                ReservationStatus.Arrived => "#F0FDF4",
                ReservationStatus.Cancelled => "#F1F5F9",
                ReservationStatus.NoShow => "#FEF2F2",
                _ => "#F1F5F9"
            };

            public string StatusBorder => Status switch {
                ReservationStatus.Expected => "#BFDBFE",
                ReservationStatus.Late => "#FDE68A",
                ReservationStatus.Arrived => "#BBF7D0",
                ReservationStatus.Cancelled => "#E2E8F0",
                ReservationStatus.NoShow => "#FECACA",
                _ => "#E2E8F0"
            };

            public string StatusForeground => Status switch {
                ReservationStatus.Expected => "#2563EB",
                ReservationStatus.Late => "#B45309",
                ReservationStatus.Arrived => "#15803D",
                ReservationStatus.Cancelled => "#64748B",
                ReservationStatus.NoShow => "#B91C1C",
                _ => "#64748B"
            };
        }


        // PROPERTIES:
        public ObservableCollection<TodayReservationRow> TodayReservations { get; } = new();


        // FIELDS:
        private InitialConfiguration _configuration = new();
        private DateOnly _currentDate = DateOnly.FromDateTime(DateTime.Now);
        private bool _isHandlingStatusChange;
        private int? _selectedReservationId;
        private readonly DispatcherTimer _dayChangeTimer = new();


        // CONSTRUCTORS:

        /// <summary>
        /// Initializes row binding and the date header. Starts a ten-second local-date timer on load and stops it on unload.
        /// </summary>
        public TodayView() {
            InitializeComponent();

            DataContext = this;
            UpdateHeaderDate();

            _dayChangeTimer.Interval = TimeSpan.FromSeconds(10);
            _dayChangeTimer.Tick += DayChangeTimer_Tick;

            Loaded += TodayView_Loaded;
            Loaded += (_, _) => _dayChangeTimer.Start();
            Unloaded += (_, _) => _dayChangeTimer.Stop();
        }


        // METHODS:
        private MainWindow? GetMainWindow() {
            return Window.GetWindow(this) as MainWindow;
        }

        private void UpdateHeaderDate() {
            _currentDate = DateOnly.FromDateTime(DateTime.Now);
            TodayDateText.Text = _currentDate.ToString("dd.MM.yyyy", CultureInfo.InvariantCulture);
        }

        /// <summary>
        /// Loads initial configuration and applies visibility to the customer information columns.
        /// </summary>
        /// <returns>A task that completes after the column settings are applied.</returns>
        /// <exception cref="InvalidOperationException">The initial configuration is unavailable.</exception>
        private async Task LoadConfigurationAsync() {
            using var scope = App.ServiceProvider.CreateScope();

            var configurationService = scope.ServiceProvider.GetRequiredService<IConfigurationService>();
            var configuration = await configurationService.GetAsync();

            if (configuration is null) {
                throw new InvalidOperationException("Initial configuration does not exist.");
            }

            _configuration = configuration;

            ReservationsTable.Columns[2].Visibility = configuration.FirstNameVisible ? Visibility.Visible : Visibility.Collapsed;
            ReservationsTable.Columns[3].Visibility = configuration.LastNameVisible ? Visibility.Visible : Visibility.Collapsed;
            ReservationsTable.Columns[4].Visibility = configuration.PhoneNumberVisible ? Visibility.Visible : Visibility.Collapsed;
        }

        /// <summary>
        /// Queries the reservation service for the current local date, formats the rows, and sorts by status, time, and identifier.
        /// </summary>
        /// <param name="selectReservationId">The reservation to reselect if present, or <c>null</c> to use the remembered selection.</param>
        /// <returns>A task that completes after refreshing the view or reporting an unsuccessful result.</returns>
        /// <remarks>
        /// Suppresses status selection handling while replacing the rows and restoring selection.
        /// </remarks>
        private async Task LoadTodayReservationsAsync(int? selectReservationId = null) {
            UpdateHeaderDate();

            using var scope = App.ServiceProvider.CreateScope();
            var reservationService = scope.ServiceProvider.GetRequiredService<IReservationService>();

            var criteria = new ReservationFilterCriteria {
                Date = new ValueFilter<DateOnly> {
                    Mode = FilterValueMode.Exact,
                    Exact = _currentDate
                }
            };

            var result = await reservationService.GetFilteredAsync(criteria);
            if (!result.IsSuccess || result.Data is null) {
                MessageBox.Show(
                    result.Message ?? "Failed to load today's reservations.",
                    "Error",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
                return;
            }

            var sorted = result.Data
                .Where(r => r.Date == _currentDate)
                .OrderBy(r => GetStatusSortOrder(r.Status))
                .ThenBy(r => r.Time)
                .ThenBy(r => r.Id)
                .Select(r => new TodayReservationRow {
                    Source = r,
                    PhoneDisplay = FormatPhoneNumber(r.PhoneNumber),
                    TablesDisplay = FormatTables(r.Tables),
                    TablesTooltip = FormatTablesTooltip(r.Tables),
                    NoteDisplay = FormatNotePreview(r.Note)
                })
                .ToList();

            _isHandlingStatusChange = true;
            try {
                TodayReservations.Clear();
                foreach (var row in sorted) {
                    TodayReservations.Add(row);
                }

                int? targetId = selectReservationId ?? _selectedReservationId;
                if (targetId.HasValue) {
                    var targetRow = TodayReservations.FirstOrDefault(r => r.Id == targetId.Value);
                    if (targetRow is not null) {
                        ReservationsTable.SelectedItem = targetRow;
                        ReservationsTable.ScrollIntoView(targetRow);
                    }
                }
            } finally {
                _isHandlingStatusChange = false;
            }
        }

        /// <summary>
        /// Ranks Expected, Late, Arrived, Cancelled, and NoShow in that order, with unrecognized statuses last.
        /// </summary>
        /// <param name="status">The reservation status to rank.</param>
        /// <returns>The sort key used before comparing reservation times.</returns>
        private static int GetStatusSortOrder(ReservationStatus status) => status switch {
            ReservationStatus.Expected => 0,
            ReservationStatus.Late => 1,
            ReservationStatus.Arrived => 2,
            ReservationStatus.Cancelled => 3,
            ReservationStatus.NoShow => 4,
            _ => 5
        };

        /// <summary>
        /// Combines the visible number and label in the configured identifier order.
        /// </summary>
        /// <param name="table">The table whose visible identifier parts are used.</param>
        /// <returns>The concatenated identifier, or an empty string when neither part is available.</returns>
        private string FormatTableIdentifier(Table table) {
            string numberPart = _configuration.TableNumberVisible && table.Number.HasValue
                ? table.Number.Value.ToString()
                : string.Empty;

            string labelPart = _configuration.TableLabelVisible && !string.IsNullOrWhiteSpace(table.Label)
                ? table.Label!
                : string.Empty;

            return _configuration.TableIdentifierOrder == TableIdentifierOrder.LabelThenNumber
                ? $"{labelPart}{numberPart}"
                : $"{numberPart}{labelPart}";
        }

        /// <summary>
        /// Formats assigned tables in number order and then by label without regard to case.
        /// </summary>
        /// <param name="tables">The tables assigned to the reservation.</param>
        /// <returns>A comma-separated list of nonempty display identifiers.</returns>
        private string FormatTables(IEnumerable<Table> tables) {
            var ordered = tables
                .OrderBy(t => t.Number ?? int.MaxValue)
                .ThenBy(t => t.Label ?? string.Empty, StringComparer.OrdinalIgnoreCase)
                .Select(FormatTableIdentifier)
                .Where(s => !string.IsNullOrEmpty(s));

            return string.Join(", ", ordered);
        }

        /// <summary>
        /// Builds a multiline tooltip with table identifiers and seat counts grouped by displayed zone.
        /// Uses <c>No Zone</c> for hidden or missing zones and sorts that group last.
        /// </summary>
        /// <param name="tables">The tables assigned to the reservation.</param>
        /// <returns>The grouped tooltip, or <c>null</c> when no tables are assigned.</returns>
        private string? FormatTablesTooltip(IEnumerable<Table> tables) {
            var list = tables.ToList();
            if (list.Count == 0) {
                return null;
            }

            var grouped = list
                .GroupBy(t => !_configuration.TableZoneVisible || string.IsNullOrWhiteSpace(t.Zone) ? "No Zone" : t.Zone.Trim())
                .OrderBy(g => g.Key.Equals("No Zone", StringComparison.OrdinalIgnoreCase) ? 1 : 0)
                .ThenBy(g => g.Key, StringComparer.OrdinalIgnoreCase);

            var lines = new List<string>();
            foreach (var group in grouped) {
                lines.Add($"{group.Key}:");
                foreach (var table in group.OrderBy(t => t.Number ?? int.MaxValue).ThenBy(t => t.Label ?? string.Empty, StringComparer.OrdinalIgnoreCase)) {
                    string idText = FormatTableIdentifier(table);
                    lines.Add($"- {idText} ({table.Seats} seats)");
                }
            }

            return string.Join(Environment.NewLine, lines);
        }

        /// <summary>
        /// Replaces CRLF, LF, and CR line breaks with spaces and trims the note preview.
        /// </summary>
        /// <param name="note">The stored reservation note.</param>
        /// <returns>The single-line preview, or an empty string for blank input.</returns>
        private static string FormatNotePreview(string? note) {
            if (string.IsNullOrWhiteSpace(note)) {
                return string.Empty;
            }

            return note.Replace("\r\n", " ").Replace('\n', ' ').Replace('\r', ' ').Trim();
        }

        /// <summary>
        /// Formats phone text as three groups of three characters when removing literal spaces yields nine characters.
        /// </summary>
        /// <param name="phone">The stored phone text.</param>
        /// <returns>The grouped phone text, the original text for other lengths, or an empty string for blank input.</returns>
        private static string FormatPhoneNumber(string? phone) {
            if (string.IsNullOrWhiteSpace(phone)) {
                return string.Empty;
            }

            string digits = phone.Replace(" ", string.Empty);
            if (digits.Length != 9) {
                return phone;
            }

            return $"{digits[..3]} {digits[3..6]} {digits[6..9]}";
        }

        /// <summary>
        /// Requests a status change through the reservation service, reports failures, and reloads the day's rows after success.
        /// </summary>
        /// <param name="reservationId">The identifier of the reservation to update.</param>
        /// <param name="newStatus">The status requested by the user.</param>
        /// <returns>A task containing <c>true</c> when the service succeeds and reloading completes without an exception.</returns>
        private async Task<bool> PersistStatusChangeAsync(int reservationId, ReservationStatus newStatus) {
            try {
                using var scope = App.ServiceProvider.CreateScope();
                var reservationService = scope.ServiceProvider.GetRequiredService<IReservationService>();

                var result = await reservationService.ChangeStatusAsync(reservationId, newStatus);
                if (!result.IsSuccess) {
                    MessageBox.Show(
                        result.Message ?? "Failed to update reservation status.",
                        "Error",
                        MessageBoxButton.OK,
                        MessageBoxImage.Error);
                    return false;
                }

                await LoadTodayReservationsAsync(reservationId);
                return true;
            } catch (Exception ex) {
                MessageBox.Show(
                    $"Failed to update reservation status.\n\n{ex.Message}",
                    "Error",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
                return false;
            }
        }

        /// <summary>
        /// Confirms reopening a reservation, then retrieves its current details and opens the editor in Reservations.
        /// A valid save requests an unlock-enabled update with Expected as the submitted status.
        /// </summary>
        /// <param name="row">The row identifying the reservation to reopen.</param>
        /// <remarks>
        /// If the reservation has disappeared, refreshes the Today view instead of opening the editor.
        /// </remarks>
        private void OpenUnlockDialog(TodayReservationRow row) {
            var mainWindow = GetMainWindow();
            if (mainWindow is null) {
                return;
            }

            var unlockDialog = new UnlockReservationDialog();

            unlockDialog.CancelRequested += (_, _) => {
                mainWindow.DialogHost.Close(unlockDialog, false);
            };

            unlockDialog.ConfirmRequested += async (_, _) => {
                mainWindow.DialogHost.Close(unlockDialog, true);

                Reservation? freshReservation;
                using (var scope = App.ServiceProvider.CreateScope()) {
                    var reservationService = scope.ServiceProvider.GetRequiredService<IReservationService>();
                    freshReservation = await reservationService.GetByIdAsync(row.Id);
                }

                if (freshReservation is null) {
                    await LoadTodayReservationsAsync();
                    return;
                }

                mainWindow.NavigateToReservations();

                var editDialog = new AddEditReservationDialog(isEditMode: true);
                editDialog.ApplyConfiguration(_configuration);
                editDialog.LoadReservation(freshReservation);

                editDialog.CancelRequested += (_, _) => mainWindow.DialogHost.Close(editDialog, false);

                editDialog.SaveRequested += async (_, _) => {
                    if (!editDialog.ValidateForm(out var updatedReservation) || updatedReservation is null) {
                        return;
                    }

                    updatedReservation.Status = ReservationStatus.Expected;

                    using var scope = App.ServiceProvider.CreateScope();
                    var reservationService = scope.ServiceProvider.GetRequiredService<IReservationService>();

                    var updateResult = await reservationService.UpdateAsync(updatedReservation, unlockCancelledOrNoShow: true);
                    if (!updateResult.IsSuccess) {
                        if (updateResult.ValidationErrors.Count > 0) {
                            editDialog.ApplyValidationErrors(updateResult.ValidationErrors);
                        } else {
                            MessageBox.Show(
                                updateResult.Message ?? "Failed to unlock and save reservation.",
                                "Error",
                                MessageBoxButton.OK,
                                MessageBoxImage.Error);
                        }
                        return;
                    }

                    mainWindow.DialogHost.Close(editDialog, true);
                    mainWindow.NavigateToReservations();
                };

                mainWindow.DialogHost.Show(editDialog);
            };

            mainWindow.DialogHost.Show(unlockDialog);
        }


        // EVENT HANDLERS:

        /// <summary>
        /// Loads the field configuration and current day's reservations on first load, reporting initialization failures.
        /// </summary>
        /// <param name="sender">The source of the event.</param>
        /// <param name="e">The event data.</param>
        private async void TodayView_Loaded(object sender, RoutedEventArgs e) {
            Loaded -= TodayView_Loaded;

            try {
                await LoadConfigurationAsync();
                await LoadTodayReservationsAsync();
            } catch (Exception ex) {
                MessageBox.Show(
                    $"Failed to load today's reservations.\n\n{ex.Message}",
                    "Error",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
        }

        /// <summary>
        /// Checks the local date and clears the old selection before reloading reservations when the date changes.
        /// </summary>
        /// <param name="sender">The timer that raised the tick, if supplied.</param>
        /// <param name="e">The timer event data.</param>
        private async void DayChangeTimer_Tick(object? sender, EventArgs e) {
            var systemToday = DateOnly.FromDateTime(DateTime.Now);
            if (systemToday != _currentDate) {
                _selectedReservationId = null;
                ReservationsTable.SelectedItem = null;
                await LoadTodayReservationsAsync();
            }
        }

        private void ReservationsTable_SelectionChanged(object sender, SelectionChangedEventArgs e) {
            if (_isHandlingStatusChange) {
                return;
            }

            _selectedReservationId = (ReservationsTable.SelectedItem as TodayReservationRow)?.Id;
        }

        /// <summary>
        /// Deselects a selected row on a second click outside its status combo box.
        /// </summary>
        /// <param name="sender">The grid receiving the click.</param>
        /// <param name="e">The mouse event data used to locate the clicked element.</param>
        private void ReservationsTable_PreviewMouseLeftButtonDown(object sender, System.Windows.Input.MouseButtonEventArgs e) {
            if (e.OriginalSource is DependencyObject dep) {
                var row = FindVisualParent<DataGridRow>(dep);
                if (row is not null && row.IsSelected && FindVisualParent<ComboBox>(dep) is null) {
                    e.Handled = true;
                    ReservationsTable.SelectedItem = null;
                    _selectedReservationId = null;
                }
            }
        }

        /// <summary>
        /// Walks the WPF visual tree from the starting element to locate the first element of the requested type.
        /// </summary>
        /// <typeparam name="T">The type of visual element to find.</typeparam>
        /// <param name="child">The element at which to start the search.</param>
        /// <returns>The matching element, or <c>null</c> if none is found.</returns>
        private static T? FindVisualParent<T>(DependencyObject child) where T : DependencyObject {
            DependencyObject? current = child;
            while (current is not null) {
                if (current is T match) {
                    return match;
                }
                current = VisualTreeHelper.GetParent(current);
            }
            return null;
        }

        /// <summary>
        /// Routes unlock selections to the unlock dialog and confirms active-to-Cancelled or active-to-NoShow changes before saving.
        /// Persists other changed status choices directly and restores the previous choice if that attempt fails.
        /// </summary>
        /// <param name="sender">The status combo box whose selection changed.</param>
        /// <param name="e">The selection event data.</param>
        /// <remarks>
        /// Ignores changes triggered while rows or status selections are being restored.
        /// </remarks>
        private async void StatusComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e) {
            if (_isHandlingStatusChange) {
                return;
            }

            if (sender is not ComboBox comboBox || comboBox.DataContext is not TodayReservationRow row) {
                return;
            }

            if (comboBox.SelectedItem is not StatusOptionItem chosenOption) {
                return;
            }

            if (chosenOption.IsUnlockAction) {
                _isHandlingStatusChange = true;
                comboBox.SelectedItem = row.SelectedOption;
                _isHandlingStatusChange = false;

                OpenUnlockDialog(row);
                return;
            }

            if (!chosenOption.TargetStatus.HasValue || chosenOption.TargetStatus.Value == row.Status) {
                return;
            }

            ReservationStatus previousStatus = row.Status;
            ReservationStatus newStatus = chosenOption.TargetStatus.Value;

            bool isCurrentActive = previousStatus is ReservationStatus.Expected or ReservationStatus.Late or ReservationStatus.Arrived;
            bool isTargetInactive = newStatus is ReservationStatus.Cancelled or ReservationStatus.NoShow;

            if (isCurrentActive && isTargetInactive) {
                var mainWindow = GetMainWindow();
                if (mainWindow is null) {
                    return;
                }

                var confirmDialog = new ChangeStatusDialog();
                confirmDialog.SetTargetStatus(newStatus);

                _isHandlingStatusChange = true;
                comboBox.SelectedItem = row.SelectedOption;
                _isHandlingStatusChange = false;

                confirmDialog.CancelRequested += (_, _) => {
                    mainWindow.DialogHost.Close(confirmDialog, false);
                };

                confirmDialog.ConfirmRequested += async (_, _) => {
                    mainWindow.DialogHost.Close(confirmDialog, true);
                    await PersistStatusChangeAsync(row.Id, newStatus);
                };

                mainWindow.DialogHost.Show(confirmDialog);
                return;
            }

            bool saved = await PersistStatusChangeAsync(row.Id, newStatus);
            if (!saved) {
                _isHandlingStatusChange = true;
                comboBox.SelectedItem = row.SelectedOption;
                _isHandlingStatusChange = false;
            }
        }
    }
}