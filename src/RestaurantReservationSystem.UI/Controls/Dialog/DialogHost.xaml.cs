using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace RestaurantReservationSystem.UI.Controls {

    /// <summary>
    /// Hosts a stack of overlay dialogs and associates each layer with its optional close callback.
    /// </summary>
    public partial class DialogHost : UserControl {

        // FIELDS:
        private readonly Stack<Action<bool?>?> closeCallbacks = new();


        // CONSTRUCTORS:
        public DialogHost() {
            InitializeComponent();
        }


        // METHODS:

        /// <summary>
        /// Pushes a centered dialog layer, disables the previous layer, and attempts to focus the new content's first focusable element.
        /// </summary>
        /// <param name="content">The UI element to host in the new layer.</param>
        /// <param name="onClosed">The optional callback that receives the result when this layer is closed.</param>
        /// <remarks>
        /// Tab navigation cycles within the new layer.
        /// </remarks>
        public void Show(UIElement content, Action<bool?>? onClosed = null) {
            var layer = new Grid {
                Background = (Brush)FindResource("DialogOverlay")
            };

            var dialogContainer = new ContentControl {
                Content = content,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(24),
                Focusable = false
            };

            // Add dialog to layer
            layer.Children.Add(dialogContainer);

            // Disable previous layer
            if (DialogLayers.Children.Count > 0) {
                DialogLayers.Children[DialogLayers.Children.Count - 1].IsEnabled = false;
            }

            // Configure keyboard navigation
            KeyboardNavigation.SetTabNavigation(layer, KeyboardNavigationMode.Cycle);

            // Show new layer
            DialogLayers.Children.Add(layer);
            closeCallbacks.Push(onClosed);

            Visibility = Visibility.Visible;

            content.MoveFocus(new TraversalRequest(FocusNavigationDirection.First));
        }

        /// <summary>
        /// Closes the top layer only if it hosts the specified content instance.
        /// </summary>
        /// <param name="content">The content instance that must match the top layer.</param>
        /// <param name="result">The nullable result to pass to the layer's close callback.</param>
        public void Close(UIElement content, bool? result) {
            if (DialogLayers.Children.Count == 0) { return; }

            var layer = (Grid)DialogLayers.Children[DialogLayers.Children.Count - 1];
            var container = (ContentControl)layer.Children[0];

            if (!ReferenceEquals(container.Content, content)) { return; }

            Close(result);
        }

        /// <summary>
        /// Pops the top layer or does nothing when the stack is empty.
        /// </summary>
        /// <param name="result">The nullable result to pass to the popped layer's close callback.</param>
        /// <remarks>
        /// Reenables the previous layer and attempts to move focus to its first focusable element, or collapses the host when empty.
        /// Invokes the popped callback after updating the host.
        /// </remarks>
        public void Close(bool? result = null) {
            if (DialogLayers.Children.Count == 0) {
                return;
            }

            // Remove current layer
            DialogLayers.Children.RemoveAt(DialogLayers.Children.Count - 1);

            Action<bool?>? callback = closeCallbacks.Pop();

            // Hide host if empty
            if (DialogLayers.Children.Count == 0) {
                Visibility = Visibility.Collapsed;
            }

            // Restore previous layer
            if (DialogLayers.Children.Count > 0) {
                var topLayer = (Grid)DialogLayers.Children[DialogLayers.Children.Count - 1];

                topLayer.IsEnabled = true;
                topLayer.MoveFocus(new TraversalRequest(FocusNavigationDirection.First));
            }

            // Invoke close callback
            callback?.Invoke(result);
        }

        /// <summary>
        /// Clears all dialog layers, discards their callbacks without invoking them, and collapses the host.
        /// </summary>
        public void CloseAll() {
            DialogLayers.Children.Clear();
            closeCallbacks.Clear();

            Visibility = Visibility.Collapsed;
        }
    }
}