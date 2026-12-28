using RestaurantReservationSystem.Core.Enums;
using RestaurantReservationSystem.Core.Models;
using RestaurantReservationSystem.UI.Features.InitialSetup.Dialogs;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace RestaurantReservationSystem.UI.Features.InitialSetup {

    /// <summary>
    /// Collects the application's initial field visibility, required field, and table identifier order settings.
    /// </summary>
    public partial class InitialSetupDialog : UserControl {

        // FIELDS:
        private bool _confirmationOpen;
        private bool _hasReservationError;
        private bool _hasTableError;


        // EVENTS:
        public event EventHandler? SaveRequested;


        // CONSTRUCTORS:
        public InitialSetupDialog() {
            InitializeComponent();
        }


        // METHODS:

        /// <summary>
        /// Builds the initial configuration from the current selections, marking a field as required only if it is visible.
        /// </summary>
        /// <returns>The configuration represented by the form.</returns>
        public InitialConfiguration GetConfiguration() {
            return new InitialConfiguration {
                FirstNameVisible = FirstNameVisibleBox.IsChecked == true,
                FirstNameRequired = FirstNameVisibleBox.IsChecked == true && FirstNameRequiredBox.IsChecked == true,

                LastNameVisible = LastNameVisibleBox.IsChecked == true,
                LastNameRequired = LastNameVisibleBox.IsChecked == true && LastNameRequiredBox.IsChecked == true,

                PhoneNumberVisible = PhoneVisibleBox.IsChecked == true,
                PhoneNumberRequired = PhoneVisibleBox.IsChecked == true && PhoneRequiredBox.IsChecked == true,

                TableNumberVisible = NumberVisibleBox.IsChecked == true,
                TableNumberRequired = NumberVisibleBox.IsChecked == true && NumberRequiredBox.IsChecked == true,

                TableLabelVisible = LabelVisibleBox.IsChecked == true,
                TableLabelRequired = LabelVisibleBox.IsChecked == true && LabelRequiredBox.IsChecked == true,

                TableZoneVisible = ZoneVisibleBox.IsChecked == true,

                TableIdentifierOrder = LabelFirstRadio.IsChecked == true ? TableIdentifierOrder.LabelThenNumber : TableIdentifierOrder.NumberThenLabel
            };
        }

        /// <summary>
        /// Checks whether first name, last name, or phone is both visible and required.
        /// </summary>
        /// <returns>True when at least one customer field meets both conditions.</returns>
        private bool IsReservationSectionValid() {
            return (FirstNameVisibleBox.IsChecked == true && FirstNameRequiredBox.IsChecked == true) ||
                   (LastNameVisibleBox.IsChecked == true && LastNameRequiredBox.IsChecked == true) ||
                   (PhoneVisibleBox.IsChecked == true && PhoneRequiredBox.IsChecked == true);
        }

        /// <summary>
        /// Checks whether the table number or label is both visible and required.
        /// </summary>
        /// <returns>True when at least one of the two identifier fields meets both conditions.</returns>
        private bool IsTableSectionValid() {
            return (NumberVisibleBox.IsChecked == true && NumberRequiredBox.IsChecked == true) ||
                   (LabelVisibleBox.IsChecked == true && LabelRequiredBox.IsChecked == true);
        }

        /// <summary>
        /// Colors the reservation and table validation messages independently using the current section error flags.
        /// </summary>
        private void UpdateValidationVisuals() {
            var dangerBrush = TryFindResource("Danger") as Brush ?? new SolidColorBrush(Color.FromRgb(0xEF, 0x44, 0x44));
            var secondaryBrush = TryFindResource("SecondaryText") as Brush ?? new SolidColorBrush(Color.FromRgb(0x64, 0x74, 0x8B));

            ReservationValidationText.Foreground = _hasReservationError ? dangerBrush : secondaryBrush;
            TableValidationText.Foreground = _hasTableError ? dangerBrush : secondaryBrush;
        }

        /// <summary>
        /// Validates both sections and updates their error state and message colors.
        /// </summary>
        /// <returns>True when both sections satisfy their required-field rules.</returns>
        private bool ValidateForm() {
            bool reservationValid = IsReservationSectionValid();
            bool tableValid = IsTableSectionValid();

            _hasReservationError = !reservationValid;
            _hasTableError = !tableValid;

            UpdateValidationVisuals();

            return reservationValid && tableValid;
        }


        // EVENT HANDLERS:

        /// <summary>
        /// Clears a previously displayed reservation section error once the current field selections satisfy its requirement.
        /// </summary>
        /// <param name="sender">The source of the event.</param>
        /// <param name="e">The event data.</param>
        private void ReservationField_Changed(object sender, RoutedEventArgs e) {
            if (_hasReservationError && IsReservationSectionValid()) {
                _hasReservationError = false;
                UpdateValidationVisuals();
            }
        }

        /// <summary>
        /// Clears a previously displayed table section error once the identifier selections satisfy its requirement.
        /// </summary>
        /// <param name="sender">The source of the event.</param>
        /// <param name="e">The event data.</param>
        private void TableField_Changed(object sender, RoutedEventArgs e) {
            if (_hasTableError && IsTableSectionValid()) {
                _hasTableError = false;
                UpdateValidationVisuals();
            }
        }

        /// <summary>
        /// Validates the form and opens a confirmation dialog when one is not already open.
        /// Confirmation raises the save request, and cancellation closes the confirmation layer.
        /// </summary>
        /// <param name="sender">The control that raised the click.</param>
        /// <param name="e">The routed click event data.</param>
        private void Submit_Click(object sender, RoutedEventArgs e) {
            if (_confirmationOpen || !ValidateForm()) {
                return;
            }

            var mainWindow = Window.GetWindow(this) as MainWindow;

            if (mainWindow is null) {
                return;
            }

            _confirmationOpen = true;

            var confirmDialog = new ConfirmInitialSetupDialog();

            confirmDialog.CancelRequested += (_, _) => {
                _confirmationOpen = false;
                mainWindow.DialogHost.Close(false);
            };

            confirmDialog.ConfirmRequested += (_, _) => {
                _confirmationOpen = false;
                SaveRequested?.Invoke(this, EventArgs.Empty);
            };

            mainWindow.DialogHost.Show(confirmDialog);
        }
    }
}