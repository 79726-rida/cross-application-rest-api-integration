using System.Net.Http.Json;
using System.Text.Json;
using ApplicationA.Api.Models;

namespace ApplicationA.Api.Services;

/// <summary>
/// Stores this application's own products in Supabase's Postgres database,
/// accessed through Supabase's auto-generated REST API (PostgREST) rather
/// than a direct Postgres connection string. This is deliberate: it needs
/// only a publishable API key (a server-side secret, but not the raw
/// database password), which matches the course's own guidance -
/// "Supabase PostgreSQL via backend JDBC or API is acceptable" - using the
/// "API" option here.
///
/// The publishable key plus the permissive demo RLS policies on the
/// `products` table (see the migration) are scoped specifically to this
/// non-sensitive, public demo data, and this key is only ever used from
/// this backend - never sent to the React frontend.
/// </summary>
public class SupabaseProductRepository : IProductRepository
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true,
    };

    private readonly HttpClient _httpClient;

    public SupabaseProductRepository(HttpClient httpClient)
    {
        _httpClient = httpClient;
    }

    public async Task<List<Product>> ListAsync(CancellationToken cancellationToken = default)
    {
        var response = await _httpClient.GetAsync("products?select=*&order=id.asc", cancellationToken);
        response.EnsureSuccessStatusCode();
        var products = await response.Content.ReadFromJsonAsync<List<Product>>(JsonOptions, cancellationToken);
        return products ?? new List<Product>();
    }

    public async Task<Product?> GetAsync(int id, CancellationToken cancellationToken = default)
    {
        var response = await _httpClient.GetAsync($"products?id=eq.{id}&select=*", cancellationToken);
        response.EnsureSuccessStatusCode();
        var products = await response.Content.ReadFromJsonAsync<List<Product>>(JsonOptions, cancellationToken);
        return products?.FirstOrDefault();
    }

    public async Task<Product> CreateAsync(Product product, CancellationToken cancellationToken = default)
    {
        // Deliberately excludes "id": the column is GENERATED ALWAYS AS
        // IDENTITY, so PostgREST rejects an explicit value for it.
        var payload = new
        {
            name = product.Name,
            description = product.Description,
            price = product.Price,
            currency = product.Currency,
            source = product.Source,
        };
        var request = new HttpRequestMessage(HttpMethod.Post, "products")
        {
            Content = JsonContent.Create(payload, options: JsonOptions),
        };
        request.Headers.Add("Prefer", "return=representation");

        var response = await _httpClient.SendAsync(request, cancellationToken);
        response.EnsureSuccessStatusCode();
        var created = await response.Content.ReadFromJsonAsync<List<Product>>(JsonOptions, cancellationToken);
        return created!.Single();
    }

    public async Task<Product?> UpdateAsync(int id, Product product, CancellationToken cancellationToken = default)
    {
        var payload = new
        {
            name = product.Name,
            description = product.Description,
            price = product.Price,
            currency = product.Currency,
        };
        var request = new HttpRequestMessage(HttpMethod.Patch, $"products?id=eq.{id}")
        {
            Content = JsonContent.Create(payload, options: JsonOptions),
        };
        request.Headers.Add("Prefer", "return=representation");

        var response = await _httpClient.SendAsync(request, cancellationToken);
        response.EnsureSuccessStatusCode();
        var updated = await response.Content.ReadFromJsonAsync<List<Product>>(JsonOptions, cancellationToken);
        return updated?.FirstOrDefault();
    }

    public async Task<bool> DeleteAsync(int id, CancellationToken cancellationToken = default)
    {
        var request = new HttpRequestMessage(HttpMethod.Delete, $"products?id=eq.{id}");
        request.Headers.Add("Prefer", "return=representation");

        var response = await _httpClient.SendAsync(request, cancellationToken);
        response.EnsureSuccessStatusCode();
        var deleted = await response.Content.ReadFromJsonAsync<List<Product>>(JsonOptions, cancellationToken);
        return deleted is { Count: > 0 };
    }
}
