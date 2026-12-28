using RestaurantReservationSystem.Core.Enums;
using System.Windows;
using System.Windows.Controls;

namespace RestaurantReservationSystem.UI.Features.Reservations.Dialogs {

    /// <summary>
    /// Prompts the user to confirm a reservation status change and reports the decision to the caller.
    /// </summary>
    public partial class ChangeStatusDialog : UserControl {

        // EVENTS:
        public event EventHandler? CancelRequested;
        public event EventHandler? ConfirmRequested;


        // CONSTRUCTORS:
        public ChangeStatusDialog() {
            InitializeComponent();
        }


        // METHODS:

        /// <summary>
        /// Selects the No-show wording for that target and the Cancelled wording otherwise.
        /// </summary>
        /// <param name="targetStatus">The status used to choose the confirmation text.</param>
        public void SetTargetStatus(ReservationStatus targetStatus) {
            StatusQuestionText.Text = targetStatus == ReservationStatus.NoShow
                ? "status to No-show?"
                : "status to Cancelled?";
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