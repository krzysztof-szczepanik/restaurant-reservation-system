using System.Windows;
using System.Windows.Controls;

namespace RestaurantReservationSystem.UI.Features.InitialSetup.Dialogs {

    /// <summary>
    /// Prompts the user to confirm the initial configuration before requesting that it be saved.
    /// </summary>
    public partial class ConfirmInitialSetupDialog : UserControl {

        // EVENTS:
        public event EventHandler? CancelRequested;
        public event EventHandler? ConfirmRequested;


        // CONSTRUCTORS:
        public ConfirmInitialSetupDialog() {
            InitializeComponent();
        }


        // EVENT HANDLERS:
        private void Cancel_Click(object sender, RoutedEventArgs e) {
            CancelRequested?.Invoke(this, EventArgs.Empty);
        }

        private void Confirm_Click(object sender, RoutedEventArgs e) {
            ConfirmRequested?.Invoke(this, EventArgs.Empty);
        }
    }
}