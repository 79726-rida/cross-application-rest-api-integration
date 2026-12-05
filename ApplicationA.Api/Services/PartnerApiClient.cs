using ApplicationA.Api.DTOs;

namespace ApplicationA.Api.Services;

public record PartnerProductsResult(bool Available, IReadOnlyList<ProductDto> Products, string? Error);

/// <summary>
/// Talks to the PARTNER application's own REST API to fetch THEIR products,
/// so this app's frontend can show them as "external supplier products".
///
/// This client never calls anything on this application's own API -
/// only outward, to the partner's base URL from configuration. That one-
/// directional rule is what prevents the two applications from calling each
/// other in an infinite loop.
///
/// Failures (partner down, DNS issue, timeout, bad JSON, ...) are caught
/// and turned into an "unavailable" result instead of bubbling up, so this
/// application's own functionality (its local products) keeps working
/// even when the partner is unreachable.
/// </summary>
public class PartnerApiClient
{
    private readonly HttpClient _httpClient;
    private readonly ILogger<PartnerApiClient> _logger;

    public PartnerApiClient(HttpClient httpClient, ILogger<PartnerApiClient> logger)
    {
        _httpClient = httpClient;
        _logger = logger;
    }

    public async Task<PartnerProductsResult> GetPartnerProductsAsync(CancellationToken cancellationToken = default)
    {
        if (_httpClient.BaseAddress is null)
        {
            // No partner URL configured yet - treat as "unavailable", not a crash.
            return new PartnerProductsResult(false, Array.Empty<ProductDto>(),
                "Partner API base URL is not configured (set PartnerApi:BaseUrl).");
        }

        try
        {
            var products = await _httpClient.GetFromJsonAsync<List<ProductDto>>("api/products", cancellationToken);
            return new PartnerProductsResult(true, products ?? new List<ProductDto>(), null);
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or NotSupportedException)
        {
            _logger.LogWarning(ex, "Partner API is unavailable, falling back to an empty external product list.");
            return new PartnerProductsResult(false, Array.Empty<ProductDto>(), ex.Message);
        }
    }
}
