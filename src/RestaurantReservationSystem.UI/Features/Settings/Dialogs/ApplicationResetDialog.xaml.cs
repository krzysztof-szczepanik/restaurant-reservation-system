using System.Windows;
using System.Windows.Controls;

namespace RestaurantReservationSystem.UI.Features.Settings.Dialogs {

    /// <summary>
    /// Prompts the user to confirm or cancel the request to clear stored application data.
    /// </summary>
    public partial class ApplicationResetDialog : UserControl {

        // EVENTS:
        public event EventHandler? CancelRequested;
        public event EventHandler? ResetRequested;


        // CONSTRUCTORS:
        public ApplicationResetDialog() {
            InitializeComponent();
        }


        // EVENT HANDLERS:
        private void Cancel_Click(object sender, RoutedEventArgs e) {
            CancelRequested?.Invoke(this, EventArgs.Empty);
        }

        private void Reset_Click(object sender, RoutedEventArgs e) {
            ResetRequested?.Invoke(this, EventArgs.Empty);
        }
    }
}