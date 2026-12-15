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

    private const string _prodBaseUrl = "https://meet.googleapis.com/";

    public GoogleMeetOpenApiHttpClient(IHttpClientCache httpClientCache, IConfiguration config)
    {
        _httpClientCache = httpClientCache;
        _config = config;
    }

    public ValueTask<HttpClient> Get(CancellationToken cancellationToken = default)
    {
        return _httpClientCache.Get(_httpClientCacheKey, (config: _config, baseUrl: _config["Meet:ClientBaseUrl"] ?? _prodBaseUrl), static state =>
        {
            var apiKey = state.config["Google:Meet:AccessToken"] ?? throw new System.InvalidOperationException("Missing configuration value: Google:Meet:AccessToken");
            string authHeaderName = state.config["Meet:AuthHeaderName"] ?? "Authorization";
            string authHeaderValueTemplate = state.config["Meet:AuthHeaderValueTemplate"] ?? "Bearer {token}";
            string authHeaderValue = authHeaderValueTemplate.Replace("{token}", apiKey, StringComparison.Ordinal);

            return new HttpClientOptions
            {
                BaseAddress = new Uri(state.baseUrl),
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
