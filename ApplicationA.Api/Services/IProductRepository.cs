using ApplicationA.Api.Models;

namespace ApplicationA.Api.Services;

/// <summary>
/// Abstraction over wherever this application's own products are actually
/// stored, so the REST endpoints in Program.cs don't need to know whether
/// that's a local Postgres database, Supabase, or anything else.
/// </summary>
public interface IProductRepository
{
    Task<List<Product>> ListAsync(CancellationToken cancellationToken = default);
    Task<Product?> GetAsync(int id, CancellationToken cancellationToken = default);
    Task<Product> CreateAsync(Product product, CancellationToken cancellationToken = default);
    Task<Product?> UpdateAsync(int id, Product product, CancellationToken cancellationToken = default);
    Task<bool> DeleteAsync(int id, CancellationToken cancellationToken = default);
}
