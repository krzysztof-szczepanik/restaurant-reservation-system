namespace RestaurantReservationSystem.Application.OperationResults {

    /// <summary>
    /// Represents an operation's success, field validation errors, or a coded failure. Results can also carry warnings.
    /// </summary>
    public class OperationResult {

        // PROPERTIES:
        public bool IsSuccess { get; }
        public IReadOnlyList<ValidationError> ValidationErrors { get; }
        public IReadOnlyList<ValidationError> Warnings { get; }
        public OperationErrorCode? ErrorCode { get; }
        public string? Message { get; }


        // CONSTRUCTORS:

        // Success
        /// <summary>
        /// Initializes a successful result with optional warnings.
        /// </summary>
        /// <param name="warnings">The optional warnings to copy into the result.</param>
        protected OperationResult(IReadOnlyList<ValidationError>? warnings) {
            IsSuccess = true;
            ValidationErrors = [];
            Warnings = warnings?.ToArray() ?? [];
        }

        // Validation
        /// <summary>
        /// Initializes an unsuccessful result with validation errors and optional warnings.
        /// </summary>
        /// <param name="errors">The nonempty collection of validation errors to copy.</param>
        /// <param name="warnings">The optional warnings to copy into the result.</param>
        /// <exception cref="ArgumentNullException">The error collection is <c>null</c>.</exception>
        /// <exception cref="ArgumentException">The error collection is empty.</exception>
        protected OperationResult(IReadOnlyList<ValidationError> errors, IReadOnlyList<ValidationError>? warnings) {
            ArgumentNullException.ThrowIfNull(errors);

            if (errors.Count == 0) throw new ArgumentException("Validation requires errors.");

            IsSuccess = false;
            ValidationErrors = errors.ToArray();
            Warnings = warnings?.ToArray() ?? [];
        }

        // Failure
        /// <summary>
        /// Initializes a coded failure with a message and no field issues.
        /// </summary>
        /// <param name="errorCode">The code identifying the failure.</param>
        /// <param name="message">The nonblank message describing the failure.</param>
        /// <exception cref="ArgumentException">The failure message is blank.</exception>
        protected OperationResult(OperationErrorCode errorCode, string message) {
            if (string.IsNullOrWhiteSpace(message)) throw new ArgumentException("Message cannot be empty.");

            IsSuccess = false;
            ValidationErrors = [];
            Warnings = [];
            ErrorCode = errorCode;
            Message = message;
        }


        // FACTORY METHODS:
        /// <summary>
        /// Creates a successful result that can carry nonblocking warnings.
        /// </summary>
        /// <param name="warnings">The optional warnings to copy into the result.</param>
        /// <returns>The successful result.</returns>
        public static OperationResult Success(IReadOnlyList<ValidationError>? warnings = null) => new(warnings);

        /// <summary>
        /// Creates an unsuccessful result for one or more field validation errors.
        /// </summary>
        /// <param name="errors">The nonempty collection of validation errors to copy.</param>
        /// <param name="warnings">The optional warnings to copy into the result.</param>
        /// <returns>The validation result with any supplied warnings.</returns>
        /// <exception cref="ArgumentNullException">The error collection is <c>null</c>.</exception>
        /// <exception cref="ArgumentException">The error collection is empty.</exception>
        public static OperationResult Validation(IReadOnlyList<ValidationError> errors, IReadOnlyList<ValidationError>? warnings = null) => new(errors, warnings);

        /// <summary>
        /// Creates an unsuccessful result for a coded operation failure.
        /// </summary>
        /// <param name="errorCode">The code identifying the failure.</param>
        /// <param name="message">The nonblank message describing the failure.</param>
        /// <returns>The failure result with the supplied code and message.</returns>
        /// <exception cref="ArgumentException">The failure message is blank.</exception>
        public static OperationResult Failure(OperationErrorCode errorCode, string message) => new(errorCode, message);
    }


    /// <summary>
    /// Carries data on success alongside the operation outcome and any warnings.
    /// </summary>
    /// <typeparam name="T">The reference type carried by a successful result.</typeparam>
    public sealed class OperationResult<T> : OperationResult where T : class {

        // PROPERTIES:
        public T? Data { get; }


        // CONSTRUCTORS:

        // Success
        /// <summary>
        /// Initializes a successful result that carries data and optional warnings.
        /// </summary>
        /// <param name="data">The non-null data to carry in the successful result.</param>
        /// <param name="warnings">The optional warnings to copy into the result.</param>
        /// <exception cref="ArgumentNullException">The data is <c>null</c>.</exception>
        private OperationResult(T data, IReadOnlyList<ValidationError>? warnings) : base(warnings) {
            ArgumentNullException.ThrowIfNull(data);
            Data = data;
        }

        // Validation
        /// <summary>
        /// Initializes a validation failure without data.
        /// </summary>
        /// <param name="errors">The nonempty collection of validation errors to copy.</param>
        /// <param name="warnings">The optional warnings to copy into the result.</param>
        /// <exception cref="ArgumentNullException">The error collection is <c>null</c>.</exception>
        /// <exception cref="ArgumentException">The error collection is empty.</exception>
        private OperationResult(IReadOnlyList<ValidationError> errors, IReadOnlyList<ValidationError>? warnings) : base(errors, warnings) {
            Data = null;
        }

        // Failure
        /// <summary>
        /// Initializes a coded failure without data.
        /// </summary>
        /// <param name="errorCode">The code identifying the failure.</param>
        /// <param name="message">The nonblank message describing the failure.</param>
        /// <exception cref="ArgumentException">The failure message is blank.</exception>
        private OperationResult(OperationErrorCode errorCode, string message) : base(errorCode, message) {
            Data = null;
        }

        // FACTORY METHODS:
        /// <summary>
        /// Creates a successful result with data and optional nonblocking warnings.
        /// </summary>
        /// <param name="data">The non-null data to carry in the successful result.</param>
        /// <param name="warnings">The optional warnings to copy into the result.</param>
        /// <returns>The successful result carrying the supplied data.</returns>
        /// <exception cref="ArgumentNullException">The data is <c>null</c>.</exception>
        public static OperationResult<T> Success(T data, IReadOnlyList<ValidationError>? warnings = null) => new(data, warnings);

        /// <summary>
        /// Creates an unsuccessful result with validation errors and optional warnings.
        /// </summary>
        /// <param name="errors">The nonempty collection of validation errors to copy.</param>
        /// <param name="warnings">The optional warnings to copy into the result.</param>
        /// <returns>The validation result without data.</returns>
        /// <exception cref="ArgumentNullException">The error collection is <c>null</c>.</exception>
        /// <exception cref="ArgumentException">The error collection is empty.</exception>
        public new static OperationResult<T> Validation(IReadOnlyList<ValidationError> errors, IReadOnlyList<ValidationError>? warnings = null) => new(errors, warnings);

        /// <summary>
        /// Creates an unsuccessful result for a coded operation failure.
        /// </summary>
        /// <param name="errorCode">The code identifying the failure.</param>
        /// <param name="message">The nonblank message describing the failure.</param>
        /// <returns>The failure result without data.</returns>
        /// <exception cref="ArgumentException">The failure message is blank.</exception>
        public new static OperationResult<T> Failure(OperationErrorCode errorCode, string message) => new(errorCode, message);
    }
}