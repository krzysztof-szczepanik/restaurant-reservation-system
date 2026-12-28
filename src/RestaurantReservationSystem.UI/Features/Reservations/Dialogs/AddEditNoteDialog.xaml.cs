using System.Windows;
using System.Windows.Controls;

namespace RestaurantReservationSystem.UI.Features.Reservations.Dialogs {

    /// <summary>
    /// Lets the user enter or edit a reservation note and reports the save or cancel request to the caller.
    /// </summary>
    public partial class AddEditNoteDialog : UserControl {

        // EVENTS:
        public event EventHandler? CancelRequested;
        public event EventHandler? SaveRequested;


        // PROPERTIES:
        public bool IsEditMode { get; private set; }

        public string Note => NoteBox.Text;


        // CONSTRUCTORS:

        /// <summary>
        /// Opens the note editor with the heading for the requested mode and the supplied text.
        /// </summary>
        /// <param name="isEditMode">Whether to use edit wording in the dialog heading.</param>
        /// <param name="note">The existing note text, if available.</param>
        public AddEditNoteDialog(bool isEditMode = false, string? note = null) {
            InitializeComponent();

            SetMode(isEditMode);
            SetNote(note);
        }


        // METHODS:

        /// <summary>
        /// Sets the dialog heading to distinguish adding a note from editing one.
        /// </summary>
        /// <param name="isEditMode">Whether the dialog is editing an existing note.</param>
        public void SetMode(bool isEditMode) {
            IsEditMode = isEditMode;

            NoteDialog.Header = isEditMode
                ? "Edit Note"
                : "Add Note";
        }

        /// <summary>
        /// Replaces the editor text with the supplied note or clears it when the note is absent.
        /// </summary>
        /// <param name="note">The text to put in the note editor.</param>
        public void SetNote(string? note) {
            NoteBox.Text = note ?? string.Empty;
        }


        // EVENT HANDLERS:
        private void Cancel_Click(object sender, RoutedEventArgs e) {
            CancelRequested?.Invoke(this, EventArgs.Empty);
        }

        private void Save_Click(object sender, RoutedEventArgs e) {
            SaveRequested?.Invoke(this, EventArgs.Empty);
        }
    }
}