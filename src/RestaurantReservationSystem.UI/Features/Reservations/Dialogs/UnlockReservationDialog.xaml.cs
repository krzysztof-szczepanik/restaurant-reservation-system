using System.Windows;
using System.Windows.Controls;

namespace RestaurantReservationSystem.UI.Features.Reservations.Dialogs {

    /// <summary>
    /// Prompts for permission to edit a cancelled or no-show reservation before the caller opens the editor.
    /// </summary>
    public partial class UnlockReservationDialog : UserControl {

        // EVENTS:
        public event EventHandler? CancelRequested;
        public event EventHandler? ConfirmRequested;


        // CONSTRUCTORS:
        public UnlockReservationDialog() {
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