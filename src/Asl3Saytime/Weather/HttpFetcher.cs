using System.Net.Http.Headers;

namespace Asl3Saytime.Weather;

internal sealed class HttpFetcher : IHttpFetcher, IDisposable
{
    public const string UserAgent = "ASL3-SaytimeSharp/1.0 https://github.com/CritneySpears/ASL3-SaytimeSharp";

    private readonly HttpClient _client;

    public HttpFetcher()
    {
        _client = new HttpClient
        {
            Timeout = TimeSpan.FromSeconds(20)
        };
        _client.DefaultRequestHeaders.UserAgent.Clear();
        _client.DefaultRequestHeaders.TryAddWithoutValidation("User-Agent", UserAgent);
        _client.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
    }

    public async Task<HttpFetchResult> GetAsync(
        Uri uri,
        IReadOnlyDictionary<string, string>? headers,
        CancellationToken cancellationToken)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, uri);
        if (headers is not null)
        {
            foreach (var header in headers)
            {
                request.Headers.TryAddWithoutValidation(header.Key, header.Value);
            }
        }

        using var response = await _client.SendAsync(request, cancellationToken).ConfigureAwait(false);
        var body = response.StatusCode == System.Net.HttpStatusCode.NotModified
            ? ""
            : await response.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);

        DateTimeOffset? expires = null;
        if (response.Content.Headers.Expires is { } contentExpires)
        {
            expires = contentExpires;
        }
        else if (response.Headers.TryGetValues("Expires", out var values) &&
                 DateTimeOffset.TryParse(values.FirstOrDefault(), out var parsedExpires))
        {
            expires = parsedExpires;
        }

        string? lastModified = null;
        if (response.Content.Headers.LastModified is { } contentLastModified)
        {
            lastModified = contentLastModified.ToString("r");
        }
        else if (response.Headers.TryGetValues("Last-Modified", out var modifiedValues))
        {
            lastModified = modifiedValues.FirstOrDefault();
        }

        return new HttpFetchResult
        {
            StatusCode = (int)response.StatusCode,
            Body = body,
            LastModified = lastModified,
            Expires = expires
        };
    }

    public void Dispose() => _client.Dispose();
}
