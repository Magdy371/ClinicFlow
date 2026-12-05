namespace ClinicFlow.Application.Common
{
    public sealed record Error(string Code, string Message, int StatusCode = 400);

    public sealed record PagedResult<T>(
        IReadOnlyList<T> Items,
        int Page,
        int PageSize,
        long TotalCount)
    {
        public int TotalPages => (int)Math.Ceiling(TotalCount / (double)PageSize);
        public bool HasNextPage => Page < TotalPages;
    }

    public readonly record struct Result<T>
    {
        public T? Value { get; }
        public Error? Error { get; }
        public bool IsSuccess => Error is null;

        private Result(T value)
        {
            Value = value;
        }

        private Result(Error error)
        {
            Error = error;
        }

        public static Result<T> Success(T value)
        {
            return new(value);
        }

        public static Result<T> Failure(Error error)
        {
            return new(error);
        }

        public static Result<T> NotFound(string message)
        {
            return new(new Error("NOT_FOUND", message, 404));
        }

        public static Result<T> Conflict(string code, string message)
        {
            return new(new Error(code, message, 409));
        }

        public static Result<T> Unauthorized(string message)
        {
            return new(new Error("UNAUTHORIZED", message, 401));
        }

        public static Result<T> Forbidden(string message)
        {
            return new(new Error("FORBIDDEN", message, 403));
        }

        public TResult Match<TResult>(Func<T, TResult> onSuccess, Func<Error, TResult> onFailure)
        {
            return IsSuccess ? onSuccess(Value!) : onFailure(Error!);
        }
    }
}
