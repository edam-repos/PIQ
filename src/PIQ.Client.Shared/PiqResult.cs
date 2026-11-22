namespace PIQ.Client.Shared;

/// <summary>
/// The outcome of one client call. A failure is a value with a reason rather than an exception, so a page can render
/// "the platform answered 401" instead of a blank panel — an absence is shown as an absence (WAVE-1.6 constraint 4).
/// </summary>
/// <typeparam name="T">Payload the call returns when it succeeds.</typeparam>
/// <param name="IsSuccess">Whether the call returned a payload.</param>
/// <param name="Value">The payload, when <paramref name="IsSuccess"/> is true.</param>
/// <param name="StatusCode">HTTP status the platform answered with.</param>
/// <param name="ProblemDetail">Why the call failed, when it did.</param>
public sealed record PiqResult<T>(
    bool IsSuccess,
    T? Value,
    int StatusCode,
    string? ProblemDetail)
{
    /// <summary>Builds a successful result.</summary>
    /// <param name="value">Payload the call returned.</param>
    /// <param name="statusCode">HTTP status the platform answered with.</param>
    /// <returns>A successful result.</returns>
    public static PiqResult<T> Success(T value, int statusCode = 200) => new(true, value, statusCode, null);

    /// <summary>Builds a failed result carrying the reason the platform gave.</summary>
    /// <param name="statusCode">HTTP status, or 0 when the call never reached the platform.</param>
    /// <param name="detail">What went wrong, in words a reader can act on.</param>
    /// <returns>A failed result.</returns>
    public static PiqResult<T> Failure(int statusCode, string detail) => new(false, default, statusCode, detail);
}
