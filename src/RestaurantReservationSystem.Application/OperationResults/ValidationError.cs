namespace RestaurantReservationSystem.Application.OperationResults {

    /// <summary>
    /// Associates a validation error or warning with a field.
    /// </summary>
    public sealed record ValidationError {

        // PROPERTIES:
        public string FieldName { get; }
        public string Message { get; }


        // CONSTRUCTORS:
        /// <summary>
        /// Creates an issue with a field identifier and explanatory message.
        /// </summary>
        /// <param name="fieldName">The field or group of fields associated with the issue.</param>
        /// <param name="message">The message describing the issue.</param>
        /// <exception cref="ArgumentException">The field name or message is blank.</exception>
        public ValidationError(string fieldName, string message) {
            if (string.IsNullOrWhiteSpace(fieldName)) throw new ArgumentException("FieldName cannot be empty.", nameof(fieldName));
            if (string.IsNullOrWhiteSpace(message)) throw new ArgumentException("Message cannot be empty.", nameof(message));

            FieldName = fieldName;
            Message = message;
        }
    }
}