using System.ComponentModel.DataAnnotations;

namespace ApplicationA.Api.DTOs;

/// <summary>
/// The shape returned by GET endpoints - matches the shared contract both
/// applications agreed on:
/// { "id", "name", "description", "price", "currency", "source" }
/// </summary>
public record ProductDto(int Id, string Name, string? Description, decimal Price, string Currency, string Source);

/// <summary>
/// The shape accepted by POST/PUT. Deliberately has no Id or Source field:
/// those are assigned by the server, never trusted from client input.
/// </summary>
public class ProductInput
{
    [Required]
    [MaxLength(200)]
    public string Name { get; set; } = string.Empty;

    [MaxLength(2000)]
    public string? Description { get; set; }

    [Range(0, double.MaxValue)]
    public decimal Price { get; set; }

    [Required]
    [MaxLength(10)]
    public string Currency { get; set; } = "PLN";
}
