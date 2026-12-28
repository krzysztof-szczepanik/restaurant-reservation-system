using Microsoft.Extensions.DependencyInjection;
using RestaurantReservationSystem.Application.DTOs;
using RestaurantReservationSystem.Application.Interfaces;
using RestaurantReservationSystem.Core.Enums;
using RestaurantReservationSystem.Core.Models;
using RestaurantReservationSystem.UI.Features.Reservations.Dialogs;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace RestaurantReservationSystem.UI.Features.Reservations {

    /// <summary>
    /// Presents reservations with customer search and filters and coordinates creating, editing, unlocking, and deleting them.
    /// </summary>
    public partial class ReservationsView : UserControl {

        // VIEW MODEL ROW:

        /// <summary>
        /// Adapts a reservation for the grid with formatted phone, table, and note text and detailed tooltips.
        /// </summary>
        private sealed class ReservationRowItem {

            public required Reservation Source { get; init; }
            public int Id => Source.Id;
            public DateOnly Date => Source.Date;
            public TimeOnly Time => Source.Time;
            public string? FirstName => Source.FirstName;
            public string? LastName => Source.LastName;
            public string PhoneDisplay { get; init; } = string.Empty;
            public int Guests => Source.Guests;
            public string TablesDisplay { get; init; } = string.Empty;
            public string? TablesTooltip { get; init; }
            public string NoteDisplay { get; init; } = string.Empty;
            public string? NoteTooltip => string.IsNullOrWhiteSpace(Source.Note) ? null : Source.Note;
        }


        // FIELDS:
        private InitialConfiguration _configuration = new();
        private ReservationFilterCriteria _activeCriteria = new();


        // PROPERTIES:
        public bool HasActiveFilters {
            get => FilterButton.Tag is true;
            set => FilterButton.Tag = value;
        }


        // CONSTRUCTORS:

        /// <summary>
        /// Registers the first-load handler that initializes the view from the application services.
        /// </summary>
        public ReservationsView() {
            InitializeComponent();

            Loaded += ReservationsView_Loaded;
        }


        // METHODS:
        private MainWindow? GetMainWindow() {
            return Window.GetWindow(this) as MainWindow;
        }

        /// <summary>
        /// Loads field configuration and applies customer column visibility.
        /// </summary>
        /// <returns>A task that completes after the configuration is applied.</returns>
        /// <exception cref="InvalidOperationException">The initial configuration is unavailable.</exception>
        private async Task LoadConfigurationAsync() {
            using var scope = App.ServiceProvider.CreateScope();

            var configurationService = scope.ServiceProvider.GetRequiredService<IConfigurationService>();
            var configuration = await configurationService.GetAsync();

            if (configuration is null) {
                throw new InvalidOperationException("Initial configuration does not exist.");
            }

            _configuration = configuration;

            ReservationsDataGrid.Columns[2].Visibility = configuration.FirstNameVisible ? Visibility.Visible : Visibility.Collapsed;
            ReservationsDataGrid.Columns[3].Visibility = configuration.LastNameVisible ? Visibility.Visible : Visibility.Collapsed;
            ReservationsDataGrid.Columns[4].Visibility = configuration.PhoneNumberVisible ? Visibility.Visible : Visibility.Collapsed;
        }

        /// <summary>
        /// Queries the reservation service with the active criteria, replaces the formatted grid rows, and refreshes the empty state and actions.
        /// </summary>
        /// <param name="selectReservationId">The identifier to select and scroll to if the returned rows contain it.</param>
        /// <returns>A task that completes after the grid is refreshed or the service failure is reported.</returns>
        private async Task LoadReservationsAsync(int? selectReservationId = null) {
            using var scope = App.ServiceProvider.CreateScope();
            var reservationService = scope.ServiceProvider.GetRequiredService<IReservationService>();

            var result = await reservationService.GetFilteredAsync(_activeCriteria);
            if (!result.IsSuccess || result.Data is null) {
                MessageBox.Show(
                    result.Message ?? "Failed to load reservations.",
                    "Error",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
                return;
            }

            bool hasSearchOrFilters = !string.IsNullOrWhiteSpace(_activeCriteria.SearchText) || HasNonSearchFilters(_activeCriteria);
            ReservationsDataGrid.EmptyMessage = hasSearchOrFilters
                ? "No matching reservations."
                : "No reservations yet.";

            var rows = result.Data
                .Select(r => new ReservationRowItem {
                    Source = r,
                    PhoneDisplay = FormatPhoneNumber(r.PhoneNumber),
                    TablesDisplay = FormatTables(r.Tables),
                    TablesTooltip = FormatTablesTooltip(r.Tables),
                    NoteDisplay = FormatSingleLineNote(r.Note)
                })
                .ToList();

            ReservationsDataGrid.ItemsSource = rows;

            if (selectReservationId.HasValue) {
                var targetRow = rows.FirstOrDefault(r => r.Id == selectReservationId.Value);
                if (targetRow is not null) {
                    ReservationsDataGrid.SelectedItem = targetRow;
                    ReservationsDataGrid.ScrollIntoView(targetRow);
                }
            }

            UpdateActionButtonsState();
        }

        /// <summary>
        /// Checks whether any date, time, or guest value or bound is populated, or any zone or table is selected.
        /// </summary>
        /// <param name="criteria">The criteria to inspect.</param>
        /// <returns>True when a non-search criterion has a value or selection.</returns>
        private static bool HasNonSearchFilters(ReservationFilterCriteria criteria) {
            bool hasDate = criteria.Date.Exact.HasValue || criteria.Date.From.HasValue || criteria.Date.To.HasValue;
            bool hasTime = criteria.Time.Exact.HasValue || criteria.Time.From.HasValue || criteria.Time.To.HasValue;
            bool hasGuests = criteria.Guests.Exact.HasValue || criteria.Guests.From.HasValue || criteria.Guests.To.HasValue;
            bool hasZones = criteria.Zones.Count > 0;
            bool hasTables = criteria.TableIds.Count > 0;

            return hasDate || hasTime || hasGuests || hasZones || hasTables;
        }

        private void UpdateActionButtonsState() {
            bool hasSelection = ReservationsDataGrid.SelectedItem is ReservationRowItem;
            EditButton.IsEnabled = hasSelection;
            DeleteButton.IsEnabled = hasSelection;
        }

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
                ? table.Label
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
        /// Builds a multiline tooltip grouped by displayed zone, with hidden or missing zones sorted last under <c>No Zone</c>.
        /// </summary>
        /// <param name="tables">The tables assigned to the reservation.</param>
        /// <returns>The grouped table identifiers, or <c>null</c> when no tables are assigned.</returns>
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
                if (lines.Count > 0) {
                    lines.Add(string.Empty);
                }

                lines.Add($"{group.Key}:");
                foreach (var table in group.OrderBy(t => t.Number ?? int.MaxValue).ThenBy(t => t.Label ?? string.Empty, StringComparer.OrdinalIgnoreCase)) {
                    string idText = FormatTableIdentifier(table);
                    lines.Add($"- {idText}");
                }
            }

            return string.Join(Environment.NewLine, lines);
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
        /// Replaces CRLF and LF line breaks with spaces and trims the note preview.
        /// </summary>
        /// <param name="note">The stored note.</param>
        /// <returns>The single-line preview, or an empty string for blank input.</returns>
        private static string FormatSingleLineNote(string? note) {
            if (string.IsNullOrWhiteSpace(note)) {
                return string.Empty;
            }

            return note.Replace("\r\n", " ").Replace("\n", " ").Trim();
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


        // EVENT HANDLERS:

        /// <summary>
        /// Loads configuration and reservations on the first load and reports initialization errors.
        /// </summary>
        /// <param name="sender">The source of the event.</param>
        /// <param name="e">The event data.</param>
        private async void ReservationsView_Loaded(object sender, RoutedEventArgs e) {
            Loaded -= ReservationsView_Loaded;

            try {
                await LoadConfigurationAsync();
                await LoadReservationsAsync();
            } catch (Exception ex) {
                MessageBox.Show(
                    $"Failed to load reservations.\n\n{ex.Message}",
                    "Error",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
        }

        /// <summary>
        /// Reloads an already loaded view with the new search text while preserving the other filter criteria.
        /// </summary>
        /// <param name="sender">The source of the event.</param>
        /// <param name="e">The event data.</param>
        private async void SearchBox_TextChanged(object sender, TextChangedEventArgs e) {
            if (!IsLoaded) {
                return;
            }

            string? searchText = string.IsNullOrWhiteSpace(SearchBox.Text) ? null : SearchBox.Text;

            _activeCriteria = new ReservationFilterCriteria {
                SearchText = searchText,
                Date = _activeCriteria.Date,
                Time = _activeCriteria.Time,
                Guests = _activeCriteria.Guests,
                Zones = _activeCriteria.Zones,
                ZoneMatchMode = _activeCriteria.ZoneMatchMode,
                TableIds = _activeCriteria.TableIds,
                TableMatchMode = _activeCriteria.TableMatchMode
            };

            try {
                await LoadReservationsAsync();
            } catch (Exception ex) {
                MessageBox.Show(
                    $"Failed to filter reservations.\n\n{ex.Message}",
                    "Error",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
        }

        private void ReservationsDataGrid_SelectionChanged(object sender, SelectionChangedEventArgs e) {
            UpdateActionButtonsState();
        }

        /// <summary>
        /// Clears the selection and updates the available actions when the user clicks the selected row again.
        /// </summary>
        /// <param name="sender">The grid receiving the click.</param>
        /// <param name="e">The mouse event data used to locate the clicked element.</param>
        private void ReservationsDataGrid_PreviewMouseLeftButtonDown(object sender, MouseButtonEventArgs e) {
            if (e.OriginalSource is DependencyObject dep) {
                var row = FindVisualParent<DataGridRow>(dep);
                if (row is not null && row.IsSelected) {
                    e.Handled = true;
                    ReservationsDataGrid.SelectedItem = null;
                    UpdateActionButtonsState();
                }
            }
        }

        /// <summary>
        /// Clears keyboard and focus-scope focus when the reservation search box currently has keyboard focus.
        /// </summary>
        /// <param name="sender">The source of the event.</param>
        /// <param name="e">The event data.</param>
        private void MainGrid_MouseDown(object sender, MouseButtonEventArgs e) {
            if (!SearchBox.IsKeyboardFocusWithin) {
                return;
            }

            FocusManager.SetFocusedElement(FocusManager.GetFocusScope(SearchBox), null);
            Keyboard.ClearFocus();
        }

        /// <summary>
        /// Opens a configured reservation form and calls the add service after the form passes local validation.
        /// Displays returned validation errors or selects the saved reservation when it is present in the refreshed list.
        /// </summary>
        /// <param name="sender">The control that raised the click.</param>
        /// <param name="e">The routed click event data.</param>
        private void AddReservations_Click(object sender, RoutedEventArgs e) {
            var mainWindow = GetMainWindow();
            if (mainWindow is null) {
                return;
            }

            var dialog = new AddEditReservationDialog(isEditMode: false);
            dialog.ApplyConfiguration(_configuration);

            dialog.CancelRequested += (_, _) => mainWindow.DialogHost.Close(dialog, false);

            dialog.SaveRequested += async (_, _) => {
                if (!dialog.ValidateForm(out var newReservation) || newReservation is null) {
                    return;
                }

                try {
                    using var scope = App.ServiceProvider.CreateScope();
                    var reservationService = scope.ServiceProvider.GetRequiredService<IReservationService>();

                    var result = await reservationService.AddAsync(newReservation);
                    if (!result.IsSuccess) {
                        if (result.ValidationErrors.Count > 0) {
                            dialog.ApplyValidationErrors(result.ValidationErrors);
                        } else {
                            MessageBox.Show(
                                result.Message ?? "Failed to add reservation.",
                                "Error",
                                MessageBoxButton.OK,
                                MessageBoxImage.Error);
                        }
                        return;
                    }

                    mainWindow.DialogHost.Close(dialog, true);
                    await LoadReservationsAsync(result.Data?.Id);
                } catch (Exception ex) {
                    MessageBox.Show(
                        $"An unexpected error occurred while adding the reservation.\n\n{ex.Message}",
                        "Error",
                        MessageBoxButton.OK,
                        MessageBoxImage.Error);
                }
            };

            mainWindow.DialogHost.Show(dialog);
        }

        /// <summary>
        /// Fetches the selected reservation again before editing. Requests unlock confirmation for Cancelled and NoShow reservations
        /// and refreshes the list if the reservation no longer exists.
        /// </summary>
        /// <param name="sender">The control that raised the click.</param>
        /// <param name="e">The routed click event data.</param>
        private async void EditReservations_Click(object sender, RoutedEventArgs e) {
            if (ReservationsDataGrid.SelectedItem is not ReservationRowItem selectedRow) {
                return;
            }

            var mainWindow = GetMainWindow();
            if (mainWindow is null) {
                return;
            }

            Reservation? freshReservation;
            try {
                using var scope = App.ServiceProvider.CreateScope();
                var reservationService = scope.ServiceProvider.GetRequiredService<IReservationService>();
                freshReservation = await reservationService.GetByIdAsync(selectedRow.Id);
            } catch (Exception ex) {
                MessageBox.Show(
                    $"Failed to load reservation details.\n\n{ex.Message}",
                    "Error",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
                return;
            }

            if (freshReservation is null) {
                MessageBox.Show(
                    "The selected reservation no longer exists.",
                    "Not Found",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);
                await LoadReservationsAsync();
                return;
            }

            bool requiresUnlock = freshReservation.Status is ReservationStatus.Cancelled or ReservationStatus.NoShow;

            if (requiresUnlock) {
                var unlockDialog = new UnlockReservationDialog();

                unlockDialog.CancelRequested += (_, _) => {
                    mainWindow.DialogHost.Close(unlockDialog, false);
                };

                unlockDialog.ConfirmRequested += (_, _) => {
                    mainWindow.DialogHost.Close(unlockDialog, true);
                    OpenEditReservationDialog(mainWindow, freshReservation, unlockCancelledOrNoShow: true);
                };

                mainWindow.DialogHost.Show(unlockDialog);
                return;
            }

            OpenEditReservationDialog(mainWindow, freshReservation, unlockCancelledOrNoShow: false);
        }

        /// <summary>
        /// Loads a reservation into the editor and routes valid submissions to the update service.
        /// Shows service validation errors in the dialog and refreshes the selected row after a successful update.
        /// </summary>
        /// <param name="mainWindow">The window whose dialog host displays the editor.</param>
        /// <param name="reservation">The current reservation details to edit.</param>
        /// <param name="unlockCancelledOrNoShow">Whether the user confirmed reopening the reservation on save.</param>
        private void OpenEditReservationDialog(MainWindow mainWindow, Reservation reservation, bool unlockCancelledOrNoShow) {
            var dialog = new AddEditReservationDialog(isEditMode: true);
            dialog.ApplyConfiguration(_configuration);
            dialog.LoadReservation(reservation);

            dialog.CancelRequested += (_, _) => mainWindow.DialogHost.Close(dialog, false);

            dialog.SaveRequested += async (_, _) => {
                if (!dialog.ValidateForm(out var updatedReservation) || updatedReservation is null) {
                    return;
                }

                updatedReservation.Status = unlockCancelledOrNoShow
                    ? ReservationStatus.Expected
                    : reservation.Status;

                try {
                    using var scope = App.ServiceProvider.CreateScope();
                    var reservationService = scope.ServiceProvider.GetRequiredService<IReservationService>();

                    var result = await reservationService.UpdateAsync(updatedReservation, unlockCancelledOrNoShow);
                    if (!result.IsSuccess) {
                        if (result.ValidationErrors.Count > 0) {
                            dialog.ApplyValidationErrors(result.ValidationErrors);
                        } else {
                            MessageBox.Show(
                                result.Message ?? "Failed to update reservation.",
                                "Error",
                                MessageBoxButton.OK,
                                MessageBoxImage.Error);
                        }
                        return;
                    }

                    mainWindow.DialogHost.Close(dialog, true);
                    await LoadReservationsAsync(updatedReservation.Id);
                } catch (Exception ex) {
                    MessageBox.Show(
                        $"An unexpected error occurred while updating the reservation.\n\n{ex.Message}",
                        "Error",
                        MessageBoxButton.OK,
                        MessageBoxImage.Error);
                }
            };

            mainWindow.DialogHost.Show(dialog);
        }

        /// <summary>
        /// Confirms deletion of the selected reservation before requesting it from the service.
        /// Refreshes the grid on success and displays service failures or exceptions.
        /// </summary>
        /// <param name="sender">The control that raised the click.</param>
        /// <param name="e">The routed click event data.</param>
        private void DeleteReservations_Click(object sender, RoutedEventArgs e) {
            if (ReservationsDataGrid.SelectedItem is not ReservationRowItem selectedRow) {
                return;
            }

            var mainWindow = GetMainWindow();
            if (mainWindow is null) {
                return;
            }

            var dialog = new DeleteReservationsDialog();

            dialog.CancelRequested += (_, _) => mainWindow.DialogHost.Close(dialog, false);

            dialog.DeleteRequested += async (_, _) => {
                try {
                    using var scope = App.ServiceProvider.CreateScope();
                    var reservationService = scope.ServiceProvider.GetRequiredService<IReservationService>();

                    var result = await reservationService.DeleteAsync(selectedRow.Id);
                    if (!result.IsSuccess) {
                        MessageBox.Show(
                            result.Message ?? "Failed to delete reservation.",
                            "Error",
                            MessageBoxButton.OK,
                            MessageBoxImage.Error);
                        return;
                    }

                    mainWindow.DialogHost.Close(dialog, true);
                    await LoadReservationsAsync();
                } catch (Exception ex) {
                    MessageBox.Show(
                        $"An unexpected error occurred while deleting the reservation.\n\n{ex.Message}",
                        "Error",
                        MessageBoxButton.OK,
                        MessageBoxImage.Error);
                }
            };

            mainWindow.DialogHost.Show(dialog);
        }

        /// <summary>
        /// Opens the filter editor with the current criteria. On apply, combines the accepted criteria with the current search text,
        /// updates the active-filter indicator, and reloads the grid.
        /// </summary>
        /// <param name="sender">The control that raised the click.</param>
        /// <param name="e">The routed click event data.</param>
        private void Filter_Click(object sender, RoutedEventArgs e) {
            var mainWindow = GetMainWindow();
            if (mainWindow is null) {
                return;
            }

            var dialog = new FilterReservationsDialog();
            dialog.ApplyConfiguration(_configuration);
            dialog.LoadCriteria(_activeCriteria);

            dialog.CancelRequested += (_, _) => mainWindow.DialogHost.Close(dialog, false);

            dialog.ApplyRequested += async (_, _) => {
                string? currentSearch = string.IsNullOrWhiteSpace(SearchBox.Text) ? null : SearchBox.Text;

                _activeCriteria = new ReservationFilterCriteria {
                    SearchText = currentSearch,
                    Date = dialog.BuiltCriteria.Date,
                    Time = dialog.BuiltCriteria.Time,
                    Guests = dialog.BuiltCriteria.Guests,
                    Zones = dialog.BuiltCriteria.Zones,
                    ZoneMatchMode = dialog.BuiltCriteria.ZoneMatchMode,
                    TableIds = dialog.BuiltCriteria.TableIds,
                    TableMatchMode = dialog.BuiltCriteria.TableMatchMode
                };

                HasActiveFilters = HasNonSearchFilters(_activeCriteria);

                mainWindow.DialogHost.Close(dialog, true);
                await LoadReservationsAsync();
            };

            mainWindow.DialogHost.Show(dialog);
        }
    }
}