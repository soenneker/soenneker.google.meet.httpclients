using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Configuration;
using Soenneker.Dtos.HttpClientOptions;
using Soenneker.Extensions.Configuration;
using Soenneker.Google.Meet.HttpClients.Abstract;
using Soenneker.Utils.HttpClientCache.Abstract;

namespace Soenneker.Google.Meet.HttpClients;
public sealed class GoogleMeetOpenApiHttpClient : IGoogleMeetOpenApiHttpClient
{
    private readonly string _httpClientCacheKey = $"{nameof(GoogleMeetOpenApiHttpClient)}:{Guid.NewGuid():N}";

    private readonly IHttpClientCache _httpClientCache;
    private readonly IConfiguration _config;

    private static readonly Uri _prodBaseUrl = new("https://meet.googleapis.com/");

    public GoogleMeetOpenApiHttpClient(IHttpClientCache httpClientCache, IConfiguration config)
    {
        _httpClientCache = httpClientCache;
        _config = config;
    }

    public ValueTask<HttpClient> Get(CancellationToken cancellationToken = default)
    {
        return _httpClientCache.Get(_httpClientCacheKey, _config, static config =>
        {
            var apiKey = config.GetStringStrict("Google:Meet:AccessToken");
            string authHeaderName = config["Meet:AuthHeaderName"] ?? "Authorization";
            string authHeaderValueTemplate = config["Meet:AuthHeaderValueTemplate"] ?? "Bearer {token}";
            string authHeaderValue = authHeaderValueTemplate.Replace("{token}", apiKey, StringComparison.Ordinal);

            return new HttpClientOptions
            {
                BaseAddress = config["Meet:ClientBaseUrl"] is { } url ? new Uri(url) : _prodBaseUrl,
                DefaultRequestHeaders = new Dictionary<string, string>
                {
                    {authHeaderName, authHeaderValue},
                }
            };
        }, cancellationToken);
    }

    public void Dispose()
    {
        _httpClientCache.RemoveSync(_httpClientCacheKey);
    }

    public ValueTask DisposeAsync()
    {
        return _httpClientCache.Remove(_httpClientCacheKey);
    }
}
