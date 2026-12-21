using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Configuration;
using Microsoft.Kiota.Http.HttpClientLibrary;
using Soenneker.Extensions.Configuration;
using Soenneker.Extensions.ValueTask;
using Soenneker.Devto.HttpClients.Abstract;
using Soenneker.Devto.OpenApiClientUtil.Abstract;
using Soenneker.Devto.OpenApiClient;
using Soenneker.Kiota.GenericAuthenticationProvider;
using Soenneker.Utils.AsyncSingleton;

namespace Soenneker.Devto.OpenApiClientUtil;
public sealed class DevtoOpenApiClientUtil : IDevtoOpenApiClientUtil
{
    private static readonly Dictionary<string, string> _additionalHeaders = new() { ["Accept"] = "application/vnd.forem.api-v1+json" };

    private readonly AsyncSingleton<DevtoOpenApiClient> _client;

    public DevtoOpenApiClientUtil(IDevtoOpenApiHttpClient httpClientUtil, IConfiguration configuration)
    {
        _client = new AsyncSingleton<DevtoOpenApiClient>((httpClientUtil, configuration), static async (state, token) =>
        {
            var (clientProvider, config) = ((IDevtoOpenApiHttpClient, IConfiguration))state;
            HttpClient httpClient = await clientProvider.Get(token).NoSync();

            var apiKey = config.GetStringStrict("Devto:ApiKey");
            string authHeaderName = config["Devto:AuthHeaderName"] ?? "api-key";
            string? template = config["Devto:AuthHeaderValueTemplate"];
            string authHeaderValue = template is null ? apiKey : template.Replace("{token}", apiKey, StringComparison.Ordinal);

            var requestAdapter = new HttpClientRequestAdapter(new GenericAuthenticationProvider(headerName: authHeaderName, headerValue: authHeaderValue,
                additionalHeaders: _additionalHeaders,
                allowedHosts: [httpClient.BaseAddress!.Host]),
                httpClient: httpClient) { BaseUrl = httpClient.BaseAddress!.AbsoluteUri.TrimEnd('/') };

            return new DevtoOpenApiClient(requestAdapter);
        });
    }

    public ValueTask<DevtoOpenApiClient> Get(CancellationToken cancellationToken = default)
    {
        return _client.Get(cancellationToken);
    }

    public void Dispose()
    {
        _client.Dispose();
    }

    public ValueTask DisposeAsync()
    {
        return _client.DisposeAsync();
    }
}



