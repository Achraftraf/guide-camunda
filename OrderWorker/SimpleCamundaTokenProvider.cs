using System;
using System.Net.Http;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Zeebe.Client.Api.Builder;

public class SimpleCamundaTokenProvider : IAccessTokenSupplier
{
    private readonly string _authServer;
    private readonly string _clientId;
    private readonly string _clientSecret;
    private readonly string _audience;
    private readonly HttpClient _httpClient;
    private string _cachedToken;
    private DateTime _expiry;

    public SimpleCamundaTokenProvider(string authServer, string clientId, string clientSecret)
    {
        _authServer = authServer;
        _clientId = clientId;
        _clientSecret = clientSecret;
        _audience = "zeebe.camunda.io"; // Standard for Camunda 8 SaaS
        _httpClient = new HttpClient();
    }

    public async Task<string> GetAccessTokenAsync(CancellationToken cancellationToken = default)
    {
        if (!string.IsNullOrEmpty(_cachedToken) && DateTime.UtcNow < _expiry)
        {
            return _cachedToken;
        }

        var request = new HttpRequestMessage(HttpMethod.Post, _authServer);
        var content = new StringContent(
            JsonSerializer.Serialize(new
            {
                client_id = _clientId,
                client_secret = _clientSecret,
                audience = _audience,
                grant_type = "client_credentials"
            }),
            System.Text.Encoding.UTF8,
            "application/json"
        );
        request.Content = content;

        var response = await _httpClient.SendAsync(request, cancellationToken);
        response.EnsureSuccessStatusCode();

        var json = await response.Content.ReadAsStringAsync(cancellationToken);
        using var doc = JsonDocument.Parse(json);
        _cachedToken = doc.RootElement.GetProperty("access_token").GetString() ?? "";
        
        Console.WriteLine($" [Auth] Token retrieved: {_cachedToken.Substring(0, 10)}...");

        int expiresIn = doc.RootElement.GetProperty("expires_in").GetInt32();
        _expiry = DateTime.UtcNow.AddSeconds(expiresIn - 30); // Buffer

        return _cachedToken;
    }

    public Task<string> GetAccessTokenForRequestAsync(string authHeader = null, CancellationToken cancellationToken = default)
    {
        return GetAccessTokenAsync(cancellationToken);
    }
}
