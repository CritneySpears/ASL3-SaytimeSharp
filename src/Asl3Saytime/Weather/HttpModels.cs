namespace Asl3Saytime.Weather;

internal sealed class HttpFetchResult
{
    public required int StatusCode { get; init; }
    public required string Body { get; init; }
    public string? LastModified { get; init; }
    public DateTimeOffset? Expires { get; init; }
    public bool NotModified => StatusCode == 304;
    public bool Success => StatusCode is >= 200 and <= 299;
}

internal interface IHttpFetcher
{
    Task<HttpFetchResult> GetAsync(
        Uri uri,
        IReadOnlyDictionary<string, string>? headers,
        CancellationToken cancellationToken);
}
